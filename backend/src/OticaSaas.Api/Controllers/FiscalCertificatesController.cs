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
[Route("fiscal/certificates")]
public sealed class FiscalCertificatesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalCertificatesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<DigitalCertificate>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificates = await _dbContext.DigitalCertificates
            .AsNoTracking()
            .Include(dc => dc.Branch)
            .Where(dc => dc.Branch.TenantId == tenantId)
            .OrderByDescending(dc => dc.ValidUntil)
            .ToListAsync(cancellationToken);

        return Ok(certificates);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DigitalCertificate>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificate = await _dbContext.DigitalCertificates
            .AsNoTracking()
            .Include(dc => dc.Branch)
            .FirstOrDefaultAsync(dc => dc.Id == id && dc.Branch.TenantId == tenantId, cancellationToken);

        if (certificate == null)
        {
            return NotFound(new { message = "Certificado digital não encontrado." });
        }

        return Ok(certificate);
    }

    [HttpPost]
    public async Task<ActionResult<DigitalCertificate>> Create([FromBody] CreateDigitalCertificateRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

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

        return CreatedAtAction(nameof(Get), new { id = certificate.Id }, certificate);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DigitalCertificate>> Update(Guid id, [FromBody] UpdateDigitalCertificateRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificate = await _dbContext.DigitalCertificates
            .Include(dc => dc.Branch)
            .FirstOrDefaultAsync(dc => dc.Id == id && dc.Branch.TenantId == tenantId, cancellationToken);

        if (certificate == null)
        {
            return NotFound(new { message = "Certificado digital não encontrado." });
        }

        certificate.FileStorageKey = request.FileStorageKey;
        certificate.PasswordEncrypted = request.PasswordEncrypted;
        certificate.ValidFrom = request.ValidFrom;
        certificate.ValidUntil = request.ValidUntil;
        certificate.Thumbprint = request.Thumbprint;
        certificate.Status = request.Status;
        certificate.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(certificate);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var certificate = await _dbContext.DigitalCertificates
            .Include(dc => dc.Branch)
            .FirstOrDefaultAsync(dc => dc.Id == id && dc.Branch.TenantId == tenantId, cancellationToken);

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
