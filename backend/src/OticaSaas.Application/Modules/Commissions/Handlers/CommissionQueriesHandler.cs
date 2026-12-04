using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.Commissions.DTOs;
using OticaSaas.Application.Modules.Commissions.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Commissions.Handlers;

public class CommissionQueriesHandler :
    IRequestHandler<GetCommissionsListQuery, GetCommissionsListResult>,
    IRequestHandler<GetCommissionByIdQuery, CommissionEntryDto?>
{
    private readonly AppDbContext _context;

    public CommissionQueriesHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GetCommissionsListResult> Handle(GetCommissionsListQuery request, CancellationToken cancellationToken)
    {
        var baseQuery = _context.CommissionEntries
            .AsNoTracking()
            .Where(c => c.TenantId == request.TenantId);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(c => c.BranchId == request.BranchId.Value);
        }

        if (request.SellerId.HasValue && request.SellerId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(c => c.SellerId == request.SellerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.CompetencyPeriod))
        {
            baseQuery = baseQuery.Where(c => c.CompetencyPeriod == request.CompetencyPeriod);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && request.Status != "ALL")
        {
            baseQuery = baseQuery.Where(c => c.Status == request.Status);
        }

        // Aggregate Global KPIs for the filtered scope BEFORE pagination
        var allFilteredEntries = await baseQuery.ToListAsync(cancellationToken);

        var kpis = new CommissionSummaryKpiDto
        {
            TotalEntries = allFilteredEntries.Count,
            TotalEarned = allFilteredEntries.Sum(c => c.OriginalCommissionAmount),
            TotalPending = allFilteredEntries.Where(c => c.Status == "PENDING").Sum(c => c.NetCommissionAmount),
            TotalApproved = allFilteredEntries.Where(c => c.Status == "APPROVED").Sum(c => c.NetCommissionAmount),
            TotalPaid = allFilteredEntries.Where(c => c.Status == "PAID").Sum(c => c.PaidAmount > 0 ? c.PaidAmount : c.NetCommissionAmount),
            TotalAdjusted = allFilteredEntries.Sum(c => c.AdjustedAmount),
            TotalNetPayable = allFilteredEntries.Sum(c => c.NetCommissionAmount)
        };

        // In-memory joins/projections for stability across providers
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var pagedEntries = allFilteredEntries
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var saleIds = pagedEntries.Select(e => e.SaleId).Distinct().ToList();
        var sellerIds = pagedEntries.Select(e => e.SellerId).Distinct().ToList();
        var branchIds = pagedEntries.Select(e => e.BranchId).Distinct().ToList();
        var entryIds = pagedEntries.Select(e => e.Id).Distinct().ToList();

        var sales = await _context.Sales
            .AsNoTracking()
            .Where(s => saleIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        var users = await _context.Users
            .AsNoTracking()
            .Where(u => sellerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name ?? u.Email, cancellationToken);

        var branches = await _context.Branches
            .AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var adjustments = await _context.CommissionAdjustments
            .AsNoTracking()
            .Where(a => entryIds.Contains(a.CommissionEntryId))
            .ToListAsync(cancellationToken);

        var items = pagedEntries.Select(e =>
        {
            sales.TryGetValue(e.SaleId, out var sale);
            users.TryGetValue(e.SellerId, out var sellerName);
            branches.TryGetValue(e.BranchId, out var branchName);

            var itemAdjustments = adjustments
                .Where(a => a.CommissionEntryId == e.Id)
                .Select(a => new CommissionAdjustmentDto
                {
                    Id = a.Id,
                    AdjustmentType = a.AdjustmentType,
                    Amount = a.Amount,
                    Reason = a.Reason,
                    SourceReturnId = a.SourceReturnId,
                    CreatedAt = a.CreatedAt
                }).ToList();

            return new CommissionEntryDto
            {
                Id = e.Id,
                BranchId = e.BranchId,
                BranchName = branchName ?? "Filial Padrão",
                SellerId = e.SellerId,
                SellerName = sellerName ?? "Vendedor",
                SaleId = e.SaleId,
                SaleNumber = sale?.SaleNumber ?? "N/A",
                SaleItemId = e.SaleItemId,
                ProductName = "Item da Venda",
                EligibleNetValue = e.EligibleNetValue,
                AppliedPercentage = e.AppliedPercentage,
                OriginalCommissionAmount = e.OriginalCommissionAmount,
                AdjustedAmount = e.AdjustedAmount,
                NetCommissionAmount = e.NetCommissionAmount,
                PaidAmount = e.PaidAmount,
                Status = e.Status,
                CompetencyPeriod = e.CompetencyPeriod,
                SoldAt = sale?.SoldAt ?? e.CreatedAt,
                Adjustments = itemAdjustments
            };
        }).ToList();

        return new GetCommissionsListResult
        {
            Items = items,
            Kpis = kpis,
            TotalCount = allFilteredEntries.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CommissionEntryDto?> Handle(GetCommissionByIdQuery request, CancellationToken cancellationToken)
    {
        var entry = await _context.CommissionEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id && c.TenantId == request.TenantId, cancellationToken);

        if (entry == null) return null;

        var sale = await _context.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == entry.SaleId, cancellationToken);

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == entry.SellerId, cancellationToken);

        var branch = await _context.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == entry.BranchId, cancellationToken);

        var adjustments = await _context.CommissionAdjustments
            .AsNoTracking()
            .Where(a => a.CommissionEntryId == entry.Id)
            .Select(a => new CommissionAdjustmentDto
            {
                Id = a.Id,
                AdjustmentType = a.AdjustmentType,
                Amount = a.Amount,
                Reason = a.Reason,
                SourceReturnId = a.SourceReturnId,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new CommissionEntryDto
        {
            Id = entry.Id,
            BranchId = entry.BranchId,
            BranchName = branch?.Name ?? "Filial",
            SellerId = entry.SellerId,
            SellerName = user?.Name ?? "Vendedor",
            SaleId = entry.SaleId,
            SaleNumber = sale?.SaleNumber ?? "N/A",
            SaleItemId = entry.SaleItemId,
            ProductName = "Item da Venda",
            EligibleNetValue = entry.EligibleNetValue,
            AppliedPercentage = entry.AppliedPercentage,
            OriginalCommissionAmount = entry.OriginalCommissionAmount,
            AdjustedAmount = entry.AdjustedAmount,
            NetCommissionAmount = entry.NetCommissionAmount,
            PaidAmount = entry.PaidAmount,
            Status = entry.Status,
            CompetencyPeriod = entry.CompetencyPeriod,
            SoldAt = sale?.SoldAt ?? entry.CreatedAt,
            Adjustments = adjustments
        };
    }
}

