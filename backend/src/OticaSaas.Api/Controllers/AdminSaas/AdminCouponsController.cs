using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Application.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/coupons")]
[InternalAdminAuthorize]
public sealed class AdminCouponsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IInternalAuditService _auditService;

    public AdminCouponsController(AppDbContext dbContext, IInternalAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    /// <summary>
    /// Listagem de todos os cupons cadastrados. Aberto para visualização de toda a equipe administrativa.
    /// </summary>
    [HttpGet]
    [InternalAdminAuthorize("admin.coupons.view")]
    public async Task<IActionResult> ListCoupons(CancellationToken cancellationToken)
    {
        try
        {
            var coupons = await _dbContext.PlatformCoupons
                .Include(c => c.TargetLegalEntity)
                .Include(c => c.TargetTenant)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.Code,
                    c.Description,
                    c.DiscountType,
                    c.DiscountValue,
                    c.MaxUses,
                    c.UsesCount,
                    c.DurationMonths,
                    ValidFrom = c.ValidFrom.ToString("yyyy-MM-dd"),
                    ValidUntil = c.ValidUntil.HasValue ? c.ValidUntil.Value.ToString("yyyy-MM-dd") : null,
                    c.TargetLegalEntityId,
                    TargetLegalEntityName = c.TargetLegalEntity != null ? c.TargetLegalEntity.RazaoSocial : null,
                    TargetLegalEntityCnpj = c.TargetLegalEntity != null ? c.TargetLegalEntity.Cnpj : null,
                    c.TargetTenantId,
                    TargetTenantName = c.TargetTenant != null ? c.TargetTenant.Name : null,
                    c.TargetPlanCode,
                    c.MinimumAmount,
                    c.IsActive,
                    c.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return Ok(coupons);
        }
        catch (Exception ex)
        {
            return Ok(new List<object>());
        }
    }

    /// <summary>
    /// Retorna as empresas / clientes elegíveis para vinculação de cupom exclusivo.
    /// </summary>
    [HttpGet("clients")]
    [InternalAdminAuthorize("admin.coupons.view")]
    public async Task<IActionResult> ListEligibleClients(CancellationToken cancellationToken)
    {
        var clients = await _dbContext.PlatformLegalEntities
            .AsNoTracking()
            .OrderBy(e => e.RazaoSocial)
            .Select(e => new
            {
                e.Id,
                e.Cnpj,
                LegalName = e.RazaoSocial,
                TradeName = e.NomeFantasia
            })
            .ToListAsync(cancellationToken);

        return Ok(clients);
    }

    /// <summary>
    /// Validação e cálculo em tempo real de cupom para inserção pelo cliente ou operador no checkout/contrato/fatura.
    /// </summary>
    [HttpPost("validate")]
    public async Task<IActionResult> ValidateCoupon([FromBody] ValidateCouponRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
        {
            return BadRequest(new { valid = false, message = "Código do cupom é obrigatório." });
        }

        var normalizedCode = request.Code.Trim().ToUpper();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var coupon = await _dbContext.PlatformCoupons
            .Include(c => c.TargetLegalEntity)
            .FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);

        if (coupon == null)
        {
            return NotFound(new { valid = false, message = "Cupom inexistente ou inválido." });
        }

        if (!coupon.IsActive)
        {
            return BadRequest(new { valid = false, message = "Este cupom foi desativado." });
        }

        if (coupon.ValidFrom > today)
        {
            return BadRequest(new { valid = false, message = $"Este cupom só passa a valer a partir de {coupon.ValidFrom:dd/MM/yyyy}." });
        }

        if (coupon.ValidUntil.HasValue && coupon.ValidUntil.Value < today)
        {
            return BadRequest(new { valid = false, message = $"Este cupom expirou em {coupon.ValidUntil.Value:dd/MM/yyyy}." });
        }

        if (coupon.MaxUses.HasValue && coupon.UsesCount >= coupon.MaxUses.Value)
        {
            return BadRequest(new { valid = false, message = "Limite máximo de utilizações deste cupom já foi atingido." });
        }

        // Validação de CNPJ ou Entidade selecionada
        if (coupon.TargetLegalEntityId.HasValue && request.LegalEntityId.HasValue && coupon.TargetLegalEntityId.Value != request.LegalEntityId.Value)
        {
            return BadRequest(new { valid = false, message = "Este cupom é exclusivo para outra empresa/CNPJ contratante." });
        }

        if (coupon.TargetTenantId.HasValue && request.TenantId.HasValue && coupon.TargetTenantId.Value != request.TenantId.Value)
        {
            return BadRequest(new { valid = false, message = "Este cupom é restrito a uma empresa específica." });
        }

        if (!string.IsNullOrWhiteSpace(coupon.TargetPlanCode) && !string.IsNullOrWhiteSpace(request.PlanCode) && 
            !string.Equals(coupon.TargetPlanCode, request.PlanCode, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { valid = false, message = $"Este cupom só é aplicável ao plano {coupon.TargetPlanCode}." });
        }

        if (coupon.MinimumAmount.HasValue && request.BaseAmount < coupon.MinimumAmount.Value)
        {
            return BadRequest(new { valid = false, message = $"Valor mínimo para aplicar este cupom é de R$ {coupon.MinimumAmount.Value:N2}." });
        }

        // Cálculo exato e matemático do desconto
        decimal discountAmount = 0.00m;
        decimal discountPercentage = 0.00m;

        if (coupon.DiscountType == "percentage")
        {
            discountPercentage = Math.Clamp(coupon.DiscountValue, 0.00m, 100.00m);
            discountAmount = Math.Round((request.BaseAmount * discountPercentage) / 100m, 2);
        }
        else // fixed amount
        {
            discountAmount = Math.Min(coupon.DiscountValue, request.BaseAmount);
            discountPercentage = request.BaseAmount > 0 
                ? Math.Round((discountAmount / request.BaseAmount) * 100m, 2) 
                : 0.00m;
        }

        decimal finalAmount = Math.Max(0.00m, request.BaseAmount - discountAmount);

        return Ok(new
        {
            valid = true,
            code = coupon.Code,
            description = coupon.Description,
            discountType = coupon.DiscountType,
            discountValue = coupon.DiscountValue,
            durationMonths = coupon.DurationMonths,
            calculated = new
            {
                baseAmount = request.BaseAmount,
                discountPercentage,
                discountAmount,
                finalAmount
            }
        });
    }

    /// <summary>
    /// Criação de novo cupom. Exclusivo para o CEO (Master Owner / admin.coupons.manage).
    /// </summary>
    [HttpPost]
    [InternalAdminAuthorize("admin.coupons.manage")]
    public async Task<IActionResult> CreateCoupon([FromBody] CreatePlatformCouponRequest request, CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(request.Code))
        {
            return BadRequest(new { message = "Código do cupom é obrigatório." });
        }

        var normalizedCode = request.Code.Trim().ToUpper();

        var exists = await _dbContext.PlatformCoupons.AnyAsync(c => c.Code == normalizedCode, cancellationToken);
        if (exists)
        {
            return BadRequest(new { message = "Já existe um cupom com este código." });
        }

        if (request.DiscountValue <= 0)
        {
            return BadRequest(new { message = "O valor do desconto deve ser maior que zero." });
        }

        if (request.DiscountType == "percentage" && request.DiscountValue > 100)
        {
            return BadRequest(new { message = "Desconto percentual não pode exceder 100%." });
        }

        var validFrom = !string.IsNullOrWhiteSpace(request.ValidFrom) && DateOnly.TryParse(request.ValidFrom, out var vf) 
            ? vf 
            : DateOnly.FromDateTime(DateTime.UtcNow);

        DateOnly? validUntil = null;
        if (!string.IsNullOrWhiteSpace(request.ValidUntil))
        {
            if (DateOnly.TryParse(request.ValidUntil, out var vu))
            {
                validUntil = vu;
            }
            else if (DateTime.TryParse(request.ValidUntil, out var dt))
            {
                validUntil = DateOnly.FromDateTime(dt);
            }
        }

        var coupon = new PlatformCoupon
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Description = request.Description?.Trim() ?? string.Empty,
            DiscountType = request.DiscountType == "fixed" ? "fixed" : "percentage",
            DiscountValue = request.DiscountValue,
            MaxUses = request.MaxUses > 0 ? request.MaxUses : null,
            UsesCount = 0,
            DurationMonths = request.DurationMonths > 0 ? request.DurationMonths : null,
            ValidFrom = validFrom,
            ValidUntil = validUntil,
            TargetLegalEntityId = request.TargetLegalEntityId,
            TargetTenantId = request.TargetTenantId,
            TargetPlanCode = !string.IsNullOrWhiteSpace(request.TargetPlanCode) ? request.TargetPlanCode.Trim().ToUpper() : null,
            MinimumAmount = request.MinimumAmount > 0 ? request.MinimumAmount : null,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = actorUserId
        };

        _dbContext.PlatformCoupons.Add(coupon);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "PLATFORM_COUPON_CREATED",
            "PlatformCoupon",
            coupon.Id.ToString(),
            $"Cupom comercial '{coupon.Code}' criado pelo CEO. Desconto: {coupon.DiscountValue} ({coupon.DiscountType}).",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            newValues: coupon,
            cancellationToken: cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { message = "Cupom criado com sucesso!", id = coupon.Id });
    }

    /// <summary>
    /// Alteração de cupom existente. Exclusivo para o CEO (admin.coupons.manage).
    /// </summary>
    [HttpPut("{id:guid}")]
    [InternalAdminAuthorize("admin.coupons.manage")]
    public async Task<IActionResult> UpdateCoupon(Guid id, [FromBody] UpdatePlatformCouponRequest request, CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();

        var coupon = await _dbContext.PlatformCoupons.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (coupon == null)
        {
            return NotFound(new { message = "Cupom não encontrado." });
        }

        var oldValues = new { coupon.Code, coupon.DiscountValue, coupon.DiscountType, coupon.IsActive };

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            coupon.Description = request.Description.Trim();
        }

        if (request.DiscountValue > 0)
        {
            if (request.DiscountType == "percentage" && request.DiscountValue > 100)
            {
                return BadRequest(new { message = "Desconto percentual não pode exceder 100%." });
            }
            coupon.DiscountValue = request.DiscountValue;
            coupon.DiscountType = request.DiscountType == "fixed" ? "fixed" : "percentage";
        }

        coupon.MaxUses = request.MaxUses > 0 ? request.MaxUses : null;
        coupon.DurationMonths = request.DurationMonths > 0 ? request.DurationMonths : null;
        coupon.TargetLegalEntityId = request.TargetLegalEntityId;
        coupon.TargetTenantId = request.TargetTenantId;
        coupon.TargetPlanCode = !string.IsNullOrWhiteSpace(request.TargetPlanCode) ? request.TargetPlanCode.Trim().ToUpper() : null;
        coupon.MinimumAmount = request.MinimumAmount > 0 ? request.MinimumAmount : null;
        coupon.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.ValidUntil) && DateOnly.TryParse(request.ValidUntil, out var vu))
        {
            coupon.ValidUntil = vu;
        }

        coupon.UpdatedAt = DateTimeOffset.UtcNow;
        coupon.UpdatedBy = actorUserId;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "PLATFORM_COUPON_UPDATED",
            "PlatformCoupon",
            coupon.Id.ToString(),
            $"Cupom '{coupon.Code}' atualizado pelo CEO.",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            oldValues: oldValues,
            newValues: coupon,
            cancellationToken: cancellationToken);

        return Ok(new { message = "Cupom atualizado com sucesso!" });
    }

    /// <summary>
    /// Aplicação direta do cupom a uma cobrança ou fatura existente por um operador ou CEO.
    /// </summary>
    [HttpPost("apply-to-invoice")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> ApplyToInvoice([FromBody] ApplyCouponToInvoiceRequest request, CancellationToken cancellationToken)
    {
        var actorUserId = GetCurrentUserId();

        var invoice = await _dbContext.SubscriptionInvoices
            .Include(i => i.Branch)
            .Include(i => i.LegalEntity)
            .FirstOrDefaultAsync(i => i.Id == request.InvoiceId, cancellationToken);

        if (invoice == null)
        {
            return NotFound(new { message = "Fatura não encontrada." });
        }

        if (invoice.Status != "open" && invoice.Status != "pending")
        {
            return BadRequest(new { message = "Só é possível aplicar cupom a cobranças abertas." });
        }

        var normalizedCode = request.CouponCode.Trim().ToUpper();
        var coupon = await _dbContext.PlatformCoupons.FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);

        if (coupon == null || !coupon.IsActive)
        {
            return BadRequest(new { message = "Cupom inválido ou inativo." });
        }

        // Validação de empresa alvo se restrita
        if (coupon.TargetLegalEntityId.HasValue && invoice.LegalEntityId.HasValue && coupon.TargetLegalEntityId.Value != invoice.LegalEntityId.Value)
        {
            return BadRequest(new { message = "Este cupom não é válido para a entidade legal desta fatura." });
        }

        decimal baseAmount = invoice.BaseAmount > 0 ? invoice.BaseAmount : invoice.Amount;
        decimal discountAmount = 0.00m;
        decimal discountPercentage = 0.00m;

        if (coupon.DiscountType == "percentage")
        {
            discountPercentage = Math.Clamp(coupon.DiscountValue, 0.00m, 100.00m);
            discountAmount = Math.Round((baseAmount * discountPercentage) / 100m, 2);
        }
        else
        {
            discountAmount = Math.Min(coupon.DiscountValue, baseAmount);
            discountPercentage = baseAmount > 0 ? Math.Round((discountAmount / baseAmount) * 100m, 2) : 0.00m;
        }

        decimal finalAmount = Math.Max(0.00m, baseAmount - discountAmount);

        invoice.BaseAmount = baseAmount;
        invoice.DiscountAmount = discountAmount;
        invoice.DiscountPercentage = discountPercentage;
        invoice.FinalAmount = finalAmount;
        invoice.Amount = finalAmount;
        invoice.AppliedCouponCode = coupon.Code;
        invoice.SettlementClassification = finalAmount == 0.00m ? "full_complimentary" : "coupon_discount";

        coupon.UsesCount++;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            actorUserId,
            "COUPON_APPLIED_TO_INVOICE",
            "SubscriptionInvoice",
            invoice.Id.ToString(),
            $"Cupom '{coupon.Code}' aplicado à fatura {invoice.InvoiceNumber}. Desconto de R$ {discountAmount:N2} ({discountPercentage}%). Valor final: R$ {finalAmount:N2}.",
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            HttpContext.Request.Headers["User-Agent"].ToString(),
            newValues: new { invoice.InvoiceNumber, coupon.Code, discountAmount, finalAmount },
            cancellationToken: cancellationToken);

        return Ok(new
        {
            message = "Cupom aplicado com sucesso à cobrança!",
            invoiceNumber = invoice.InvoiceNumber,
            baseAmount,
            discountAmount,
            discountPercentage,
            finalAmount
        });
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }
}

public record ValidateCouponRequest(string Code, decimal BaseAmount, Guid? LegalEntityId, Guid? TenantId, string? PlanCode);

public record CreatePlatformCouponRequest(
    string Code,
    string Description,
    string DiscountType,
    decimal DiscountValue,
    int? MaxUses,
    int? DurationMonths,
    string? ValidFrom,
    string? ValidUntil,
    Guid? TargetLegalEntityId,
    Guid? TargetTenantId,
    string? TargetPlanCode,
    decimal? MinimumAmount);

public record UpdatePlatformCouponRequest(
    string Description,
    string DiscountType,
    decimal DiscountValue,
    int? MaxUses,
    int? DurationMonths,
    string? ValidUntil,
    Guid? TargetLegalEntityId,
    Guid? TargetTenantId,
    string? TargetPlanCode,
    decimal? MinimumAmount,
    bool IsActive);

public record ApplyCouponToInvoiceRequest(Guid InvoiceId, string CouponCode);
