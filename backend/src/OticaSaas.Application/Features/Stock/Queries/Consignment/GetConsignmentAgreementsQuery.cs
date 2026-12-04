using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Consignment;

public class GetConsignmentAgreementsQuery : IRequest<List<ConsignmentAgreementSummaryDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string? Modality { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public class ConsignmentAgreementSummaryDto
{
    public Guid Id { get; set; }
    public string AgreementNumber { get; set; } = string.Empty;
    public string Modality { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string PartnerName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public int TotalProducts { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal TotalSoldQuantity { get; set; }
    public decimal TotalReturnedQuantity { get; set; }
    public decimal TotalAgreedValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class GetConsignmentAgreementsQueryHandler : IRequestHandler<GetConsignmentAgreementsQuery, List<ConsignmentAgreementSummaryDto>>
{
    private readonly AppDbContext _dbContext;

    public GetConsignmentAgreementsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<ConsignmentAgreementSummaryDto>> Handle(GetConsignmentAgreementsQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.ConsignmentAgreements
            .AsNoTracking()
            .Include(c => c.Branch)
            .Include(c => c.Supplier)
            .Include(c => c.PartnerBranch)
            .Include(c => c.Items)
            .Where(c => c.TenantId == request.TenantId);

        if (request.BranchId.HasValue)
            query = query.Where(c => c.BranchId == request.BranchId.Value);

        if (!string.IsNullOrWhiteSpace(request.Modality))
            query = query.Where(c => c.Modality == request.Modality);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(c => c.Status == request.Status);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            query = query.Where(c => c.AgreementNumber.ToLower().Contains(s) ||
                                     (c.Supplier != null && c.Supplier.Name.ToLower().Contains(s)) ||
                                     (c.PartnerBranch != null && c.PartnerBranch.Name.ToLower().Contains(s)));
        }

        var list = await query
            .OrderByDescending(c => c.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return list.Select(c =>
        {
            var partner = c.Modality == "INBOUND_CONSIGNMENT"
                ? (c.Supplier?.Name ?? "Fornecedor Não Identificado")
                : (c.PartnerBranch?.Name ?? "Filial Parceira");

            return new ConsignmentAgreementSummaryDto
            {
                Id = c.Id,
                AgreementNumber = c.AgreementNumber,
                Modality = c.Modality,
                BranchId = c.BranchId,
                BranchName = c.Branch?.Name ?? "N/A",
                PartnerName = partner,
                Status = c.Status,
                FiscalStatus = c.FiscalStatus,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                TotalProducts = c.Items.Count,
                TotalQuantity = c.Items.Sum(i => i.AgreedQuantity),
                TotalSoldQuantity = c.Items.Sum(i => i.SoldQuantity),
                TotalReturnedQuantity = c.Items.Sum(i => i.ReturnedQuantity),
                TotalAgreedValue = c.Items.Sum(i => i.AgreedQuantity * i.UnitAgreedPrice),
                CreatedAt = c.CreatedAt
            };
        }).ToList();
    }
}
