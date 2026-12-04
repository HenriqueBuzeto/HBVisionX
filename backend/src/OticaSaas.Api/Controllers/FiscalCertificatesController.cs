using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Fiscal;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("fiscal/certificates")]
public sealed class FiscalCertificatesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalCertificatesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult<List<DigitalCertificateDto>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificates = await _dbContext.DigitalCertificates
            .AsNoTracking()
            .Include(dc => dc.Branch)
            .Where(dc => dc.Branch.TenantId == tenantId && dc.DeletedAt == null)
            .OrderByDescending(dc => dc.ValidUntil)
            .Select(dc => new DigitalCertificateDto
            {
                Id = dc.Id.ToString(),
                BranchId = dc.BranchId.ToString(),
                Type = dc.Type,
                FileStorageKey = dc.FileStorageKey,
                Thumbprint = dc.Thumbprint,
                Status = dc.Status,
                ValidFrom = dc.ValidFrom.HasValue ? dc.ValidFrom.Value.ToString("O") : null,
                ValidUntil = dc.ValidUntil.HasValue ? dc.ValidUntil.Value.ToString("O") : null
            })
            .ToListAsync(cancellationToken);

        return Ok(certificates);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult<DigitalCertificateDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var dc = await _dbContext.DigitalCertificates
            .AsNoTracking()
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id && c.Branch.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (dc == null)
        {
            return NotFound(new { message = "Certificado digital não encontrado." });
        }

        var dto = new DigitalCertificateDto
        {
            Id = dc.Id.ToString(),
            BranchId = dc.BranchId.ToString(),
            Type = dc.Type,
            FileStorageKey = dc.FileStorageKey,
            Thumbprint = dc.Thumbprint,
            Status = dc.Status,
            ValidFrom = dc.ValidFrom.HasValue ? dc.ValidFrom.Value.ToString("O") : null,
            ValidUntil = dc.ValidUntil.HasValue ? dc.ValidUntil.Value.ToString("O") : null
        };

        return Ok(dto);
    }

    [HttpPost]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult<DigitalCertificateDto>> Create([FromBody] CreateDigitalCertificateRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Validar se a filial pertence ao tenant
        var branchExists = await _dbContext.Branches.AnyAsync(b => b.Id == request.BranchId && b.TenantId == tenantId, cancellationToken);
        if (!branchExists)
        {
            return BadRequest(new { message = "Filial informada não pertence ao tenant autenticado." });
        }

        var certificate = new DigitalCertificate
        {
            BranchId = request.BranchId,
            Type = request.Type,
            FileStorageKey = request.FileStorageKey,
            PasswordEncrypted = request.PasswordEncrypted,
            ValidFrom = request.ValidFrom,
            ValidUntil = request.ValidUntil,
            Thumbprint = request.Thumbprint,
            Status = request.Status ?? "active",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.DigitalCertificates.Add(certificate);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new DigitalCertificateDto
        {
            Id = certificate.Id.ToString(),
            BranchId = certificate.BranchId.ToString(),
            Type = certificate.Type,
            FileStorageKey = certificate.FileStorageKey,
            Thumbprint = certificate.Thumbprint,
            Status = certificate.Status,
            ValidFrom = certificate.ValidFrom.HasValue ? certificate.ValidFrom.Value.ToString("O") : null,
            ValidUntil = certificate.ValidUntil.HasValue ? certificate.ValidUntil.Value.ToString("O") : null
        };

        return CreatedAtAction(nameof(Get), new { id = certificate.Id }, dto);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult<DigitalCertificateDto>> Update(Guid id, [FromBody] UpdateDigitalCertificateRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificate = await _dbContext.DigitalCertificates
            .Include(dc => dc.Branch)
            .FirstOrDefaultAsync(dc => dc.Id == id && dc.Branch.TenantId == tenantId && dc.DeletedAt == null, cancellationToken);

        if (certificate == null)
        {
            return NotFound(new { message = "Certificado digital não encontrado." });
        }

        certificate.FileStorageKey = request.FileStorageKey;
        if (!string.IsNullOrWhiteSpace(request.PasswordEncrypted))
        {
            certificate.PasswordEncrypted = request.PasswordEncrypted;
        }
        certificate.ValidFrom = request.ValidFrom;
        certificate.ValidUntil = request.ValidUntil;
        certificate.Thumbprint = request.Thumbprint;
        certificate.Status = request.Status;
        certificate.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new DigitalCertificateDto
        {
            Id = certificate.Id.ToString(),
            BranchId = certificate.BranchId.ToString(),
            Type = certificate.Type,
            FileStorageKey = certificate.FileStorageKey,
            Thumbprint = certificate.Thumbprint,
            Status = certificate.Status,
            ValidFrom = certificate.ValidFrom.HasValue ? certificate.ValidFrom.Value.ToString("O") : null,
            ValidUntil = certificate.ValidUntil.HasValue ? certificate.ValidUntil.Value.ToString("O") : null
        };

        return Ok(dto);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificate = await _dbContext.DigitalCertificates
            .Include(dc => dc.Branch)
            .FirstOrDefaultAsync(dc => dc.Id == id && dc.Branch.TenantId == tenantId && dc.DeletedAt == null, cancellationToken);

        if (certificate == null)
        {
            return NotFound(new { message = "Certificado digital não encontrado." });
        }

        _dbContext.DigitalCertificates.Remove(certificate);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateDigitalCertificateRequest(
    Guid BranchId,
    string FileStorageKey,
    string Type = "A1",
    string? PasswordEncrypted = null,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidUntil = null,
    string? Thumbprint = null,
    string? Status = null
);

public record UpdateDigitalCertificateRequest(
    string FileStorageKey,
    string Status,
    string? PasswordEncrypted = null,
    DateTimeOffset? ValidFrom = null,
    DateTimeOffset? ValidUntil = null,
    string? Thumbprint = null
);
