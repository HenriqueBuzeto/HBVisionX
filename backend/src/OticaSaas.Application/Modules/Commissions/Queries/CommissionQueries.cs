using MediatR;
using OticaSaas.Application.Modules.Commissions.DTOs;
using System;

namespace OticaSaas.Application.Modules.Commissions.Queries;

public class GetCommissionsListQuery : IRequest<GetCommissionsListResult>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SellerId { get; set; }
    public string? CompetencyPeriod { get; set; } // YYYY-MM
    public string? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetCommissionByIdQuery : IRequest<CommissionEntryDto?>
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
}

