using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Transfers;

public class GetStockTransfersQuery : IRequest<GetStockTransfersResponse>
{
    public Guid TenantId { get; set; }
    public string? Status { get; set; }
    public string? LegalClassification { get; set; }
    public Guid? OriginBranchId { get; set; }
    public Guid? DestinationBranchId { get; set; }
    public string? Search { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetStockTransfersResponse
{
    public IEnumerable<object> Items { get; set; } = Array.Empty<object>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)Total / PageSize);
}

public class GetStockTransfersQueryHandler : IRequestHandler<GetStockTransfersQuery, GetStockTransfersResponse>
{
    private readonly AppDbContext _dbContext;

    public GetStockTransfersQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetStockTransfersResponse> Handle(GetStockTransfersQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockTransfers
            .Include(t => t.OriginBranch)
            .Include(t => t.DestinationBranch)
            .Include(t => t.OriginWarehouse)
            .Include(t => t.DestinationWarehouse)
            .Include(t => t.Items)
                .ThenInclude(i => i.Product)
            .Include(t => t.Discrepancies)
            .AsNoTracking()
            .Where(x => x.TenantId == request.TenantId);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(x => x.Status == request.Status);

        if (!string.IsNullOrWhiteSpace(request.LegalClassification))
            query = query.Where(x => x.LegalClassification == request.LegalClassification);
            
        if (request.OriginBranchId.HasValue)
            query = query.Where(x => x.OriginBranchId == request.OriginBranchId.Value);
            
        if (request.DestinationBranchId.HasValue)
            query = query.Where(x => x.DestinationBranchId == request.DestinationBranchId.Value);
            
        if (!string.IsNullOrWhiteSpace(request.Search))
            query = query.Where(x => x.TransferNumber.Contains(request.Search) || (x.Reason != null && x.Reason.Contains(request.Search)));
            
        if (request.StartDate.HasValue)
            query = query.Where(x => x.CreatedAt >= request.StartDate.Value);
            
        if (request.EndDate.HasValue)
            query = query.Where(x => x.CreatedAt <= request.EndDate.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new {
                x.Id,
                x.TransferNumber,
                x.OriginBranchId,
                OriginBranchName = x.OriginBranch.Name,
                OriginBranchCnpj = x.OriginBranch.Cnpj,
                x.OriginWarehouseId,
                OriginWarehouseName = x.OriginWarehouse.Name,
                x.DestinationBranchId,
                DestinationBranchName = x.DestinationBranch.Name,
                DestinationBranchCnpj = x.DestinationBranch.Cnpj,
                x.DestinationWarehouseId,
                DestinationWarehouseName = x.DestinationWarehouse.Name,
                x.LegalClassification,
                x.Status,
                x.FiscalStatus,
                x.FiscalDocumentKey,
                x.FiscalOperationNature,
                x.Reason,
                x.Notes,
                x.CreatedAt,
                x.RequestedAt,
                x.ApprovedAt,
                x.DispatchedAt,
                x.ReceivedAt,
                TotalItemsCount = x.Items.Count,
                TotalDispatchedQuantity = x.Items.Sum(i => i.DispatchedQuantity),
                TotalReceivedQuantity = x.Items.Sum(i => i.ReceivedQuantity),
                HasDiscrepancy = x.Discrepancies.Any(),
                DiscrepanciesCount = x.Discrepancies.Count,
                Items = x.Items.Select(i => new {
                    i.Id,
                    i.ProductId,
                    ProductName = i.Product.Name,
                    ProductSku = i.Product.Sku,
                    i.ProductVariantId,
                    i.RequestedQuantity,
                    i.ApprovedQuantity,
                    i.DispatchedQuantity,
                    i.ReceivedQuantity,
                    i.DamagedQuantity,
                    i.RejectedQuantity,
                    i.UnitCost
                }).ToList(),
                Discrepancies = x.Discrepancies.Select(d => new {
                    d.Id,
                    d.StockTransferItemId,
                    d.ProductId,
                    d.DiscrepancyType,
                    d.DiscrepancyQuantity,
                    d.ExpectedQuantity,
                    d.ReceivedQuantity,
                    d.Reason,
                    d.Notes,
                    d.Status,
                    d.ReportedAt
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return new GetStockTransfersResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            Total = total
        };
    }
}
