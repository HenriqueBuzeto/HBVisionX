using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Reconciliation;

public sealed class BankReconciliationService
{
    private readonly AppDbContext _context;

    public BankReconciliationService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Processa a importação de extrato bancário (OFX) garantindo unicidade por escopo composto (TenantId + BranchId + BankAccountId + FitId).
    /// </summary>
    public async Task<BankStatementImport> ImportStatementAsync(
        Guid tenantId,
        Guid branchId,
        Guid bankAccountId,
        string fileName,
        string ofxContent,
        Guid userId)
    {
        var fileHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(ofxContent)));

        var existingImport = await _context.BankStatementImports
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.BranchId == branchId && i.BankAccountId == bankAccountId && i.FileHash == fileHash);

        if (existingImport != null)
        {
            return existingImport;
        }

        var parseResult = OfxStatementParser.Parse(ofxContent);

        var import = new BankStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = bankAccountId,
            FileName = fileName,
            FileHash = fileHash,
            Format = "OFX",
            PayloadRaw = ofxContent,
            ItemCount = parseResult.Transactions.Count,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = userId
        };

        _context.BankStatementImports.Add(import);

        foreach (var trn in parseResult.Transactions)
        {
            // Unicidade por escopo composto: TenantId + BranchId + BankAccountId + FitId
            var exists = await _context.BankStatementItems.AnyAsync(i =>
                i.TenantId == tenantId &&
                i.BranchId == branchId &&
                i.BankAccountId == bankAccountId &&
                i.FitId == trn.FitId);

            if (exists)
                continue;

            var item = new BankStatementItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                BankAccountId = bankAccountId,
                ImportId = import.Id,
                FitId = trn.FitId,
                TxDate = trn.TxDate,
                Amount = trn.Amount,
                Memo = trn.Memo,
                CheckNum = trn.CheckNum,
                PayeeName = trn.PayeeName,
                Status = BankStatementItemStatus.PENDING
            };

            _context.BankStatementItems.Add(item);
        }

        await _context.SaveChangesAsync();
        return import;
    }

    /// <summary>
    /// Executa o Motor de Matching da Conciliação Bancária.
    /// Nível 2 (Exato): Apenas se houver candidato ÚNICO (Conta + Data + Valor).
    /// Múltiplos candidatos forçam o status SUGGESTED.
    /// </summary>
    public async Task AutoMatchPendingItemsAsync(Guid tenantId, Guid branchId, Guid bankAccountId, Guid userId)
    {
        var pendingItems = await _context.BankStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.BankAccountId == bankAccountId && i.Status == BankStatementItemStatus.PENDING)
            .ToListAsync();

        if (!pendingItems.Any())
            return;

        // Movimentos financeiros no período
        var minDate = new DateTimeOffset(pendingItems.Min(i => i.TxDate).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var maxDate = new DateTimeOffset(pendingItems.Max(i => i.TxDate).ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        var candidateMovements = await _context.CashMovements
            .Where(m => m.TenantId == tenantId && m.BranchId == branchId && m.CreatedAt >= minDate && m.CreatedAt <= maxDate)
            .ToListAsync();

        foreach (var item in pendingItems)
        {
            var itemDate = item.TxDate.ToDateTime(TimeOnly.MinValue);

            // Candidatos exatos por Valor e Data (mesmo dia)
            var exactCandidates = candidateMovements
                .Where(m => Math.Abs(m.Amount) == Math.Abs(item.Amount) && m.CreatedAt.Date == itemDate.Date)
                .ToList();

            if (exactCandidates.Count == 1)
            {
                // CANDIDATO ÚNICO -> MATCH EXATO (Level 2) -> AUTO_MATCHED
                var matchedMov = exactCandidates.First();

                var group = new BankReconciliationGroup
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchId,
                    Notes = $"Auto-matched exato para FitId {item.FitId}",
                    IsAutoReconciled = true,
                    ReconciledBy = userId,
                    ReconciledAt = DateTimeOffset.UtcNow
                };

                var link = new BankReconciliationLink
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    GroupId = group.Id,
                    StatementItemId = item.Id,
                    CashMovementId = matchedMov.Id,
                    Amount = item.Amount,
                    ConfidenceScore = 100,
                    MatchReason = "Candidato único por Conta, Data e Valor exatos (Nível 2)"
                };

                item.Status = BankStatementItemStatus.AUTO_MATCHED;

                _context.BankReconciliationGroups.Add(group);
                _context.BankReconciliationLinks.Add(link);
            }
            else if (exactCandidates.Count > 1)
            {
                // MÚLTIPLOS CANDIDATOS -> Forçar status SUGGESTED para decisão humana
                item.Status = BankStatementItemStatus.SUGGESTED;
            }
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Conciliação manual / N:M (Human Approval)
    /// </summary>
    public async Task ReconcileManuallyAsync(
        Guid tenantId,
        Guid branchId,
        List<Guid> statementItemIds,
        List<Guid> cashMovementIds,
        string notes,
        Guid userId)
    {
        var items = await _context.BankStatementItems
            .Where(i => i.TenantId == tenantId && statementItemIds.Contains(i.Id))
            .ToListAsync();

        var movements = await _context.CashMovements
            .Where(m => m.TenantId == tenantId && cashMovementIds.Contains(m.Id))
            .ToListAsync();

        var group = new BankReconciliationGroup
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            Notes = notes,
            IsAutoReconciled = false,
            ReconciledBy = userId,
            ReconciledAt = DateTimeOffset.UtcNow
        };

        _context.BankReconciliationGroups.Add(group);

        foreach (var item in items)
        {
            item.Status = BankStatementItemStatus.MATCHED;

            foreach (var mov in movements)
            {
                var link = new BankReconciliationLink
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    GroupId = group.Id,
                    StatementItemId = item.Id,
                    CashMovementId = mov.Id,
                    Amount = item.Amount,
                    ConfidenceScore = 100,
                    MatchReason = "Conciliação manual confirmada por operador (N:M)"
                };
                _context.BankReconciliationLinks.Add(link);
            }
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Desfazimento Imutável da Conciliação (Reverte status preservando histórico de grupos e links)
    /// </summary>
    public async Task ReverseReconciliationGroupAsync(Guid tenantId, Guid groupId, string reason, Guid userId)
    {
        var group = await _context.BankReconciliationGroups
            .Include(g => g.Links)
            .FirstOrDefaultAsync(g => g.TenantId == tenantId && g.Id == groupId);

        if (group == null || group.IsReversed)
            return;

        group.IsReversed = true;
        group.ReversedAt = DateTimeOffset.UtcNow;
        group.ReversedBy = userId;
        group.ReverseReason = reason;

        var statementItemIds = group.Links.Select(l => l.StatementItemId).ToList();
        var items = await _context.BankStatementItems
            .Where(i => i.TenantId == tenantId && statementItemIds.Contains(i.Id))
            .ToListAsync();

        foreach (var item in items)
        {
            item.Status = BankStatementItemStatus.PENDING;
        }

        await _context.SaveChangesAsync();
    }
}
