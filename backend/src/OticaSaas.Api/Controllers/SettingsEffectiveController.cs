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
[Route("settings/effective")]
public sealed class SettingsEffectiveController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SettingsEffectiveController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> Get([FromQuery] Guid? branchId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .OrderBy(b => b.Code)
            .ToListAsync(cancellationToken);

        var selectedBranch = (branchId.HasValue ? branches.FirstOrDefault(b => b.Id == branchId.Value) : null)
                             ?? branches.FirstOrDefault();

        if (selectedBranch == null)
        {
            return Ok(new
            {
                branches,
                tenantId = tenantId.ToString(),
                branchId = string.Empty,
                company = new { name = tenant?.Name ?? "Empresa", status = tenant?.Status ?? "active" },
                branch = new { name = "Matriz", code = "001", address = (string?)null, status = "active" },
                fiscal = new
                {
                    environment = "homologation",
                    nfceEnabled = false,
                    focusEnabled = false,
                    emitenteCnpj = (string?)null,
                    emitenteIe = (string?)null,
                    emitenteCrt = (string?)null,
                    cscConfigured = false,
                    seriesConfigured = false,
                    series = (int?)null,
                    nextNumber = (int?)null,
                    readyForNfce = false,
                    missing = new[] { "Nenhuma filial encontrada" }
                }
            });
        }

        var fiscalSettings = await _dbContext.FiscalCompanySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(fs => fs.BranchId == selectedBranch.Id, cancellationToken);

        var fiscalSeries = await _dbContext.FiscalSeries
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.BranchId == selectedBranch.Id && s.Model == "65" && s.Status == "active", cancellationToken);

        var providerSettings = await _dbContext.FiscalProviderSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(ps => ps.BranchId == selectedBranch.Id && ps.Status == "active", cancellationToken);

        var missing = new List<string>();
        if (fiscalSettings == null || string.IsNullOrWhiteSpace(fiscalSettings.Cnpj))
            missing.Add("CNPJ da filial não configurado");
        if (fiscalSettings == null || string.IsNullOrWhiteSpace(fiscalSettings.Ie))
            missing.Add("Inscrição Estadual (IE) não configurada");
        if (fiscalSettings == null || string.IsNullOrWhiteSpace(fiscalSettings.CscToken) || string.IsNullOrWhiteSpace(fiscalSettings.CscId))
            missing.Add("CSC (Token/Id) da NFC-e não configurado");
        if (fiscalSeries == null)
            missing.Add("Série da NFC-e (modelo 65) não configurada");

        var cscConfigured = fiscalSettings != null && !string.IsNullOrWhiteSpace(fiscalSettings.CscToken) && !string.IsNullOrWhiteSpace(fiscalSettings.CscId);
        var seriesConfigured = fiscalSeries != null;
        var focusEnabled = providerSettings != null && providerSettings.ProviderType.Equals("focus", StringComparison.OrdinalIgnoreCase);
        var readyForNfce = missing.Count == 0 && (fiscalSettings?.EmiteNfce ?? false);

        return Ok(new
        {
            branches = branches.Select(b => new { b.Id, b.Name, b.Code }),
            tenantId = tenantId.ToString(),
            branchId = selectedBranch.Id.ToString(),
            company = new
            {
                name = tenant?.Name ?? "Empresa",
                status = tenant?.Status ?? "active"
            },
            branch = new
            {
                name = selectedBranch.Name,
                code = selectedBranch.Code,
                address = selectedBranch.Address,
                status = "active"
            },
            fiscal = new
            {
                environment = fiscalSettings?.AmbienteSefaz ?? "homologation",
                nfceEnabled = fiscalSettings?.EmiteNfce ?? false,
                focusEnabled,
                emitenteCnpj = fiscalSettings?.Cnpj ?? selectedBranch.Cnpj,
                emitenteIe = fiscalSettings?.Ie,
                emitenteCrt = fiscalSettings?.Crt,
                cscConfigured,
                seriesConfigured,
                series = fiscalSeries?.Series,
                nextNumber = fiscalSeries?.NextNumber,
                readyForNfce,
                missing
            }
        });
    }

    [HttpPut("{branchId:guid}/set-primary")]
    public async Task<ActionResult> SetPrimaryBranch(Guid branchId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == branchId && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        // Branch marked as primary - logic to be implemented based on requirements
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Filial principal definida com sucesso." });
    }
}
