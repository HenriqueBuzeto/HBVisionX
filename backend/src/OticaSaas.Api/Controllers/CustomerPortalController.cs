using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Api.Common;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services;
using AppCustomerConsentService = OticaSaas.Application.Services.CustomerConsentService;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize(Roles = "customer")]
[Route("api/customer")]
public sealed class CustomerPortalController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly AppCustomerConsentService _consentService;
    private readonly AuditLogService _audit;
    private readonly IServiceProvider _serviceProvider;

    public CustomerPortalController(
        AppDbContext dbContext,
        AppCustomerConsentService consentService,
        AuditLogService audit,
        IServiceProvider serviceProvider)
    {
        _dbContext = dbContext;
        _consentService = consentService;
        _audit = audit;
        _serviceProvider = serviceProvider;
    }

    private (Guid customerId, Guid tenantId) GetCurrentCustomerAndTenant()
    {
        var subClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var tenantClaim = User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(subClaim) || string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();

        return (Guid.Parse(subClaim), Guid.Parse(tenantClaim));
    }

    private async Task<List<Guid>> GetAllowedCustomerIdsAsync(Guid customerId, Guid tenantId, CancellationToken cancellationToken)
    {
        var allowed = new List<Guid> { customerId };
        var dependentIds = await _dbContext.CustomerDependents
            .Where(x => x.TenantId == tenantId && x.ResponsibleCustomerId == customerId)
            .Select(x => x.DependentCustomerId)
            .ToListAsync(cancellationToken);
        allowed.AddRange(dependentIds);
        return allowed;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == customerId && x.TenantId == tenantId, cancellationToken);

        if (customer == null) return NotFound("Cliente não encontrado.");

        var account = await _dbContext.CustomerPortalAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CustomerId == customerId && x.TenantId == tenantId, cancellationToken);

        var maskedName = customer.Name;
        if (!string.IsNullOrWhiteSpace(customer.Name))
        {
            var parts = customer.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
            {
                maskedName = $"{parts[0]} {parts[1][0]}.";
            }
            else
            {
                maskedName = parts[0];
            }
        }

        return Ok(new
        {
            Name = maskedName,
            Email = account?.Email,
            IsActive = account?.IsActive ?? false,
            EmailConfirmed = account?.EmailConfirmed ?? false,
            LastLoginAt = account?.LastLoginAt
        });
    }

    [HttpGet("purchases")]
    public async Task<IActionResult> GetPurchases(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var sales = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .ThenInclude(i => i.Product)
            .Where(s => s.CustomerId.HasValue && allowedIds.Contains(s.CustomerId.Value) && s.TenantId == tenantId && s.DeletedAt == null)
            .OrderByDescending(s => s.SoldAt)
            .ToListAsync(cancellationToken);

        var response = sales.Select(s => new
        {
            s.Id,
            s.CustomerId,
            s.SoldAt,
            s.TotalAmount,
            s.Status,
            Products = s.Items.Select(i => new
            {
                i.ProductId,
                ProductName = i.Product?.Name ?? "Produto",
                i.Quantity,
                i.UnitPrice
            }),
            FinancialStatus = s.Status == "paid" ? "Liquidado" : "Pendente"
        });

        return Ok(response);
    }

    [HttpGet("work-orders")]
    public async Task<IActionResult> GetWorkOrders(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var workOrders = await _dbContext.OpticalWorkOrders
            .AsNoTracking()
            .Include(w => w.Laboratory)
            .Where(w => allowedIds.Contains(w.CustomerId) && w.TenantId == tenantId && w.DeletedAt == null)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync(cancellationToken);

        var workOrderIds = workOrders.Select(w => w.Id).ToList();
        var timelines = await _dbContext.OpticalWorkOrderTimelines
            .AsNoTracking()
            .Where(t => workOrderIds.Contains(t.OpticalWorkOrderId) && t.TenantId == tenantId)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        var response = workOrders.Select(w => new
        {
            w.Id,
            w.CustomerId,
            w.TrackingCode,
            w.Status,
            LaboratoryName = w.Laboratory?.Name ?? "Laboratório Interno",
            w.PromisedDate,
            w.DeliveredAt,
            Timeline = timelines.Where(t => t.OpticalWorkOrderId == w.Id).Select(t => new
            {
                Status = t.NewStatus,
                t.Description,
                t.CreatedAt
            })
        });

        return Ok(response);
    }

    [HttpGet("prescriptions")]
    public async Task<IActionResult> GetPrescriptions(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var prescriptions = await _dbContext.Prescriptions
            .AsNoTracking()
            .Include(p => p.Doctor)
            .Where(p => allowedIds.Contains(p.CustomerId) && p.TenantId == tenantId && p.DeletedAt == null)
            .OrderByDescending(p => p.ExamDate)
            .ToListAsync(cancellationToken);

        var response = prescriptions.Select(p => new
        {
            p.Id,
            p.CustomerId,
            DoctorName = p.Doctor?.Name ?? "Médico",
            p.ExamDate,
            ExpirationDate = p.ExamDate.AddYears(1),
            SphericalRight = p.OdSpherical,
            CylindricalRight = p.OdCylinder,
            SphericalLeft = p.OeSpherical,
            CylindricalLeft = p.OeCylinder
        });

        return Ok(response);
    }

    [HttpGet("warranties")]
    public async Task<IActionResult> GetWarranties(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        var warranties = await _dbContext.WarrantyCertificates
            .AsNoTracking()
            .Include(w => w.Product)
            .Where(w => allowedIds.Contains(w.CustomerId) && w.TenantId == tenantId)
            .OrderByDescending(w => w.WarrantyEndDate)
            .ToListAsync(cancellationToken);

        var response = warranties.Select(w => new
        {
            w.Id,
            w.CustomerId,
            ProductName = w.Product?.Name ?? "Produto",
            w.WarrantyStartDate,
            w.WarrantyEndDate,
            w.Terms,
            w.Status,
            w.WarrantyClaimedAt,
            w.WarrantyClaimReason,
            w.ClaimStatus
        });

        return Ok(response);
    }

    [HttpGet("dependents")]
    public async Task<IActionResult> GetDependents(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var dependents = await _dbContext.CustomerDependents
            .AsNoTracking()
            .Include(d => d.DependentCustomer)
            .Where(d => d.ResponsibleCustomerId == customerId && d.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var response = dependents.Select(d => new
        {
            d.Id,
            d.DependentCustomerId,
            DependentName = d.DependentCustomer?.Name ?? "Dependente",
            d.Relationship
        });

        return Ok(response);
    }

    [HttpPost("dependents")]
    public async Task<IActionResult> AddDependent([FromBody] AddDependentRequest request, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        if (request.DependentCustomerId == customerId)
        {
            return BadRequest("Um cliente não pode referenciar a si mesmo como dependente.");
        }

        var alreadyHasResponsible = await _dbContext.CustomerDependents
            .AnyAsync(x => x.TenantId == tenantId && x.DependentCustomerId == request.DependentCustomerId, cancellationToken);

        if (alreadyHasResponsible)
        {
            return BadRequest("Este dependente já possui um responsável associado.");
        }

        var dependent = new CustomerDependent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ResponsibleCustomerId = customerId,
            DependentCustomerId = request.DependentCustomerId,
            Relationship = request.Relationship ?? "other"
        };

        _dbContext.CustomerDependents.Add(dependent);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(dependent);
    }

    [HttpGet("documents/{id}")]
    public async Task<IActionResult> DownloadPrivateDocument(Guid id, [FromQuery] string type, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();
        var allowedIds = await GetAllowedCustomerIdsAsync(customerId, tenantId, cancellationToken);

        bool isAuthorized = false;
        string? trackingCode = null;

        var docType = type?.Trim().ToLower();

        if (docType == "prescription")
        {
            var prescription = await _dbContext.Prescriptions
                .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, cancellationToken);
            if (prescription != null && allowedIds.Contains(prescription.CustomerId))
            {
                isAuthorized = true;
                trackingCode = prescription.Id.ToString();
            }
        }
        else if (docType == "warranty")
        {
            var warranty = await _dbContext.WarrantyCertificates
                .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId, cancellationToken);
            if (warranty != null && allowedIds.Contains(warranty.CustomerId))
            {
                isAuthorized = true;
                trackingCode = warranty.Id.ToString();
            }
        }
        else if (docType == "work_order")
        {
            var workOrder = await _dbContext.OpticalWorkOrders
                .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId, cancellationToken);
            if (workOrder != null && allowedIds.Contains(workOrder.CustomerId))
            {
                isAuthorized = true;
                trackingCode = workOrder.TrackingCode;
            }
        }
        else if (docType == "sale" || docType == "delivery_receipt")
        {
            var sale = await _dbContext.Sales
                .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken);
            if (sale != null && sale.CustomerId.HasValue && allowedIds.Contains(sale.CustomerId.Value))
            {
                isAuthorized = true;
                trackingCode = sale.Id.ToString();
            }
        }

        if (!isAuthorized)
        {
            return Forbid("Acesso não autorizado para este documento.");
        }

        var fileContent = $"[Documento Privado de {docType.ToUpper()}] - ID {id}";
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var fileName = $"{docType}_{id}.txt";

        await _audit.LogAsync(
            tenantId: tenantId,
            action: "customer_portal.document_downloaded",
            entityType: docType == "prescription" ? "Prescription" : "CustomerPortalAccount",
            entityId: id,
            actorUserId: customerId,
            branchId: Guid.Empty,
            before: null,
            after: new { DocumentId = id, DocumentType = docType },
            cancellationToken: cancellationToken
        );

        // Audit download log in database
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";
        var downloadAudit = new DownloadAuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            DocumentType = docType ?? "private",
            IpAddress = ip,
            UserAgent = userAgent,
            DownloadedAt = DateTimeOffset.UtcNow
        };
        _dbContext.DownloadAuditLogs.Add(downloadAudit);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return File(fileBytes, "text/plain", fileName);
    }

    [HttpGet("consents")]
    public async Task<IActionResult> GetConsents(CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var consents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var consent = consents.FirstOrDefault();

        var response = new[]
        {
            new { Type = "whatsapp", Accepted = consent?.AcceptsWhatsapp ?? false },
            new { Type = "email", Accepted = consent?.AcceptsEmail ?? false },
            new { Type = "sms", Accepted = consent?.AcceptsSms ?? false },
            new { Type = "marketing", Accepted = consent?.AcceptsMarketing ?? false },
            new { Type = "portal", Accepted = consent?.AcceptsPostSaleTransactional ?? false }
        };

        return Ok(response);
    }

    [HttpPost("consents")]
    public async Task<IActionResult> SaveConsent([FromBody] SaveConsentDto dto, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        if (dto == null || string.IsNullOrWhiteSpace(dto.Type))
        {
            return BadRequest("Tipo de consentimento é obrigatório.");
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        await _consentService.UpdateConsentAsync(
            tenantId,
            customerId,
            dto.Type,
            dto.Accepted,
            "portal",
            ipAddress,
            userAgent,
            "Atualizado via portal do cliente",
            null,
            cancellationToken);

        return Ok(new { message = "Consentimento gravado com sucesso." });
    }

    [HttpDelete("consents/{type}")]
    public async Task<IActionResult> RevokeConsent(string type, CancellationToken cancellationToken)
    {
        var (customerId, tenantId) = GetCurrentCustomerAndTenant();

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        await _consentService.UpdateConsentAsync(
            tenantId,
            customerId,
            type,
            false,
            "portal",
            ipAddress,
            userAgent,
            "Revogado via portal do cliente",
            null,
            cancellationToken);

        return Ok(new { message = "Consentimento revogado com sucesso." });
    }
}

public sealed class AddDependentRequest
{
    public Guid DependentCustomerId { get; set; }
    public string? Relationship { get; set; }
}

public sealed class SaveConsentDto
{
    public string Type { get; set; } = string.Empty;
    public bool Accepted { get; set; }
}


