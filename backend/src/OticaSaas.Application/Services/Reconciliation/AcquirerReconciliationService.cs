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

public sealed class AcquirerReconciliationService
{
    private readonly AppDbContext _context;

    public AcquirerReconciliationService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Importação de extrato de adquirente com unicidade rigorosa por escopo composto:
    /// TenantId + Acquirer + MerchantId + Nsu + AuthorizationCode + InstallmentNumber + SettlementDate
    /// </summary>
    public async Task<AcquirerStatementImport> ImportStatementAsync(
        Guid tenantId,
        Guid branchId,
        string acquirerName,
        string merchantId,
        string fileName,
        string csvContent,
        Guid userId)
    {
        var fileHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(csvContent)));

        var existingImport = await _context.AcquirerStatementImports
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.BranchId == branchId && i.AcquirerName == acquirerName && i.FileHash == fileHash);

        if (existingImport != null)
        {
            return existingImport;
        }

        var parseRecords = AcquirerCsvStatementParser.ParseCsv(csvContent, acquirerName);

        var import = new AcquirerStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            AcquirerName = acquirerName,
            MerchantId = merchantId,
            FileName = fileName,
            FileHash = fileHash,
            PayloadRaw = csvContent,
            ItemCount = parseRecords.Count,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = userId
        };

        _context.AcquirerStatementImports.Add(import);

        foreach (var rec in parseRecords)
        {
            // Unicidade por escopo composto
            var exists = await _context.AcquirerStatementItems.AnyAsync(i =>
                i.TenantId == tenantId &&
                i.AcquirerName == acquirerName &&
                i.MerchantId == merchantId &&
                i.Nsu == rec.Nsu &&
                i.AuthorizationCode == rec.AuthorizationCode &&
                i.InstallmentNumber == rec.InstallmentNumber &&
                i.SettlementDate == rec.SettlementDate);

            if (exists)
                continue;

            var item = new AcquirerStatementItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ImportId = import.Id,
                AcquirerName = acquirerName,
                MerchantId = merchantId,
                Nsu = rec.Nsu,
                AuthorizationCode = rec.AuthorizationCode,
                PixEndToEndId = rec.PixEndToEndId,
                InstallmentNumber = rec.InstallmentNumber,
                GrossAmount = rec.GrossAmount,
                MdrAmount = rec.MdrAmount,
                AnticipationFeeAmount = rec.AnticipationFeeAmount,
                NetAmount = rec.NetAmount,
                FeeDiscrepancyAmount = 0m,
                TransactionDate = rec.TransactionDate,
                SettlementDate = rec.SettlementDate,
                Status = AcquirerStatementItemStatus.PENDING
            };

            _context.AcquirerStatementItems.Add(item);
        }

        await _context.SaveChangesAsync();
        return import;
    }

    /// <summary>
    /// Motor de Matching para Conciliação de Adquirentes.
    /// Cruza AcquirerStatementItem com CardSettlementExpected (separado da dívida do cliente).
    /// </summary>
    public async Task AutoMatchPendingItemsAsync(Guid tenantId, Guid branchId, string acquirerName, Guid userId)
    {
        var pendingItems = await _context.AcquirerStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.AcquirerName == acquirerName && i.Status == AcquirerStatementItemStatus.PENDING)
            .ToListAsync();

        if (!pendingItems.Any())
            return;

        var expectedSettlements = await _context.CardSettlementsExpected
            .Where(c => c.TenantId == tenantId && c.BranchId == branchId && c.AcquirerName == acquirerName && c.Status == CardSettlementStatus.EXPECTED)
            .ToListAsync();

        foreach (var item in pendingItems)
        {
            // Matching por NSU, Código de Autorização e Parcela
            var candidates = expectedSettlements
                .Where(c => c.Nsu == item.Nsu && c.AuthorizationCode == item.AuthorizationCode && c.InstallmentNumber == item.InstallmentNumber)
                .ToList();

            if (candidates.Count == 1)
            {
                var expected = candidates.First();

                var mdrDiscrepancy = Math.Abs(item.MdrAmount - expected.ExpectedMdrAmount);

                var group = new AcquirerReconciliationGroup
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchId,
                    Notes = $"Auto-matched adquirente por NSU {item.Nsu}",
                    IsAutoReconciled = true,
                    ReconciledBy = userId,
                    ReconciledAt = DateTimeOffset.UtcNow
                };

                var link = new AcquirerReconciliationLink
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    GroupId = group.Id,
                    AcquirerStatementItemId = item.Id,
                    CardSettlementExpectedId = expected.Id,
                    CashMovementId = null,
                    ReconciledAmount = item.NetAmount,
                    MdrDiscrepancy = mdrDiscrepancy,
                    ConfidenceScore = 100,
                    MatchReason = "Candidato único por NSU, Código de Autorização e Parcela exatos"
                };

                if (mdrDiscrepancy > 0.05m)
                {
                    item.Status = AcquirerStatementItemStatus.DIVERGENT;
                    item.FeeDiscrepancyAmount = mdrDiscrepancy;
                    expected.Status = CardSettlementStatus.DIVERGENT;
                }
                else
                {
                    item.Status = AcquirerStatementItemStatus.AUTO_MATCHED;
                    expected.Status = CardSettlementStatus.SETTLED;
                    expected.SettledNetAmount = item.NetAmount;
                    expected.ActualSettlementDate = item.SettlementDate;
                }

                _context.AcquirerReconciliationGroups.Add(group);
                _context.AcquirerReconciliationLinks.Add(link);
            }
            else if (candidates.Count > 1)
            {
                item.Status = AcquirerStatementItemStatus.SUGGESTED;
            }
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Desfazimento imutável da conciliação de adquirente.
    /// </summary>
    public async Task ReverseReconciliationGroupAsync(Guid tenantId, Guid groupId, string reason, Guid userId)
    {
        var group = await _context.AcquirerReconciliationGroups
            .Include(g => g.Links)
            .FirstOrDefaultAsync(g => g.TenantId == tenantId && g.Id == groupId);

        if (group == null || group.IsReversed)
            return;

        group.IsReversed = true;
        group.ReversedAt = DateTimeOffset.UtcNow;
        group.ReversedBy = userId;
        group.ReverseReason = reason;

        var itemIds = group.Links.Select(l => l.AcquirerStatementItemId).ToList();
        var expectedIds = group.Links.Select(l => l.CardSettlementExpectedId).ToList();

        var items = await _context.AcquirerStatementItems
            .Where(i => i.TenantId == tenantId && itemIds.Contains(i.Id))
            .ToListAsync();

        var expecteds = await _context.CardSettlementsExpected
            .Where(c => c.TenantId == tenantId && expectedIds.Contains(c.Id))
            .ToListAsync();

        foreach (var item in items)
        {
            item.Status = AcquirerStatementItemStatus.PENDING;
        }

        foreach (var expected in expecteds)
        {
            expected.Status = CardSettlementStatus.EXPECTED;
            expected.ActualSettlementDate = null;
            expected.SettledNetAmount = 0m;
        }

        await _context.SaveChangesAsync();
    }
}
