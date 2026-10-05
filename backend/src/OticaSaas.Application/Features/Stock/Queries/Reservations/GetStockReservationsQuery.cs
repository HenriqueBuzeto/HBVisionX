using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Reservations;

public class GetStockReservationsQuery : IRequest<GetStockReservationsResponse>
{
    public Guid TenantId { get; set; }
    public string? Status { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? ProductId { get; set; }
    public string? ReferenceType { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetStockReservationsResponse
{
    public IEnumerable<object> Items { get; set; } = Array.Empty<object>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)Total / PageSize);
}

public class GetStockReservationsQueryHandler : IRequestHandler<GetStockReservationsQuery, GetStockReservationsResponse>
{
    private readonly AppDbContext _dbContext;

    public GetStockReservationsQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetStockReservationsResponse> Handle(GetStockReservationsQuery request, CancellationToken cancellationToken)
    {
        var query = _dbContext.StockReservations
            .AsNoTracking()
            .Where(x => x.TenantId == request.TenantId);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(x => x.Status == request.Status);
        
        if (request.BranchId.HasValue)
            query = query.Where(x => x.BranchId == request.BranchId.Value);
            
        if (request.WarehouseId.HasValue)
            query = query.Where(x => x.WarehouseId == request.WarehouseId.Value);
            
        if (request.ProductId.HasValue)
            query = query.Where(x => x.ProductId == request.ProductId.Value);
            
        if (!string.IsNullOrWhiteSpace(request.ReferenceType))
            query = query.Where(x => x.ReferenceType == request.ReferenceType);
            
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
                x.Status,
                x.BranchId,
                x.WarehouseId,
                x.ProductId,
                x.ProductVariantId,
                x.ReferenceType,
                x.ReferenceId,
                x.Quantity,
                x.ConsumedQuantity,
                x.ReleasedQuantity,
                x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new GetStockReservationsResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            Total = total
        };
    }
}
