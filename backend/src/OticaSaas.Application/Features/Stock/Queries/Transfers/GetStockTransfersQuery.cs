using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Transfers;

public class GetStockTransfersQuery : IRequest<GetStockTransfersResponse>
{
    public Guid TenantId { get; set; }
    public string? Status { get; set; }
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
            .Include(t => t.Items)
            .AsNoTracking()
            .Where(x => x.TenantId == request.TenantId);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(x => x.Status == request.Status);
            
        if (request.OriginBranchId.HasValue)
            query = query.Where(x => x.OriginBranchId == request.OriginBranchId.Value);
            
        if (request.DestinationBranchId.HasValue)
            query = query.Where(x => x.DestinationBranchId == request.DestinationBranchId.Value);
            
        if (!string.IsNullOrWhiteSpace(request.Search))
            query = query.Where(x => x.TransferNumber.Contains(request.Search));
            
        if (request.StartDate.HasValue)
            query = query.Where(x => x.CreatedAt >= request.StartDate.Value);
            
        if (request.EndDate.HasValue)
            query = query.Where(x => x.CreatedAt <= request.EndDate.Value);

        var total = await query.CountAsync(cancellationToken);

        // Deterministic Ordering
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new {
                x.Id,
                x.TransferNumber,
                x.OriginBranchId,
                x.OriginWarehouseId,
                x.DestinationBranchId,
                x.DestinationWarehouseId,
                x.Status,
                x.Notes,
                x.CreatedAt,
                Items = x.Items.Select(i => new {
                    i.Id,
                    i.ProductId,
                    i.ProductVariantId,
                    i.RequestedQuantity,
                    i.ApprovedQuantity,
                    i.DispatchedQuantity,
                    i.ReceivedQuantity,
                    i.RejectedQuantity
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
