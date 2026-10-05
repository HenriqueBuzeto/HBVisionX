using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.Commands;
using OticaSaas.Application.Modules.Settings.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Settings.Handlers;

public class UpdateFiscalCompanySettingsCommandHandler : ICommandHandler<UpdateFiscalCompanySettingsCommand, Result<FiscalCompanySettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly FiscalCompanySettingsRepository _repository;

    public UpdateFiscalCompanySettingsCommandHandler(ICurrentTenant currentTenant, FiscalCompanySettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<FiscalCompanySettingsDto>> Handle(UpdateFiscalCompanySettingsCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var settings = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        if (settings == null)
            return Result<FiscalCompanySettingsDto>.Failure(new List<string> { "Configurações fiscais não encontradas." });

        var request = command.Request;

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

        await _repository.UpdateAsync(settings, cancellationToken);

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
