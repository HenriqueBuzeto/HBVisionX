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
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });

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
            return NotFound(new { message = "Venda nÃ£o encontrada." });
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
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });
        var details = await maintenanceService.GetSaleDetailsAsync(tenantId, id, cancellationToken);
        if (details == null)
        {
            return NotFound(new { message = "Detalhes da venda nÃ£o encontrados." });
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
            return BadRequest(new { message = "Cliente invÃ¡lido." });
        if (request.DoctorId.HasValue && !await _dbContext.Doctors.AnyAsync(x => x.Id == request.DoctorId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken))
            return BadRequest(new { message = "MÃ©dico invÃ¡lido." });
        if (request.SellerProfileId.HasValue && !await _dbContext.SellerProfiles.AnyAsync(x => x.Id == request.SellerProfileId.Value && x.TenantId == tenantId, cancellationToken))
            return BadRequest(new { message = "Perfil de vendedor invÃ¡lido." });
        if (request.CashSessionId.HasValue && !await _dbContext.CashSessions.AnyAsync(x => x.Id == request.CashSessionId.Value && x.TenantId == tenantId && x.BranchId == request.BranchId, cancellationToken))
            return BadRequest(new { message = "SessÃ£o de caixa invÃ¡lida." });

        if (request.DraftId == Guid.Empty) return BadRequest(new { message = "Identificador invÃ¡lido." });
        if (request.DraftId.HasValue)
        {
            var existing = await _dbContext.Sales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.DraftId.Value && s.TenantId == tenantId && s.BranchId == request.BranchId && s.DeletedAt == null, cancellationToken);
            if (existing != null)
            {
                if (existing.SellerUserId != userId || existing.CustomerId != request.CustomerId || existing.DoctorId != request.DoctorId || existing.CashSessionId != request.CashSessionId || existing.SellerProfileId != request.SellerProfileId || existing.Notes != request.Notes || existing.Status is not ("draft" or "completed"))
                    return Conflict(new { message = "O rascunho jÃ¡ existe com outro contexto." });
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
        catch (DbUpdateException) when (request.DraftId.HasValue) { return Conflict(new { message = "NÃ£o foi possÃ­vel reservar o rascunho. Tente novamente." }); }

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, sale);
    }

    [HttpGet("{id:guid}/items")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<ActionResult<IEnumerable<SaleItem>>> GetItems(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });

        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda nÃ£o encontrada." });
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
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });

        await using var ownTransaction = _dbContext.Database.CurrentTransaction == null
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        var sale = await LockSaleAsync(tenantId, id, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda nÃ£o encontrada." });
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
            return BadRequest(new { message = "Produto nÃ£o encontrado." });
        }

        if (request.Quantity <= 0 || request.UnitPrice < 0 || request.DiscountPercentage < 0 || request.DiscountPercentage > 100)
            return BadRequest(new { message = "Quantidade, preÃ§o ou desconto invÃ¡lido." });
        var actor = TenantUserResolver.GetUserId(User);
        var engine = HttpContext.RequestServices.GetRequiredService<IPermissionEngine>();
        if (request.ProductVariantId.HasValue && !await _dbContext.ProductVariants.AnyAsync(v =>
            v.Id == request.ProductVariantId.Value && v.TenantId == tenantId && v.ProductId == product.Id && v.IsActive && v.DeletedAt == null, cancellationToken))
            return BadRequest(new { message = "Variante invÃ¡lida." });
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
                return BadRequest(new{message="Regra ou aprovaÃ§Ã£o de desconto invÃ¡lida para o item."});
            source=effective.Source;ruleId=effective.DiscountRuleId;approvedBy=request.DiscountApprovedByUserId;
        }
        else if(request.DiscountApprovedByUserId.HasValue)return BadRequest(new{message="AprovaÃ§Ã£o sem regra."});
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
    public async Task<ActionResult<SalePaymentDto>> AddPayment(
        Guid id, 
        [FromBody] AddSalePaymentRequest request, 
        [FromServices] OticaSaas.Api.Security.Scopes.IBranchAccessService branchAccessService,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });
        var userId = TenantUserResolver.GetUserId(User);

        await using var ownTransaction = _dbContext.Database.CurrentTransaction == null
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        var sale = await LockSaleAsync(tenantId, id, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda nÃ£o encontrada." });
        }

        var isBranchAllowed = await branchAccessService.IsBranchAllowedAsync(tenantId, userId, sale.BranchId, cancellationToken);
        if (!isBranchAllowed)
        {
            return StatusCode(403, new { message = "UsuÃ¡rio nÃ£o possui autorizaÃ§Ã£o para operar na filial desta venda." });
        }

        if (sale.Status != "draft")
        {
            return BadRequest(new { message = "Apenas vendas em rascunho podem ter pagamentos adicionados." });
        }

        var cashSessionId = request.CashSessionId ?? sale.CashSessionId;
        if (cashSessionId.HasValue && !await _dbContext.CashSessions.AnyAsync(x => x.Id == cashSessionId.Value && x.TenantId == tenantId && x.BranchId == sale.BranchId, cancellationToken))
            return BadRequest(new { message = "Sessão de caixa inválida." });

        var isGiftCard = string.Equals(request.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(request.Method, "giftcard", StringComparison.OrdinalIgnoreCase);

        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || (!isGiftCard && request.Method is not ("pix" or "cash" or "card" or "transfer" or "boleto" or "other")))
            return BadRequest(new { message = "Pagamento inválido." });
        if (cashSessionId != sale.CashSessionId) return BadRequest(new { message = "Pagamento deve pertencer à sessão de caixa da venda." });

        var paymentId = Guid.NewGuid();
        var payment = new SalePayment
        {
            Id = paymentId,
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

        try
        {
            if (isGiftCard)
            {
                if (string.IsNullOrWhiteSpace(request.ProviderRef))
                {
                    if (ownTransaction != null) await ownTransaction.RollbackAsync(cancellationToken);
                    return BadRequest(new { message = "Código do Vale-presente (ProviderRef) é obrigatório." });
                }

                var redeemCmd = new OticaSaas.Application.Modules.GiftCards.Commands.RedeemGiftCardCommand
                {
                    TenantId = tenantId,
                    RedeemingBranchId = sale.BranchId,
                    SaleId = sale.Id,
                    Code = request.ProviderRef.Trim(),
                    Amount = request.Amount,
                    IdempotencyKey = $"REDEEM_PAY_{sale.Id}_{payment.Id}"
                };

                await _mediator.Send(redeemCmd, cancellationToken);
            }

            _dbContext.SalePayments.Add(payment);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Somente o coordenador dono da transação efetua commit; chamadas internas participam da transação ambiente.
            if (ownTransaction != null) await ownTransaction.CommitAsync(cancellationToken);
        }
        catch (OticaSaas.Application.Common.Exceptions.ValidationException valEx)
        {
            if (ownTransaction != null) await ownTransaction.RollbackAsync(cancellationToken);
            return BadRequest(new { message = valEx.Message });
        }
        catch (Exception ex)
        {
            if (ownTransaction != null) await ownTransaction.RollbackAsync(cancellationToken);
            return StatusCode(500, new { message = "Falha interna ao registrar pagamento.", detail = ex.Message });
        }

        var maskedRef = isGiftCard && !string.IsNullOrWhiteSpace(payment.ProviderRef) && payment.ProviderRef.Length > 4
            ? new string('*', payment.ProviderRef.Length - 4) + payment.ProviderRef.Substring(payment.ProviderRef.Length - 4)
            : payment.ProviderRef;

        var dto = new SalePaymentDto(
            payment.Id,
            payment.SaleId,
            payment.BranchId,
            payment.CashSessionId,
            payment.Method,
            payment.Amount,
            payment.PaidAt,
            maskedRef,
            payment.Notes,
            payment.CreatedAt);

        return CreatedAtAction(nameof(Get), new { id = sale.Id }, dto);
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
        if (request.Items == null || request.Items.Count == 0 || request.Items.Count > 500 || request.Items.Any(x => x == null)) return BadRequest(new { message = "Itens invÃ¡lidos." });
        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var sale = await LockSaleAsync(tenantId, id, ct);
        if (sale == null || sale.Status != "draft") return Conflict(new { message = "Venda nÃ£o estÃ¡ em rascunho." });
        var items = await _dbContext.SaleItems.Where(x => x.TenantId == tenantId && x.SaleId == id && x.DeletedAt == null).ToListAsync(ct);
        _dbContext.SaleItems.RemoveRange(items);
        await _dbContext.SaveChangesAsync(ct);
        foreach (var item in request.Items)
        {
            var result = await AddItem(id, item, ct);
            if (result.Result is not CreatedAtActionResult)
                return result.Result ?? BadRequest(new { message = "Item invÃ¡lido." });
        }
        if(request.OrderDiscountAmount<0 || request.OrderDiscountAmount>sale.TotalAmount || decimal.Round(request.OrderDiscountAmount,2)!=request.OrderDiscountAmount)
            return BadRequest(new {message="Desconto global invÃ¡lido."});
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
                if(part>0 && line.DiscountRuleId.HasValue)return BadRequest(new {message="NÃ£o combine desconto por regra e desconto global sem nova aprovaÃ§Ã£o."});
                remaining-=part;remainingBase-=line.LineTotal;
                line.DiscountValue+=part;line.LineTotal-=part;line.DiscountPercentage=percent;
                if(part>0){line.DiscountSource="manual";line.DiscountApprovedByUserId=actor;}
            }
            if(remaining!=0)return BadRequest(new {message="NÃ£o foi possÃ­vel distribuir o desconto em centavos."});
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
        var userId = TenantUserResolver.GetUserId(User);
        if (request.Payments == null || request.Payments.Count == 0 || request.Payments.Count > 50 || request.Payments.Any(x => x == null))
            return BadRequest(new { message = "Pagamentos inválidos." });

        await using var tx = await _dbContext.Database.BeginTransactionAsync(ct);
        var sale = await LockSaleAsync(tenantId, id, ct);
        if (sale == null)
        {
            await tx.RollbackAsync(ct);
            return NotFound(new { message = "Venda não encontrada." });
        }

        // Cross-tenant já retorna 404 acima (LockSaleAsync filtra por tenantId).
        // Para mesmo tenant sem acesso à filial da venda, retorna 403 Forbidden.
        if (!await _branchAccess.IsBranchAllowedAsync(tenantId, userId, sale.BranchId, ct))
        {
            await tx.RollbackAsync(ct);
            return StatusCode(403, new { message = "Usuário não possui autorização para operar na filial desta venda." });
        }

        if (sale.Status != "draft")
        {
            await tx.RollbackAsync(ct);
            return Conflict(new { message = "Venda não está em rascunho." });
        }

        var paid = request.Payments.Sum(p => p.Amount);
        var change = paid - sale.TotalAmount;
        if (request.Payments.Any(p => p.Amount <= 0 || decimal.Round(p.Amount, 2) != p.Amount) || change < 0 || change > request.Payments.Where(p => p.Method == "cash").Sum(p => p.Amount))
        {
            await tx.RollbackAsync(ct);
            return BadRequest(new { message = "Pagamento insuficiente ou troco superior ao valor recebido em dinheiro." });
        }

        var hasExplicitIdempotencyKey = Request.Headers.TryGetValue("Idempotency-Key", out var idemVals) && !string.IsNullOrWhiteSpace(idemVals);
        var operationKey = hasExplicitIdempotencyKey
            ? idemVals.ToString().Trim()
            : $"SETPAY_{sale.Id}_{Guid.NewGuid():N}";

        var existingPayments = await _dbContext.SalePayments
            .Where(x => x.TenantId == tenantId && x.SaleId == id)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        // Retry idempotente: se a chave explícita já foi processada para esta venda, retorna o estado atual sem estornar/redebitar.
        if (hasExplicitIdempotencyKey && existingPayments.Count > 0)
        {
            var alreadyProcessed = await _dbContext.GiftCardTransactions
                .AsNoTracking()
                .AnyAsync(t => t.TenantId == tenantId && t.SaleId == sale.Id && t.IdempotencyKey.StartsWith($"REDEEM_{operationKey}_IDX_"), ct);
            if (alreadyProcessed)
            {
                await tx.RollbackAsync(ct);
                var existingSanitized = existingPayments.Select(entity =>
                {
                    var isGc = string.Equals(entity.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(entity.Method, "giftcard", StringComparison.OrdinalIgnoreCase);
                    var masked = isGc && !string.IsNullOrWhiteSpace(entity.ProviderRef) && entity.ProviderRef.Length > 4
                        ? new string('*', entity.ProviderRef.Length - 4) + entity.ProviderRef.Substring(entity.ProviderRef.Length - 4)
                        : entity.ProviderRef;
                    return new SalePaymentDto(entity.Id, entity.SaleId, entity.BranchId, entity.CashSessionId, entity.Method, entity.Amount, entity.PaidAt, masked, entity.Notes, entity.CreatedAt);
                }).ToList();
                return Ok(new { success = true, saleId = id, count = existingSanitized.Count, paidAmount = existingPayments.Sum(x => x.Amount), changeAmount = Math.Max(0m, existingPayments.Sum(x => x.Amount) - sale.TotalAmount), netAmount = sale.TotalAmount, payments = existingSanitized });
            }
        }

        // Reverter consumos anteriores de Vale-Presente antes de aplicar nova composição (append-only ledger)
        if (existingPayments.Any(prev =>
            string.Equals(prev.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(prev.Method, "giftcard", StringComparison.OrdinalIgnoreCase)))
        {
            var revCmd = new OticaSaas.Application.Modules.GiftCards.Commands.ReverseGiftCardCommand
            {
                TenantId = tenantId,
                SaleId = sale.Id,
                IdempotencyKey = $"REV_{operationKey}"
            };
            await _mediator.Send(revCmd, ct);
        }

        _dbContext.SalePayments.RemoveRange(existingPayments);
        await _dbContext.SaveChangesAsync(ct);

        var idx = 0;
        var sanitizedList = new List<SalePaymentDto>();
        foreach (var p in request.Payments)
        {
            var isGiftCard = string.Equals(p.Method, "gift_card", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(p.Method, "giftcard", StringComparison.OrdinalIgnoreCase);
            if (!isGiftCard && p.Method is not ("pix" or "cash" or "card" or "transfer" or "boleto" or "other"))
            {
                await tx.RollbackAsync(ct);
                return BadRequest(new { message = "Pagamento inválido." });
            }

            var cashSessionId = p.CashSessionId ?? sale.CashSessionId;
            if (cashSessionId != sale.CashSessionId)
            {
                await tx.RollbackAsync(ct);
                return BadRequest(new { message = "Pagamento deve pertencer à sessão de caixa da venda." });
            }

            if (isGiftCard)
            {
                if (string.IsNullOrWhiteSpace(p.ProviderRef))
                {
                    await tx.RollbackAsync(ct);
                    return BadRequest(new { message = "Código do Vale-presente (ProviderRef) é obrigatório." });
                }

                try
                {
                    var redeemCmd = new OticaSaas.Application.Modules.GiftCards.Commands.RedeemGiftCardCommand
                    {
                        TenantId = tenantId,
                        RedeemingBranchId = sale.BranchId,
                        SaleId = sale.Id,
                        Code = p.ProviderRef.Trim(),
                        Amount = p.Amount,
                        IdempotencyKey = $"REDEEM_{operationKey}_IDX_{idx}"
                    };
                    await _mediator.Send(redeemCmd, ct);
                }
                catch (OticaSaas.Application.Common.Exceptions.ValidationException valEx)
                {
                    await tx.RollbackAsync(ct);
                    return BadRequest(new { message = valEx.Message });
                }
            }

            var entity = new SalePayment
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SaleId = id,
                BranchId = sale.BranchId,
                CashSessionId = cashSessionId,
                Method = p.Method,
                Amount = p.Amount,
                PaidAt = DateTimeOffset.UtcNow,
                ProviderRef = p.ProviderRef,
                Notes = p.Notes,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _dbContext.SalePayments.Add(entity);

            var masked = isGiftCard && !string.IsNullOrWhiteSpace(entity.ProviderRef) && entity.ProviderRef.Length > 4
                ? new string('*', entity.ProviderRef.Length - 4) + entity.ProviderRef.Substring(entity.ProviderRef.Length - 4)
                : entity.ProviderRef;
            sanitizedList.Add(new SalePaymentDto(entity.Id, entity.SaleId, entity.BranchId, entity.CashSessionId, entity.Method, entity.Amount, entity.PaidAt, masked, entity.Notes, entity.CreatedAt));
            idx++;
        }

        await _dbContext.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { success = true, saleId = id, count = sanitizedList.Count, paidAmount = paid, changeAmount = change, netAmount = sale.TotalAmount, payments = sanitizedList });
    }

    [HttpPost("{id:guid}/complete")]
    [RequirePermission(Permissions.Sales.Complete)]
    public async Task<ActionResult<Sale>> Complete(Guid id, [FromBody] CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });
        var userId = TenantUserResolver.GetUserId(User);
        
        var headerKey = Request.Headers.TryGetValue("Idempotency-Key", out var keys) ? keys.ToString().Trim() : null;
        var bodyKey = request?.IdempotencyKey?.Trim();
        if (!string.IsNullOrWhiteSpace(headerKey) && !string.IsNullOrWhiteSpace(bodyKey) && headerKey != bodyKey)
            return BadRequest(new { message = "Chaves de idempotÃªncia divergentes." });
        var idempotencyKey = !string.IsNullOrWhiteSpace(headerKey) ? headerKey : bodyKey;
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            return BadRequest(new { message = "Chave de idempotÃªncia obrigatÃ³ria e limitada a 128 caracteres." });

        var dto = new OticaSaas.Application.Modules.Sales.DTOs.CompleteSaleDto
        {
            IdempotencyKey = idempotencyKey,
            SaleNumber = request?.SaleNumber
        };

        var command = new CompleteSaleCommand(id, dto);
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.Error });
        }

        if (!await CanAccessSaleAsync(tenantId, result.Value, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });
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
        if (!await CanAccessSaleAsync(tenantId, id, cancellationToken)) return NotFound(new { message = "Venda nÃ£o encontrada." });
        var command = new OticaSaas.Application.Modules.Sales.Commands.CancelSaleCommand(id, request);
        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new { message = result.Error });
        }

        return Ok(new { success = true, saleId = result.Value });
    }

    [HttpPost("{id:guid}/attach-prescription")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> AttachPrescription(
        Guid id,
        [FromBody] AttachPrescriptionRequest request,
        [FromServices] OticaSaas.Application.Modules.Sales.Services.ISaleCompletionService saleCompletionService,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userIdStr = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            userId = Guid.Empty;
        }

        try
        {
            var os = await saleCompletionService.AttachPrescriptionAndGenerateOSAsync(
                tenantId,
                userId,
                id,
                request.PrescriptionId,
                cancellationToken);

            return Ok(new
            {
                success = true,
                saleId = id,
                opticalServiceOrderId = os.Id,
                orderNumber = os.OrderNumber,
                status = os.Status.ToString()
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

public record AttachPrescriptionRequest(Guid PrescriptionId);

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

public record SetSaleItemsRequest(IReadOnlyList<AddSaleItemRequest> Items, decimal OrderDiscountAmount = 0m);
public record SetSalePaymentsRequest(IReadOnlyList<AddSalePaymentRequest> Payments);
public record SetSalePaymentsPayload(List<AddSalePaymentRequest> Payments);

public record SalePaymentDto(
    Guid Id,
    Guid SaleId,
    Guid BranchId,
    Guid? CashSessionId,
    string Method,
    decimal Amount,
    DateTimeOffset PaidAt,
    string? MaskedProviderRef,
    string? Notes,
    DateTimeOffset CreatedAt
);
