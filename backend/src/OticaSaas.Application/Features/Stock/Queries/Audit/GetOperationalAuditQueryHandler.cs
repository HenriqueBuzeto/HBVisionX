using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Common;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Audit;

public class GetOperationalAuditQueryHandler : IRequestHandler<GetOperationalAuditQuery, PagedResult<OperationalAuditItemDto>>
{
    private readonly AppDbContext _context;

    public GetOperationalAuditQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<OperationalAuditItemDto>> Handle(GetOperationalAuditQuery request, CancellationToken cancellationToken)
    {
        var query = _context.StockMovements
            .Include(x => x.Product)
            .Include(x => x.ProductVariant)
            .Include(x => x.Branch)
            .Include(x => x.Warehouse)
            .Where(x => x.TenantId == request.TenantId);

        if (request.BranchId.HasValue)
        {
            query = query.Where(x => x.BranchId == request.BranchId);
        }

        if (request.ProductId.HasValue)
        {
            query = query.Where(x => x.ProductId == request.ProductId);
        }

        if (request.UserId.HasValue)
        {
            query = query.Where(x => x.UserId == request.UserId);
        }

        if (request.StartDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt >= request.StartDate);
        }

        if (request.EndDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt <= request.EndDate);
        }
        
        if (!string.IsNullOrEmpty(request.OperationType))
        {
            // Simple mapping for this stub
            if (request.OperationType == "INVENTORY")
                query = query.Where(x => x.ReferenceType == "INVENTORY");
            else if (request.OperationType == "ADJUSTMENT")
                query = query.Where(x => x.ReferenceType == "ADJUSTMENT");
            else if (request.OperationType == "TRANSFER")
                query = query.Where(x => x.ReferenceType == "TRANSFER");
            else if (request.OperationType == "SALE")
                query = query.Where(x => x.ReferenceType == "SALE");
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.LedgerSequence) // Sort chronologically by ledger
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new OperationalAuditItemDto
            {
                MovementId = x.Id,
                Date = x.CreatedAt,
                OperationType = x.MovementType,
                ProductId = x.ProductId,
                ProductName = x.Product != null ? x.Product.Name : "Unknown",
                VariantName = x.ProductVariant != null ? x.ProductVariant.Sku : null,
                BranchName = x.Branch != null ? x.Branch.Name : "Unknown",
                WarehouseName = x.Warehouse != null ? x.Warehouse.Name : "Unknown",
                PhysicalBefore = x.PhysicalBefore,
                PhysicalDelta = x.PhysicalDelta,
                PhysicalAfter = x.PhysicalAfter,
                ReferenceType = x.ReferenceType,
                ReferenceId = x.ReferenceId,
                DocumentNumber = x.PostingId, // Will be mapped to proper document numbers in production
                UserId = x.UserId,
                UserName = "User" // Typically you'd join with internal users table here
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<OperationalAuditItemDto>
        {
            Items = items,
            TotalCount = totalItems,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }
}
