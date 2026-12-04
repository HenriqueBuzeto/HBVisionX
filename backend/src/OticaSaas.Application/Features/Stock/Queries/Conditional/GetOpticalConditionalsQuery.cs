using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Conditional;

public class GetOpticalConditionalsQuery : IRequest<List<OpticalConditionalSummaryDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public class OpticalConditionalSummaryDto
{
    public Guid Id { get; set; }
    public string ConditionalNumber { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string Status { get; set; } = string.Empty;
    public string FiscalFramework { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public DateTimeOffset? DispatchedAt { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public int TotalItems { get; set; }
    public decimal TotalDeliveredQuantity { get; set; }
    public decimal TotalReturnedQuantity { get; set; }
    public decimal TotalConvertedQuantity { get; set; }
    public decimal TotalReferenceValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class GetOpticalConditionalsQueryHandler : IRequestHandler<GetOpticalConditionalsQuery, List<OpticalConditionalSummaryDto>>
{
    private readonly AppDbContext _dbContext;

    public GetOpticalConditionalsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<OpticalConditionalSummaryDto>> Handle(GetOpticalConditionalsQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.OpticalConditionals
            .AsNoTracking()
            .Include(c => c.Branch)
            .Include(c => c.Customer)
            .Include(c => c.Items)
            .Where(c => c.TenantId == request.TenantId);

        if (request.BranchId.HasValue)
            query = query.Where(c => c.BranchId == request.BranchId.Value);

        if (request.CustomerId.HasValue)
            query = query.Where(c => c.CustomerId == request.CustomerId.Value);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(c => c.Status == request.Status);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            query = query.Where(c => c.ConditionalNumber.ToLower().Contains(s) || c.Customer.Name.ToLower().Contains(s));
        }

        var list = await query
            .OrderByDescending(c => c.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return list.Select(c => new OpticalConditionalSummaryDto
        {
            Id = c.Id,
            ConditionalNumber = c.ConditionalNumber,
            BranchId = c.BranchId,
            BranchName = c.Branch?.Name ?? "N/A",
            CustomerId = c.CustomerId,
            CustomerName = c.Customer?.Name ?? "N/A",
            CustomerPhone = c.Customer?.Phone,
            Status = c.Status,
            FiscalFramework = c.FiscalFramework,
            FiscalStatus = c.FiscalStatus,
            DispatchedAt = c.DispatchedAt,
            DueDate = c.DueDate,
            TotalItems = c.Items.Count,
            TotalDeliveredQuantity = c.Items.Sum(i => i.DeliveredQuantity),
            TotalReturnedQuantity = c.Items.Sum(i => i.ReturnedQuantity),
            TotalConvertedQuantity = c.Items.Sum(i => i.ConvertedQuantity),
            TotalReferenceValue = c.Items.Sum(i => i.DeliveredQuantity * i.ReferencePrice),
            CreatedAt = c.CreatedAt
        }).ToList();
    }
}
