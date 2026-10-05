using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Settings.DTOs;
using OticaSaas.Application.Modules.Settings.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Settings.Handlers;

public class GetCompanySettingsQueryHandler : IQueryHandler<GetCompanySettingsQuery, Result<CompanySettingsDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly CompanySettingsRepository _repository;

    public GetCompanySettingsQueryHandler(ICurrentTenant currentTenant, CompanySettingsRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<CompanySettingsDto>> Handle(GetCompanySettingsQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var tenant = await _repository.GetByIdAsync(tenantId, cancellationToken);

        if (tenant == null)
            return Result<CompanySettingsDto>.Failure(new List<string> { "Empresa não encontrada." });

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
