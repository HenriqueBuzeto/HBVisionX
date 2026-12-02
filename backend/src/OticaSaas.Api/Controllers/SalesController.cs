using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Api.Security.Policies;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using MediatR;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Api.Services;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("sales")]
[Route("api/sales")]
public sealed class SalesController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly ISender _mediator;
    private readonly IBranchAccessService _branchAccess;

    public SalesController(AppDbContext dbContext, ISender mediator, IBranchAccessService branchAccess)
    {
        _dbContext = dbContext;
        _mediator = mediator;
        _branchAccess = branchAccess;
    }

    private Task<IReadOnlyList<Guid>> AllowedBranchesAsync(Guid tenantId, CancellationToken cancellationToken)
        => _branchAccess.GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

    private async Task<bool> CanAccessSaleAsync(Guid tenantId, Guid saleId, CancellationToken cancellationToken)
    {
        var branches = await AllowedBranchesAsync(tenantId, cancellationToken);
        return await _dbContext.Sales.AsNoTracking().AnyAsync(
            s => s.Id == saleId && s.TenantId == tenantId && s.DeletedAt == null && branches.Contains(s.BranchId), cancellationToken);
    }

    [HttpGet]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? customerId,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        if (branchId.HasValue && !allowedBranches.Contains(branchId.Value)) return Forbid();

        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 50 : (pageSize > 200 ? 200 : pageSize);

        var query = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.SellerUser)
            .Include(s => s.SellerProfile).ThenInclude(sp => sp!.User)
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null && allowedBranches.Contains(s.BranchId));

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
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
            query = query.Where(s => (s.SoldAt ?? s.CreatedAt) >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => (s.SoldAt ?? s.CreatedAt) <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var rawItems = await query
            .OrderByDescending(s => s.SoldAt ?? s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                id = s.Id,
                saleNumber = s.SaleNumber ?? "N/A",
                status = s.Status,
                fiscalStatus = s.FiscalStatus ?? "PENDING",
                totalAmount = s.TotalAmount,
                soldAt = s.SoldAt ?? s.CreatedAt,
                customerName = s.Customer != null ? s.Customer.Name : "Consumidor Final",
                sellerName = s.SellerUser != null ? s.SellerUser.Name : (s.SellerProfile != null && s.SellerProfile.User != null ? s.SellerProfile.User.Name : "Vendedor Geral")
            })
            .ToListAsync(cancellationToken);

        return Ok(rawItems);
    }

    [HttpGet("last-number")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<object>> GetLastSaleNumber(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        var lastSaleNumber = await _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.SaleNumber != null && s.DeletedAt == null && allowedBranches.Contains(s.BranchId))
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => s.SaleNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var numericPart = 0;
        if (!string.IsNullOrEmpty(lastSaleNumber))
        {
            var digits = new string(lastSaleNumber.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var val))
            {
                numericPart = val;
            }
        }

        return Ok(new
        {
            lastSaleNumber = lastSaleNumber ?? "0",
            nextSaleNumber = numericPart + 1
        });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<Sale>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });

        var sale = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Doctor)
            .Include(s => s.SellerUser)
            .Include(s => s.SellerProfile)
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.Branch.TenantId == tenantId && s.DeletedAt == null, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        return Ok(sale);
    }

    [HttpGet("{id:guid}/maintenance-details")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<OticaSaas.Api.Services.SaleDetailDto>> GetMaintenanceDetails(
        Guid id,
        [FromServices] OticaSaas.Api.Services.SalesMaintenanceService maintenanceService,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });
        var details = await maintenanceService.GetSaleDetailsAsync(tenantId, id, cancellationToken);
        if (details == null)
        {
            return NotFound(new { message = "Detalhes da venda não encontrados." });
        }

        return Ok(details);
    }

    [HttpPost("draft")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult<Sale>> CreateDraft([FromBody] CreateDraftRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (!await _branchAccess.IsBranchAllowedAsync(tenantId, userId, request.BranchId, cancellationToken)) return Forbid();
        if (request.CustomerId.HasValue && !await _dbContext.Customers.AnyAsync(x => x.Id == request.CustomerId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken))
            return BadRequest(new { message = "Cliente inválido." });
        if (request.DoctorId.HasValue && !await _dbContext.Doctors.AnyAsync(x => x.Id == request.DoctorId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken))
            return BadRequest(new { message = "Médico inválido." });
        if (request.SellerProfileId.HasValue && !await _dbContext.SellerProfiles.AnyAsync(x => x.Id == request.SellerProfileId.Value && x.TenantId == tenantId, cancellationToken))
            return BadRequest(new { message = "Perfil de vendedor inválido." });
        if (request.CashSessionId.HasValue && !await _dbContext.CashSessions.AnyAsync(x => x.Id == request.CashSessionId.Value && x.TenantId == tenantId && x.BranchId == request.BranchId, cancellationToken))
            return BadRequest(new { message = "Sessão de caixa inválida." });

        if (request.DraftId == Guid.Empty) return BadRequest(new { message = "Identificador inválido." });
        if (request.DraftId.HasValue)
        {
            var existing = await _dbContext.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.DraftId.Value && s.TenantId == tenantId && s.BranchId == request.BranchId && s.DeletedAt == null, cancellationToken);
            if (existing != null)
            {
                if (existing.SellerUserId != userId || existing.CustomerId != request.CustomerId || existing.DoctorId != request.DoctorId || existing.CashSessionId != request.CashSessionId || existing.SellerProfileId != request.SellerProfileId || existing.Notes != request.Notes || existing.Status is not ("draft" or "completed"))
                    return Conflict(new { message = "O rascunho já existe com outro contexto." });
                return Ok(existing);
            }
        }
        var sale = new Sale
        {
            Id = request.DraftId ?? Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = request.BranchId,
            CustomerId = request.CustomerId,
            DoctorId = request.DoctorId,
            SellerUserId = userId,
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
        try { await _dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) when (request.DraftId.HasValue) { return Conflict(new { message = "Não foi possível reservar o rascunho. Tente novamente." }); }

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, sale);
    }

    [HttpGet("{id:guid}/items")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<IEnumerable<SaleItem>>> GetItems(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });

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
            .Where(si => si.SaleId == id && si.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("{id:guid}/items")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult<SaleItem>> AddItem(Guid id, [FromBody] AddSaleItemRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });

        await using var ownTransaction = _dbContext.Database.CurrentTransaction == null
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        var sale = await LockSaleAsync(tenantId, id, cancellationToken);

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

        if (request.Quantity <= 0 || request.UnitPrice < 0 || request.DiscountPercentage < 0 || request.DiscountPercentage > 100)
            return BadRequest(new { message = "Quantidade, preço ou desconto inválido." });
        var actor = TenantUserResolver.GetUserId(User);
        var engine = HttpContext.RequestServices.GetRequiredService<IPermissionEngine>();
        if (request.ProductVariantId.HasValue && !await _dbContext.ProductVariants.AnyAsync(v =>
            v.Id == request.ProductVariantId.Value && v.TenantId == tenantId && v.ProductId == product.Id && v.IsActive && v.DeletedAt == null, cancellationToken))
            return BadRequest(new { message = "Variante inválida." });
        if (!product.Price.HasValue || request.UnitPrice != product.Price.Value)
        {
            var priceDecision = await engine.EvaluateAsync(tenantId, actor, Permissions.Sales.PriceOverride, EnforcementMode.Enforced, cancellationToken);
            if (!priceDecision.Allowed || priceDecision.ShadowModeWouldDeny) return Forbid();
        }
        var lineTotal=decimal.Round(request.Quantity*request.UnitPrice,2,MidpointRounding.AwayFromZero);
        var discountValue=decimal.Round(lineTotal*request.DiscountPercentage/100m,2,MidpointRounding.AwayFromZero);
        string? source=null; Guid? approvedBy=null; Guid? ruleId=null;
        if(request.DiscountRuleId.HasValue)
        {
            if(sale.SellerUserId!=actor)return Forbid();
            var apply=await engine.EvaluateAsync(tenantId,actor,Permissions.Sales.DiscountApply,EnforcementMode.Enforced,cancellationToken);
            if(!apply.Allowed||apply.ShadowModeWouldDeny)return Forbid();
            var resolver=HttpContext.RequestServices.GetRequiredService<DiscountResolverService>();
            var effective=(await resolver.ResolveAsync(tenantId,new DiscountResolverRequest{CustomerId=sale.CustomerId},cancellationToken)).EffectiveDiscount;
            if(effective==null || effective.DiscountRuleId!=request.DiscountRuleId || !await SaleDiscountEvidence.CheckAsync(_dbContext,sale,product,effective,request.DiscountApprovedByUserId,lineTotal,discountValue,cancellationToken))
                return BadRequest(new{message="Regra ou aprovação de desconto inválida para o item."});
            source=effective.Source;ruleId=effective.DiscountRuleId;approvedBy=request.DiscountApprovedByUserId;
        }
        else if(request.DiscountApprovedByUserId.HasValue)return BadRequest(new{message="Aprovação sem regra."});
        else if(request.DiscountPercentage>0)
        {
            var apply=await engine.EvaluateAsync(tenantId,actor,Permissions.Sales.DiscountApply,EnforcementMode.Enforced,cancellationToken);
            var over=await engine.EvaluateAsync(tenantId,actor,Permissions.Sales.DiscountOverride,EnforcementMode.Enforced,cancellationToken);
            var policy=HttpContext.RequestServices.GetRequiredService<IPolicyEngine>();
            var decision=await policy.EvaluateSalesDiscountAsync(tenantId,actor,request.DiscountPercentage,apply.Allowed&&!apply.ShadowModeWouldDeny,over.Allowed&&!over.ShadowModeWouldDeny,cancellationToken);
            if(!decision.Allowed)return Forbid();
            source="manual";approvedBy=actor;
        }

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = id,
            BranchId = sale.BranchId,
            ProductId = request.ProductId,
            ProductVariantId = request.ProductVariantId,
            Description = request.Description ?? product.Name,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            LineTotal = lineTotal - discountValue,
            DiscountSource = source,
            DiscountRuleId = ruleId,
            DiscountPercentage = request.DiscountPercentage,
            DiscountValue = discountValue,
            DiscountApprovedByUserId = approvedBy,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.SaleItems.Add(saleItem);

        // Atualizar totais da venda
        var allItems = await _dbContext.SaleItems
            .Where(si => si.SaleId == id && si.TenantId == tenantId && si.DeletedAt == null)
            .ToListAsync(cancellationToken);
        allItems.Add(saleItem);

        sale.SubtotalAmount = allItems.Sum(si => si.LineTotal + si.DiscountValue);
        sale.DiscountAmount = allItems.Sum(si => si.DiscountValue);
        sale.TotalAmount = allItems.Sum(si => si.LineTotal);
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (ownTransaction != null) await ownTransaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetItems), new { id = sale.Id }, saleItem);
    }

    [HttpPost("{id:guid}/payments")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult<SalePayment>> AddPayment(Guid id, [FromBody] AddSalePaymentRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });
        var userId = TenantUserResolver.GetUserId(User);

        await using var ownTransaction = _dbContext.Database.CurrentTransaction == null
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        var sale = await LockSaleAsync(tenantId, id, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        if (sale.Status != "draft")
        {
            return BadRequest(new { message = "Apenas vendas em rascunho podem ter pagamentos adicionados." });
        }

        var cashSessionId = request.CashSessionId ?? sale.CashSessionId;
        if (cashSessionId.HasValue && !await _dbContext.CashSessions.AnyAsync(x => x.Id == cashSessionId.Value && x.TenantId == tenantId && x.BranchId == sale.BranchId, cancellationToken))
            return BadRequest(new { message = "Sessão de caixa inválida." });

        if (request.Amount <= 0 || decimal.Round(request.Amount,2)!=request.Amount || request.Method is not ("pix" or "cash" or "card" or "transfer" or "boleto" or "other"))
            return BadRequest(new { message = "Pagamento inválido." });
        if (cashSessionId != sale.CashSessionId) return BadRequest(new { message = "Pagamento deve pertencer à sessão de caixa da venda." });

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
            CreatedBy = userId
        };

        _dbContext.SalePayments.Add(payment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (ownTransaction != null) await ownTransaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = sale.Id }, payment);
    }

    private async Task<Sale?> LockSaleAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        var rows = await _dbContext.Sales.FromSqlInterpolated($"SELECT * FROM sales WHERE id = {id} AND tenant_id = {tenantId} AND deleted_at IS NULL FOR UPDATE").ToListAsync(ct);
        return rows.SingleOrDefault();
    }

    [HttpPost("{id:guid}/items/set")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> SetItems(Guid id, [FromBody] SetSaleItemsRequest request, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, ct)) return NotFound();
        if (request.Items == null || request.Items.Count == 0 || request.Items.Count > 500 || request.Items.Any(x => x == null)) return BadRequest(new { message = "Itens inválidos." });
        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var sale = await LockSaleAsync(tenantId, id, ct);
        if (sale == null || sale.Status != "draft") return Conflict(new { message = "Venda não está em rascunho." });
        var items = await _dbContext.SaleItems.Where(x => x.TenantId == tenantId && x.SaleId == id && x.DeletedAt == null).ToListAsync(ct);
        _dbContext.SaleItems.RemoveRange(items);
        await _dbContext.SaveChangesAsync(ct);
        foreach (var item in request.Items)
        {
            var result = await AddItem(id, item, ct);
            if (result.Result is not CreatedAtActionResult)
                return result.Result ?? BadRequest(new { message = "Item inválido." });
        }
        if(request.OrderDiscountAmount<0 || request.OrderDiscountAmount>sale.TotalAmount || decimal.Round(request.OrderDiscountAmount,2)!=request.OrderDiscountAmount)
            return BadRequest(new {message="Desconto global inválido."});
        if(request.OrderDiscountAmount>0)
        {
            var actor=TenantUserResolver.GetUserId(User);
            var engine=HttpContext.RequestServices.GetRequiredService<IPermissionEngine>();
            var apply=await engine.EvaluateAsync(tenantId,actor,Permissions.Sales.DiscountApply,EnforcementMode.Enforced,ct);
            var over=await engine.EvaluateAsync(tenantId,actor,Permissions.Sales.DiscountOverride,EnforcementMode.Enforced,ct);
            var policy=HttpContext.RequestServices.GetRequiredService<IPolicyEngine>();
            var lines=await _dbContext.SaleItems.Where(x=>x.TenantId==tenantId && x.SaleId==id && x.DeletedAt==null).OrderBy(x=>x.Id).ToListAsync(ct);
            var baseTotal=sale.TotalAmount;
            var remaining=request.OrderDiscountAmount;
            var remainingBase=baseTotal;
            foreach(var line in lines)
            {
                if(line.LineTotal==0)continue;
                // Sequential allocation against remaining base ensures exact cents and no negative line.
                var part=remainingBase==line.LineTotal?remaining:Math.Min(remaining,decimal.Round(remaining*line.LineTotal/remainingBase,2,MidpointRounding.AwayFromZero));
                part=Math.Min(line.LineTotal,part);
                var gross=line.LineTotal+line.DiscountValue;
                var percent=gross>0?(line.DiscountValue+part)*100m/gross:0m;
                var decision=await policy.EvaluateSalesDiscountAsync(tenantId,actor,percent,apply.Allowed&&!apply.ShadowModeWouldDeny,over.Allowed&&!over.ShadowModeWouldDeny,ct);
                if(!decision.Allowed)return Forbid();
                // Rule approvals authorize only the rule; they must not silently extend to a global discount.
                if(part>0 && line.DiscountRuleId.HasValue)return BadRequest(new {message="Não combine desconto por regra e desconto global sem nova aprovação."});
                remaining-=part;remainingBase-=line.LineTotal;
                line.DiscountValue+=part;line.LineTotal-=part;line.DiscountPercentage=percent;
                if(part>0){line.DiscountSource="manual";line.DiscountApprovedByUserId=actor;}
            }
            if(remaining!=0)return BadRequest(new {message="Não foi possível distribuir o desconto em centavos."});
            sale.DiscountAmount=lines.Sum(x=>x.DiscountValue);sale.TotalAmount=lines.Sum(x=>x.LineTotal);
            await _dbContext.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Ok(new { saleId = id, totalAmount = sale.TotalAmount });
    }

    [HttpPost("{id:guid}/payments/set")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> SetPayments(Guid id, [FromBody] SetSalePaymentsRequest request, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, ct)) return NotFound();
        if (request.Payments == null || request.Payments.Count == 0 || request.Payments.Count > 50 || request.Payments.Any(x => x == null)) return BadRequest(new { message = "Pagamentos inválidos." });
        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var sale = await LockSaleAsync(tenantId, id, ct);
        if (sale == null || sale.Status != "draft") return Conflict(new { message = "Venda não está em rascunho." });
        var paid=request.Payments.Sum(p=>p.Amount);
        var change=paid-sale.TotalAmount;
        if(request.Payments.Any(p=>p.Amount<=0 || decimal.Round(p.Amount,2)!=p.Amount) || change<0 || change>request.Payments.Where(p=>p.Method=="cash").Sum(p=>p.Amount))
            return BadRequest(new { message = "Pagamento insuficiente ou troco superior ao valor recebido em dinheiro." });
        var payments = await _dbContext.SalePayments.Where(x => x.TenantId == tenantId && x.SaleId == id).ToListAsync(ct);
        _dbContext.SalePayments.RemoveRange(payments);
        await _dbContext.SaveChangesAsync(ct);
        foreach (var payment in request.Payments)
        {
            var result = await AddPayment(id, payment, ct);
            if (result.Result is not CreatedAtActionResult)
                return result.Result ?? BadRequest(new { message = "Pagamento inválido." });
        }
        await tx.CommitAsync(ct);
        return Ok(new { saleId = id, paidAmount = paid, changeAmount = change, netAmount=sale.TotalAmount });
    }

    [HttpPost("{id:guid}/complete")]
    [RequirePermission(Permissions.Sales.Complete)]
    public async Task<ActionResult<Sale>> Complete(Guid id, [FromBody] CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });
        var userId = TenantUserResolver.GetUserId(User);
        
        var headerKey = Request.Headers.TryGetValue("Idempotency-Key", out var keys) ? keys.ToString() : null;
        if (!string.IsNullOrWhiteSpace(headerKey) && !string.IsNullOrWhiteSpace(request.IdempotencyKey) && headerKey != request.IdempotencyKey)
            return BadRequest(new { message = "Chaves de idempotência divergentes." });
        var idempotencyKey = headerKey ?? request.IdempotencyKey;
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return BadRequest(new { message = "Chave de idempotência obrigatória e limitada a 128 caracteres." });

        var dto = new OticaSaas.Application.Modules.Sales.DTOs.CompleteSaleDto
        {
            IdempotencyKey = idempotencyKey,
            SaleNumber = request.SaleNumber
        };

        var command = new CompleteSaleCommand(id, dto);
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.Error });
        }

        if (!await CanAccessSaleAsync(tenantId, result.Value, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });
        var sale = await _dbContext.Sales
            .Include(s => s.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == result.Value && s.TenantId == tenantId, cancellationToken);

        return Ok(sale);
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(Permissions.Sales.Cancel)]
    public async Task<ActionResult> Cancel(Guid id, [FromBody] OticaSaas.Application.Modules.Sales.DTOs.CancelSaleDto request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda não encontrada." });
        var command = new OticaSaas.Application.Modules.Sales.Commands.CancelSaleCommand(id, request);
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.Error });
        }

        return Ok(new { success = true, saleId = result.Value });
    }
}

public record CreateDraftRequest(
    Guid BranchId,
    Guid? CustomerId,
    Guid? DoctorId,
    Guid? SellerProfileId,
    Guid? CashSessionId,
    string? Notes,
    Guid? DraftId = null
);

public record AddSaleItemRequest(
    Guid ProductId,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    string? DiscountSource,
    Guid? DiscountRuleId,
    decimal DiscountPercentage,
    Guid? DiscountApprovedByUserId,
    Guid? ProductVariantId = null
);

public record AddSalePaymentRequest(
    Guid? CashSessionId,
    string Method,
    decimal Amount,
    string? ProviderRef,
    string? Notes
);

public record CompleteSaleRequest(
    string? SaleNumber,
    string? IdempotencyKey = null
);

public record SetSaleItemsRequest(IReadOnlyList<AddSaleItemRequest> Items, decimal OrderDiscountAmount=0m);
public record SetSalePaymentsRequest(IReadOnlyList<AddSalePaymentRequest> Payments);
