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
[Route("fiscal/settings")]
public sealed class FiscalSettingsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalSettingsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(Permissions.Fiscal.DocumentsView)]
    public async Task<ActionResult<FiscalCompanySettings>> Get(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var settings = await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Branch.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            return NotFound(new { message = "Configurações fiscais não encontradas." });
        }

        return Ok(settings);
    }

    [HttpPut]
    [RequirePermission(Permissions.Fiscal.SettingsManage)]
    public async Task<ActionResult<FiscalCompanySettings>> Update([FromBody] UpdateFiscalSettingsRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var settings = await _dbContext.FiscalCompanySettings
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Branch.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            return NotFound(new { message = "Configurações fiscais não encontradas." });
        }

        settings.Cnpj = request.Cnpj;
        settings.RazaoSocial = request.RazaoSocial;
        settings.NomeFantasia = request.NomeFantasia;
        settings.Ie = request.Ie;
        settings.Im = request.Im;
        settings.Crt = request.Crt;
        settings.RegimeTributario = request.RegimeTributario;
        settings.Uf = request.Uf;
        settings.CidadeCodigoIbge = request.CidadeCodigoIbge;
        settings.CscToken = request.CscToken;
        settings.CscId = request.CscId;
        settings.AmbienteSefaz = request.AmbienteSefaz;
        settings.EmiteNfe = request.EmiteNfe;
        settings.EmiteNfce = request.EmiteNfce;
        settings.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(settings);
    }
}

public record UpdateFiscalSettingsRequest(
    string Cnpj,
    string RazaoSocial,
    string? NomeFantasia,
    string? Ie,
    string? Im,
    string? Crt,
    string? RegimeTributario,
    string Uf,
    string CidadeCodigoIbge,
    string? CscToken,
    string? CscId,
    string AmbienteSefaz,
    bool EmiteNfe,
    bool EmiteNfce
);
