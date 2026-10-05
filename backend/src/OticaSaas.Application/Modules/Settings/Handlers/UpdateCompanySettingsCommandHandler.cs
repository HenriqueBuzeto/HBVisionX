using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.Commands;
using OticaSaas.Application.Modules.Settings.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Settings.Handlers;

public class UpdateCompanySettingsCommandHandler : ICommandHandler<UpdateCompanySettingsCommand, Result<CompanySettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly CompanySettingsRepository _repository;

    public UpdateCompanySettingsCommandHandler(ICurrentTenant currentTenant, CompanySettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<CompanySettingsDto>> Handle(UpdateCompanySettingsCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var tenant = await _repository.GetByIdAsync(tenantId, cancellationToken);

        if (tenant == null)
            return Result<CompanySettingsDto>.Failure(new List<string> { "Empresa não encontrada." });

        var request = command.Request;

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            tenant.Name = request.Name;
        }

        if (!string.IsNullOrWhiteSpace(request.CnpjRoot))
        {
            tenant.CnpjRoot = request.CnpjRoot;
        }

        if (!string.IsNullOrWhiteSpace(request.BillingEmail))
        {
            tenant.BillingEmail = request.BillingEmail;
        }

        if (!string.IsNullOrWhiteSpace(request.DomainSlug))
        {
            tenant.DomainSlug = request.DomainSlug;
        }

        tenant.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.UpdateAsync(tenant, cancellationToken);

        var dto = new CompanySettingsDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Status = tenant.Status,
            CnpjRoot = tenant.CnpjRoot,
            BillingEmail = tenant.BillingEmail,
            DomainSlug = tenant.DomainSlug,
            InternalEmailDomain = tenant.InternalEmailDomain,
            PlanCode = tenant.PlanCode,
            SubscriptionStatus = tenant.SubscriptionStatus,
            CreatedAt = tenant.CreatedAt,
            UpdatedAt = tenant.UpdatedAt
        };

        return Result<CompanySettingsDto>.Success(dto);
    }
}
