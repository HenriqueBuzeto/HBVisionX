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
[Route("stock")]
public sealed class StockController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public StockController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? brandId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.Collection)
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (brandId.HasValue)
        {
            query = query.Where(p => p.BrandId == brandId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search) || (p.Sku != null && p.Sku.Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.UpdatedAt)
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
    public async Task<ActionResult<Product>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var product = await _dbContext.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.Collection)
            .Include(p => p.Barcodes)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return NotFound(new { message = "Produto não encontrado." });
        }

        return Ok(product);
    }

    [HttpGet("balances")]
    public async Task<ActionResult<object>> GetBalances(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Branch)
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(sb => sb.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sb => sb.ProductId == productId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(sb => sb.UpdatedAt)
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

    [HttpGet("movements")]
    public async Task<ActionResult<object>> GetMovements(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] string? movementType,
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

        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Include(sm => sm.Branch)
            .Include(sm => sm.Product)
            .Where(sm => sm.TenantId == tenantId);

        if (branchId.HasValue)
        {
            query = query.Where(sm => sm.BranchId == branchId.Value);
        }

        if (productId.HasValue)
        {
            query = query.Where(sm => sm.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(movementType))
        {
            query = query.Where(sm => sm.MovementType == movementType);
        }

        if (startDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(sm => sm.CreatedAt <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(sm => sm.CreatedAt)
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

    [HttpPost("adjustments")]
    public async Task<ActionResult<StockMovement>> CreateAdjustment([FromBody] CreateAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        // Obter ou criar stock balance
        var stockBalance = await _dbContext.StockBalances
            .FirstOrDefaultAsync(sb => sb.BranchId == request.BranchId && sb.ProductId == request.ProductId && sb.TenantId == tenantId, cancellationToken);

        if (stockBalance == null)
        {
            // Criar balance se não existir
            stockBalance = new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = request.BranchId,
                ProductId = request.ProductId,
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
        var quantityDelta = request.NewQuantity - quantityBefore;
        stockBalance.PhysicalQty = request.NewQuantity;
        stockBalance.UpdatedAt = DateTimeOffset.UtcNow;

        // Criar movimento de ajuste
        var movement = new StockMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = request.BranchId,
            ProductId = request.ProductId,
            QuantityDelta = quantityDelta,
            QuantityBefore = quantityBefore,
            QuantityAfter = request.NewQuantity,
            MovementType = "adjustment",
            ReferenceType = "manual_adjustment",
            ReferenceId = null,
            Reason = request.Reason,
            Notes = request.Notes,
            UserId = Guid.Parse(userId),
            Status = "posted",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _dbContext.StockMovements.Add(movement);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetMovements), new { }, movement);
    }
}

public record CreateAdjustmentRequest(
    Guid BranchId,
    Guid ProductId,
    decimal NewQuantity,
    string Reason,
    string? Notes
);
