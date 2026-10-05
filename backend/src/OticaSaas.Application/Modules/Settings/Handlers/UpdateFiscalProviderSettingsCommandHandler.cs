using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.Commands;
using OticaSaas.Application.Modules.Settings.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Settings.Handlers;

public class UpdateFiscalProviderSettingsCommandHandler : ICommandHandler<UpdateFiscalProviderSettingsCommand, Result<FiscalProviderSettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly FiscalProviderSettingsRepository _repository;

    public UpdateFiscalProviderSettingsCommandHandler(ICurrentTenant currentTenant, FiscalProviderSettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<FiscalProviderSettingsDto>> Handle(UpdateFiscalProviderSettingsCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var settings = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        if (settings == null)
            return Result<FiscalProviderSettingsDto>.Failure(new List<string> { "Configurações do provedor fiscal não encontradas." });

        var request = command.Request;

        settings.ProviderType = request.ProviderType;
        settings.ApiKey = request.ApiKey;
        settings.BaseUrl = request.BaseUrl;
        settings.Environment = request.Environment;
        settings.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.UpdateAsync(settings, cancellationToken);

        var dto = new FiscalProviderSettingsDto
        {
            Id = settings.Id,
            BranchId = settings.BranchId,
            ProviderType = settings.ProviderType,
            ApiKey = settings.ApiKey,
            BaseUrl = settings.BaseUrl,
            Environment = settings.Environment,
            Status = settings.Status,
            CreatedAt = settings.CreatedAt,
            UpdatedAt = settings.UpdatedAt
        };

        return Result<FiscalProviderSettingsDto>.Success(dto);
    }
}
