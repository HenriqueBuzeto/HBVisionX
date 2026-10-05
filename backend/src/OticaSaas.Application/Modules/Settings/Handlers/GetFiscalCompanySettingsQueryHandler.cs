using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.DTOs;
using OticaSaas.Application.Modules.Settings.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Settings.Handlers;

public class GetFiscalCompanySettingsQueryHandler : IQueryHandler<GetFiscalCompanySettingsQuery, Result<FiscalCompanySettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly FiscalCompanySettingsRepository _repository;

    public GetFiscalCompanySettingsQueryHandler(ICurrentTenant currentTenant, FiscalCompanySettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<FiscalCompanySettingsDto>> Handle(GetFiscalCompanySettingsQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var settings = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        if (settings == null)
            return Result<FiscalCompanySettingsDto>.Failure(new List<string> { "Configurações fiscais não encontradas." });

        var dto = new FiscalCompanySettingsDto
        {
            Id = settings.Id,
            BranchId = settings.BranchId,
            Cnpj = settings.Cnpj,
            RazaoSocial = settings.RazaoSocial,
            NomeFantasia = settings.NomeFantasia,
            Ie = settings.Ie,
            Im = settings.Im,
            Crt = settings.Crt,
            RegimeTributario = settings.RegimeTributario,
            Uf = settings.Uf,
            CidadeCodigoIbge = settings.CidadeCodigoIbge,
            CscToken = settings.CscToken,
            CscId = settings.CscId,
            AmbienteSefaz = settings.AmbienteSefaz,
            EmiteNfe = settings.EmiteNfe,
            EmiteNfce = settings.EmiteNfce,
            CreatedAt = settings.CreatedAt,
            UpdatedAt = settings.UpdatedAt
        };

        return Result<FiscalCompanySettingsDto>.Success(dto);
    }
}
