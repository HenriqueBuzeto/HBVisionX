using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.Returns.DTOs;
using OticaSaas.Application.Modules.Returns.Queries;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Returns.Handlers;

public class ReturnQueriesHandler :
    IRequestHandler<GetReturnsListQuery, GetReturnsListResult>,
    IRequestHandler<GetReturnByIdQuery, ReturnDetailDto?>,
    IRequestHandler<LookupSaleForReturnQuery, SaleReturnLookupDto?>
{
    private readonly AppDbContext _context;

    public ReturnQueriesHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GetReturnsListResult> Handle(GetReturnsListQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Returns
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.OriginalSale)
            .Include(r => r.Items)
            .Where(r => r.TenantId == request.TenantId);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            query = query.Where(r => r.BranchId == request.BranchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && request.Status != "ALL")
        {
            query = query.Where(r => r.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(r =>
                r.ReturnNumber.ToLower().Contains(search) ||
                (r.OriginalSale != null && r.OriginalSale.SaleNumber != null && r.OriginalSale.SaleNumber.ToLower().Contains(search)) ||
                (r.Customer != null && r.Customer.Name.ToLower().Contains(search))
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        // Include customer/sale may cause inner join drop if not present in InMemory unless Left Join
        var returnsRaw = await _context.Returns
            .AsNoTracking()
            .Where(r => r.TenantId == request.TenantId)
            .ToListAsync(cancellationToken);

        var filtered = returnsRaw.AsEnumerable();

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            filtered = filtered.Where(r => r.BranchId == request.BranchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && request.Status != "ALL")
        {
            filtered = filtered.Where(r => r.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            filtered = filtered.Where(r =>
                r.ReturnNumber.ToLower().Contains(search)
            );
        }

        var inMemoryTotal = filtered.Count();
        var orderedList = filtered
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var returns = orderedList.Select(r => new ReturnListDto
        {
            Id = r.Id,
            ReturnNumber = r.ReturnNumber,
            OriginalSaleId = r.OriginalSaleId,
            OriginalSaleNumber = r.OriginalSale?.SaleNumber,
            CustomerId = r.CustomerId,
            CustomerName = r.Customer?.Name ?? "Cliente não identificado",
            ReturnedAmount = r.TotalRefundAmount,
            Reason = r.Reason ?? "",
            Notes = r.Notes,
            Status = r.Status,
            RefundStatus = r.RefundStatus,
            ItemsCount = r.Items?.Count ?? 0,
            CreatedAt = r.CreatedAt
        }).ToList();

        return new GetReturnsListResult
        {
            Items = returns,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<ReturnDetailDto?> Handle(GetReturnByIdQuery request, CancellationToken cancellationToken)
    {
        var r = await _context.Returns
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Seller)
            .Include(x => x.OriginalSale)
            .Include(x => x.Items)
            .Include(x => x.Events).ThenInclude(e => e.User)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TenantId == request.TenantId, cancellationToken);

        if (r == null) return null;

        return new ReturnDetailDto
        {
            Id = r.Id,
            TenantId = r.TenantId,
            BranchId = r.BranchId,
            ReturnNumber = r.ReturnNumber,
            OriginalSaleId = r.OriginalSaleId,
            OriginalSaleNumber = r.OriginalSale?.SaleNumber,
            CustomerId = r.CustomerId,
            CustomerName = r.Customer?.Name ?? "Cliente não identificado",
            SellerId = r.SellerId,
            SellerName = r.Seller?.Name,
            Status = r.Status,
            RefundStatus = r.RefundStatus,
            TotalRefundAmount = r.TotalRefundAmount,
            Reason = r.Reason,
            Notes = r.Notes,
            Version = r.Version,
            ReplacementSalesOrderId = r.ReplacementSalesOrderId,
            CreatedAt = r.CreatedAt,
            Items = r.Items.Select(i => new ReturnItemDetailDto
            {
                Id = i.Id,
                OriginalSaleItemId = i.OriginalSaleItemId,
                ProductId = i.ProductId,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductNameSnapshot,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPriceSnapshot,
                RefundAmount = i.RefundAmount,
                InventoryDisposition = i.InventoryDisposition
            }).ToList(),
            Events = r.Events.OrderBy(e => e.OccurredAt).Select(e => new ReturnEventLogDetailDto
            {
                Id = e.Id,
                EventType = e.EventType,
                FromStatus = e.FromStatus,
                ToStatus = e.ToStatus,
                Reason = e.Reason,
                OccurredAt = e.OccurredAt,
                UserId = e.UserId,
                UserName = e.User?.Name
            }).ToList()
        };
    }

    public async Task<SaleReturnLookupDto?> Handle(LookupSaleForReturnQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query)) return null;

        var term = request.Query.Trim();
        var isGuid = Guid.TryParse(term, out var saleId);

        var saleQuery = _context.Sales
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.SellerUser)
            .Include(s => s.Items)
            .Where(s => s.TenantId == request.TenantId);

        Sale? sale = null;
        if (isGuid)
        {
            sale = await saleQuery.FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
        }

        if (sale == null)
        {
            sale = await saleQuery
                .Where(s => (s.SaleNumber != null && s.SaleNumber.ToLower() == term.ToLower()) ||
                            (s.Customer != null && s.Customer.Name.ToLower().Contains(term.ToLower())))
                .OrderByDescending(s => s.SoldAt ?? s.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (sale == null) return null;

        // Fetch already returned quantities for this sale
        var activeReturns = await _context.Returns
            .AsNoTracking()
            .Include(r => r.Items)
            .Where(r => r.OriginalSaleId == sale.Id &&
                        r.TenantId == request.TenantId &&
                        r.Status != ReturnStatus.Canceled &&
                        r.Status != "REJECTED")
            .ToListAsync(cancellationToken);

        var alreadyReturnedMap = activeReturns
            .SelectMany(r => r.Items)
            .GroupBy(i => i.OriginalSaleItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var items = sale.Items.Select(i =>
        {
            var alreadyReturned = alreadyReturnedMap.TryGetValue(i.Id, out var qty) ? qty : 0;
            var available = Math.Max(0, i.Quantity - alreadyReturned);
            var prodName = !string.IsNullOrWhiteSpace(i.ProductNameSnapshot)
                ? i.ProductNameSnapshot
                : (!string.IsNullOrWhiteSpace(i.Description) ? i.Description : "Produto sem nome");

            return new SaleReturnLookupItemDto
            {
                SaleItemId = i.Id,
                ProductId = i.ProductId,
                ProductVariantId = i.ProductVariantId,
                ProductName = prodName,
                SoldQuantity = i.Quantity,
                AlreadyReturnedQuantity = alreadyReturned,
                AvailableQuantity = available,
                UnitPrice = i.UnitPriceSnapshot
            };
        }).ToList();

        return new SaleReturnLookupDto
        {
            SaleId = sale.Id,
            SaleNumber = sale.SaleNumber,
            BranchId = sale.BranchId,
            CustomerId = sale.CustomerId ?? Guid.Empty,
            CustomerName = sale.Customer?.Name ?? "Cliente Consumidor",
            SellerId = sale.SellerUserId,
            SellerName = sale.SellerUser?.Name,
            SoldAt = sale.SoldAt ?? sale.CreatedAt,
            TotalAmount = sale.TotalAmount,
            Items = items
        };
    }
}
