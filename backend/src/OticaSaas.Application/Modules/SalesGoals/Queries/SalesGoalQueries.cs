using MediatR;
using OticaSaas.Application.Modules.SalesGoals.DTOs;
using System;

namespace OticaSaas.Application.Modules.SalesGoals.Queries;

public class GetSalesGoalsListQuery : IRequest<GetSalesGoalsListResult>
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

public class GetSalesGoalByIdQuery : IRequest<SalesGoalDto?>
{
    public Guid TenantId { get; set; }
    public Guid Id { get; set; }
}

