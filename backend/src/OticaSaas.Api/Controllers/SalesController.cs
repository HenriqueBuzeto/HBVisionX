using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("sales")]
public sealed class SalesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SalesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? customerId,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Where(s => s.Branch.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(s => s.Status == status);
        }

        if (branchId.HasValue)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(s => s.CustomerId == customerId.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Sale>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sale = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Doctor)
            .Include(s => s.SellerUser)
            .Include(s => s.SellerProfile)
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == id && s.Branch.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        return Ok(sale);
    }

    [HttpPost("draft")]
    public async Task<ActionResult<Sale>> CreateDraft([FromBody] CreateDraftRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            DoctorId = request.DoctorId,
            SellerUserId = Guid.Parse(userId),
            SellerProfileId = request.SellerProfileId,
            CashSessionId = request.CashSessionId,
            SaleNumber = null,
            Type = "sale",
            Status = "draft",
            SubtotalAmount = 0,
            DiscountAmount = 0,
            TotalAmount = 0,
            Notes = request.Notes,
            SoldAt = null,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Sales.Add(sale);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, sale);
    }

    [HttpGet("{id:guid}/items")]
    public async Task<ActionResult<IEnumerable<SaleItem>>> GetItems(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        var items = await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Product)
            .Where(si => si.SaleId == id)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("{id:guid}/items")]
    public async Task<ActionResult<SaleItem>> AddItem(Guid id, [FromBody] AddSaleItemRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sale = await _dbContext.Sales
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        if (sale.Status != "draft")
        {
            return BadRequest(new { message = "Apenas vendas em rascunho podem ter itens adicionados." });
        }

        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProductId && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return BadRequest(new { message = "Produto não encontrado." });
        }

        var lineTotal = request.Quantity * request.UnitPrice;
        var discountValue = lineTotal * (request.DiscountPercentage / 100);

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = id,
            BranchId = sale.BranchId,
            ProductId = request.ProductId,
            Description = request.Description ?? product.Name,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            LineTotal = lineTotal - discountValue,
            DiscountSource = request.DiscountSource,
            DiscountRuleId = request.DiscountRuleId,
            DiscountPercentage = request.DiscountPercentage,
            DiscountValue = discountValue,
            DiscountApprovedByUserId = request.DiscountApprovedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.SaleItems.Add(saleItem);

        // Atualizar totais da venda
        var allItems = await _dbContext.SaleItems
            .Where(si => si.SaleId == id)
            .ToListAsync(cancellationToken);

        sale.SubtotalAmount = allItems.Sum(si => si.LineTotal + si.DiscountValue);
        sale.DiscountAmount = allItems.Sum(si => si.DiscountValue);
        sale.TotalAmount = allItems.Sum(si => si.LineTotal);
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetItems), new { id = sale.Id }, saleItem);
    }

    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<SalePayment>> AddPayment(Guid id, [FromBody] AddSalePaymentRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var sale = await _dbContext.Sales
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        if (sale.Status != "draft")
        {
            return BadRequest(new { message = "Apenas vendas em rascunho podem ter pagamentos adicionados." });
        }

        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = id,
            BranchId = sale.BranchId,
            CashSessionId = request.CashSessionId ?? sale.CashSessionId,
            Method = request.Method,
            Amount = request.Amount,
            PaidAt = DateTimeOffset.UtcNow,
            ProviderRef = request.ProviderRef,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = Guid.Parse(userId)
        };

        _dbContext.SalePayments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, payment);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult<Sale>> Complete(Guid id, [FromBody] CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var sale = await _dbContext.Sales
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        if (sale.Status != "draft")
        {
            return BadRequest(new { message = "Apenas vendas em rascunho podem ser finalizadas." });
        }

        // Validar se há caixa aberto
        if (sale.CashSessionId.HasValue)
        {
            var cashSession = await _dbContext.CashSessions
                .FirstOrDefaultAsync(cs => cs.Id == sale.CashSessionId.Value && cs.TenantId == tenantId && cs.Status == "open", cancellationToken);

            if (cashSession == null)
            {
                return BadRequest(new { message = "Sessão de caixa não encontrada ou não está aberta." });
            }
        }

        // Validar se há itens
        if (!sale.Items.Any())
        {
            return BadRequest(new { message = "A venda deve ter pelo menos um item." });
        }

        // Validar se há pagamentos
        var payments = await _dbContext.SalePayments
            .Where(sp => sp.SaleId == id)
            .ToListAsync(cancellationToken);

        if (!payments.Any())
        {
            return BadRequest(new { message = "A venda deve ter pelo menos um pagamento." });
        }

        var totalPaid = payments.Sum(sp => sp.Amount);
        if (totalPaid < sale.TotalAmount)
        {
            return BadRequest(new { message = "Valor pago insuficiente para finalizar a venda." });
        }

        // Atualizar status e gerar número da venda
        sale.Status = "completed";
        sale.SoldAt = DateTimeOffset.UtcNow;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.SaleNumber = request.SaleNumber ?? DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        // Baixar estoque
        foreach (var item in sale.Items)
        {
            if (item.ProductId.HasValue)
            {
                var stockBalance = await _dbContext.StockBalances
                    .FirstOrDefaultAsync(sb => sb.BranchId == sale.BranchId && sb.ProductId == item.ProductId.Value && sb.TenantId == tenantId, cancellationToken);

                if (stockBalance == null)
                {
                    // Criar balance se não existir
                    stockBalance = new StockBalance
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = sale.BranchId,
                        ProductId = item.ProductId.Value,
                        PhysicalQty = 0,
                        ReservedQty = 0,
                        InTransferQty = 0,
                        InConditionalQty = 0,
                        BlockedQty = 0,
                        ConsignedQty = 0,
                        Status = "active",
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };
                    _dbContext.StockBalances.Add(stockBalance);
                }

                var quantityBefore = stockBalance.PhysicalQty;
                stockBalance.PhysicalQty -= item.Quantity;
                stockBalance.UpdatedAt = DateTimeOffset.UtcNow;

                // Criar movimento de estoque
                var movement = new StockMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = sale.BranchId,
                    ProductId = item.ProductId.Value,
                    QuantityDelta = -item.Quantity,
                    QuantityBefore = quantityBefore,
                    QuantityAfter = stockBalance.PhysicalQty,
                    MovementType = "sale",
                    ReferenceType = "sale",
                    ReferenceId = sale.Id,
                    Reason = "Baixa por venda",
                    Notes = $"Venda {sale.SaleNumber}",
                    UserId = Guid.Parse(userId),
                    Status = "posted",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.StockMovements.Add(movement);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(sale);
    }
}

public record CreateDraftRequest(
    Guid BranchId,
    Guid? CustomerId,
    Guid? DoctorId,
    Guid? SellerProfileId,
    Guid? CashSessionId,
    string? Notes
);

public record AddSaleItemRequest(
    Guid ProductId,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    string? DiscountSource,
    Guid? DiscountRuleId,
    decimal DiscountPercentage,
    Guid? DiscountApprovedByUserId
);

public record AddSalePaymentRequest(
    Guid? CashSessionId,
    string Method,
    decimal Amount,
    string? ProviderRef,
    string? Notes
);

public record CompleteSaleRequest(
    string? SaleNumber
);
