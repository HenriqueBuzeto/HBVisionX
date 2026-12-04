using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.SalesGoals.DTOs;
using OticaSaas.Application.Modules.SalesGoals.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesGoals.Handlers;

public class SalesGoalQueriesHandler :
    IRequestHandler<GetSalesGoalsListQuery, GetSalesGoalsListResult>,
    IRequestHandler<GetSalesGoalByIdQuery, SalesGoalDto?>
{
    private readonly AppDbContext _context;

    public SalesGoalQueriesHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GetSalesGoalsListResult> Handle(GetSalesGoalsListQuery request, CancellationToken cancellationToken)
    {
        var baseQuery = _context.SalesGoals
            .AsNoTracking()
            .Where(g => g.TenantId == request.TenantId);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(g => g.BranchId == request.BranchId.Value);
        }

        if (request.SellerId.HasValue && request.SellerId.Value != Guid.Empty)
        {
            baseQuery = baseQuery.Where(g => g.SellerId == request.SellerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.CompetencyPeriod))
        {
            baseQuery = baseQuery.Where(g => g.CompetencyPeriod == request.CompetencyPeriod);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && request.Status != "ALL")
        {
            baseQuery = baseQuery.Where(g => g.Status == request.Status);
        }

        var allFilteredGoals = await baseQuery.ToListAsync(cancellationToken);

        // Agregação correta dos KPIs globais para todo o universo filtrado despaginado
        var totalTarget = allFilteredGoals.Sum(g => g.TargetAmount);
        var totalRealized = allFilteredGoals.Sum(g => g.RealizedAmount);
        var overallPercentage = totalTarget > 0 ? (totalRealized / totalTarget) * 100m : 0m;
        var achievedCount = allFilteredGoals.Count(g => g.TargetAmount > 0 && g.RealizedAmount >= g.TargetAmount);

        var kpis = new SalesGoalSummaryKpiDto
        {
            TotalGoalsCount = allFilteredGoals.Count,
            TotalTargetAmount = totalTarget,
            TotalRealizedAmount = totalRealized,
            OverallAchievedPercentage = overallPercentage,
            AchievedGoalsCount = achievedCount
        };

        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var branchIds = allFilteredGoals.Where(g => g.BranchId.HasValue).Select(g => g.BranchId!.Value).Distinct().ToList();
        var sellerIds = allFilteredGoals.Where(g => g.SellerId.HasValue).Select(g => g.SellerId!.Value).Distinct().ToList();
        var goalIds = allFilteredGoals.Select(g => g.Id).ToList();

        var branches = await _context.Branches
            .AsNoTracking()
            .Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var users = await _context.Users
            .AsNoTracking()
            .Where(u => sellerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name ?? u.Email, cancellationToken);

        var eventLogs = await _context.SalesGoalEventLogs
            .AsNoTracking()
            .Where(l => goalIds.Contains(l.SalesGoalId))
            .ToListAsync(cancellationToken);

        var projected = allFilteredGoals.Select(g =>
        {
            string bName = "Global da Rede";
            if (g.BranchId.HasValue && branches.TryGetValue(g.BranchId.Value, out var bn))
            {
                bName = bn;
            }

            string sName = "Equipe / Filial";
            if (g.SellerId.HasValue && users.TryGetValue(g.SellerId.Value, out var sn))
            {
                sName = sn;
            }

            var logs = eventLogs
                .Where(l => l.SalesGoalId == g.Id)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new SalesGoalEventLogDto
                {
                    Id = l.Id,
                    EventType = l.EventType,
                    PreviousRealized = l.PreviousRealized,
                    NewRealized = l.NewRealized,
                    Reason = l.Reason,
                    SourceSaleId = l.SourceSaleId,
                    SourceReturnId = l.SourceReturnId,
                    CreatedAt = l.CreatedAt
                }).ToList();

            var pct = g.TargetAmount > 0 ? (g.RealizedAmount / g.TargetAmount) * 100m : 0m;

            return new SalesGoalDto
            {
                Id = g.Id,
                BranchId = g.BranchId,
                BranchName = bName,
                SellerId = g.SellerId,
                SellerName = sName,
                CompetencyPeriod = g.CompetencyPeriod,
                TargetAmount = g.TargetAmount,
                RealizedAmount = g.RealizedAmount,
                AchievedPercentage = pct,
                Status = g.Status,
                ValidFrom = g.ValidFrom,
                ValidUntil = g.ValidUntil,
                Version = g.Version,
                CreatedAt = g.CreatedAt,
                Events = logs
            };
        });

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            projected = projected.Where(p => 
                p.SellerName.ToLower().Contains(term) ||
                p.BranchName.ToLower().Contains(term) ||
                p.CompetencyPeriod.ToLower().Contains(term));
        }

        var list = projected.ToList();
        var pagedItems = list
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new GetSalesGoalsListResult
        {
            Items = pagedItems,
            Kpis = kpis,
            TotalCount = list.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<SalesGoalDto?> Handle(GetSalesGoalByIdQuery request, CancellationToken cancellationToken)
    {
        var goal = await _context.SalesGoals
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == request.Id && g.TenantId == request.TenantId, cancellationToken);

        if (goal == null) return null;

        string bName = "Global da Rede";
        if (goal.BranchId.HasValue)
        {
            var branch = await _context.Branches.FindAsync(new object[] { goal.BranchId.Value }, cancellationToken);
            if (branch != null) bName = branch.Name;
        }

        string sName = "Equipe / Filial";
        if (goal.SellerId.HasValue)
        {
            var user = await _context.Users.FindAsync(new object[] { goal.SellerId.Value }, cancellationToken);
            if (user != null) sName = user.Name ?? user.Email;
        }

        var logs = await _context.SalesGoalEventLogs
            .AsNoTracking()
            .Where(l => l.SalesGoalId == goal.Id)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new SalesGoalEventLogDto
            {
                Id = l.Id,
                EventType = l.EventType,
                PreviousRealized = l.PreviousRealized,
                NewRealized = l.NewRealized,
                Reason = l.Reason,
                SourceSaleId = l.SourceSaleId,
                SourceReturnId = l.SourceReturnId,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var pct = goal.TargetAmount > 0 ? (goal.RealizedAmount / goal.TargetAmount) * 100m : 0m;

        return new SalesGoalDto
        {
            Id = goal.Id,
            BranchId = goal.BranchId,
            BranchName = bName,
            SellerId = goal.SellerId,
            SellerName = sName,
            CompetencyPeriod = goal.CompetencyPeriod,
            TargetAmount = goal.TargetAmount,
            RealizedAmount = goal.RealizedAmount,
            AchievedPercentage = pct,
            Status = goal.Status,
            ValidFrom = goal.ValidFrom,
            ValidUntil = goal.ValidUntil,
            Version = goal.Version,
            CreatedAt = goal.CreatedAt,
            Events = logs
        };
    }
}

