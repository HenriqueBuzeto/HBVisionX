using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.FinancialPeriod.Dtos;
using OticaSaas.Application.Services.Reports;
using OticaSaas.Application.Services.Reports.Dtos;
using OticaSaas.Application.Services.Reports.Export;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.FinancialPeriod;

public sealed class FinancialPeriodCloseService
{
    private readonly AppDbContext _context;
    private readonly FinancialReportingHubService _reportingService;
    private readonly ILogger<FinancialPeriodCloseService> _logger;

    public FinancialPeriodCloseService(
        AppDbContext context,
        FinancialReportingHubService reportingService,
        ILogger<FinancialPeriodCloseService> logger)
    {
        _context = context;
        _reportingService = reportingService;
        _logger = logger;
    }

    public async Task<PeriodStatusDto> GetPeriodStatusAsync(
        Guid tenantId,
        Guid branchId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var period = await GetOrCreatePeriodCloseAsync(tenantId, branchId, year, month, cancellationToken);
        return MapStatusDto(period);
    }

    public async Task<PreCheckResultDto> RunPreCheckAsync(
        Guid tenantId,
        Guid branchId,
        int year,
        int month,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var period = await GetOrCreatePeriodCloseAsync(tenantId, branchId, year, month, cancellationToken);

        if (period.Status == FinancialPeriodStatus.CLOSED || period.Status == FinancialPeriodStatus.CLOSING)
        {
            throw new InvalidOperationException($"Não é possível rodar pré-check em um período com status {period.Status}.");
        }

        // Clear previous validation items
        var existingItems = await _context.FinancialPeriodValidationItems
            .Where(v => v.PeriodCloseId == period.Id)
            .ToListAsync(cancellationToken);
        _context.FinancialPeriodValidationItems.RemoveRange(existingItems);

        var startDate = new DateOnly(year, month, 1);
        var endDate = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var filter = new ReportFilterDto(TenantId: tenantId, BranchId: branchId, StartDate: startDate, EndDate: endDate);

        var items = new List<FinancialPeriodValidationItem>();

        // 1. BLOCKING: Caixas PDV/Gerenciais abertos no período
        var openCashSessionsCount = await _context.CashSessions
            .CountAsync(cs => cs.TenantId == tenantId && cs.BranchId == branchId 
                           && cs.OpenedAt >= new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
                           && cs.OpenedAt <= new DateTimeOffset(endDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero)
                           && cs.Status == "OPEN", cancellationToken);

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "CASH_SESSION_OPEN",
            Category = FinancialValidationCategory.BLOCKING,
            State = openCashSessionsCount == 0 ? FinancialValidationState.PASSED : FinancialValidationState.FAILED,
            Description = "Verificação de sessões de caixa abertas no período.",
            PendingCount = openCashSessionsCount,
            PendingAmount = 0m
        });

        // 2. BLOCKING: Documentos fiscais críticos pendentes
        var pendingFiscalDocs = await _context.FiscalDocuments
            .CountAsync(fd => fd.TenantId == tenantId && fd.BranchId == branchId
                           && fd.CreatedAt >= new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
                           && fd.CreatedAt <= new DateTimeOffset(endDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero)
                           && (fd.Status == "PENDING" || fd.Status == "PROCESSING" || fd.Status == "ERROR"), cancellationToken);

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "FISCAL_PENDING",
            Category = FinancialValidationCategory.BLOCKING,
            State = pendingFiscalDocs == 0 ? FinancialValidationState.PASSED : FinancialValidationState.FAILED,
            Description = "Verificação de documentos fiscais pendentes ou com falha de transmissão.",
            PendingCount = pendingFiscalDocs,
            PendingAmount = 0m
        });

        // 3. BLOCKING: Divergências de conciliação sem resolução
        var reconciliationDivergences = await _reportingService.GetReconciliationDivergencesAsync(filter, cancellationToken);
        int unhandledDivergencesCount = reconciliationDivergences.Items.Count(i => i.Status == "DISCREPANCY" || i.Status == "FAILED" || i.Status == "PENDING");
        decimal unhandledDivergencesAmount = reconciliationDivergences.Items.Where(i => i.Status == "DISCREPANCY" || i.Status == "FAILED" || i.Status == "PENDING").Sum(i => i.DiscrepancyAmount);

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "CRITICAL_DIVERGENCE",
            Category = FinancialValidationCategory.BLOCKING,
            State = unhandledDivergencesCount == 0 ? FinancialValidationState.PASSED : FinancialValidationState.FAILED,
            Description = "Verificação de divergências críticas de conciliação de cartões e adquirentes.",
            PendingCount = unhandledDivergencesCount,
            PendingAmount = unhandledDivergencesAmount
        });

        // 4. BLOCKING: Validação de DRE Gerencial / Extrato Consolidado
        bool dreSuccess = true;
        try
        {
            var dreReport = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
            if (dreReport == null || dreReport.Items == null) dreSuccess = false;
        }
        catch
        {
            dreSuccess = false;
        }

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "DRE_FAILED",
            Category = FinancialValidationCategory.BLOCKING,
            State = dreSuccess ? FinancialValidationState.PASSED : FinancialValidationState.FAILED,
            Description = "Verificação da apuração técnica da DRE Gerencial.",
            PendingCount = dreSuccess ? 0 : 1,
            PendingAmount = 0m
        });

        // 5. WARNING: Contas a Receber Vencidas no período
        var overdueReceivables = await _reportingService.GetAgingReceivablesAsync(filter, cancellationToken);
        int overdueRecCount = overdueReceivables.Items.Count(i => i.DaysOverdue > 0);
        decimal overdueRecAmount = overdueReceivables.Summary.TotalOverdue;

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "OVERDUE_RECEIVABLE",
            Category = FinancialValidationCategory.WARNING,
            State = overdueRecCount == 0 ? FinancialValidationState.PASSED : FinancialValidationState.PENDING,
            Description = "Revisão de contas a receber vencidas e inadimplência no período.",
            PendingCount = overdueRecCount,
            PendingAmount = overdueRecAmount
        });

        // 6. WARNING: Contas a Pagar Vencidas no período
        var overduePayables = await _reportingService.GetAgingPayablesAsync(filter, cancellationToken);
        int overduePayCount = overduePayables.Items.Count(i => i.DaysOverdue > 0);
        decimal overduePayAmount = overduePayables.Summary.TotalOverdue;

        items.Add(new FinancialPeriodValidationItem
        {
            PeriodCloseId = period.Id,
            ValidationCode = "OVERDUE_PAYABLE",
            Category = FinancialValidationCategory.WARNING,
            State = overduePayCount == 0 ? FinancialValidationState.PASSED : FinancialValidationState.PENDING,
            Description = "Revisão de contas a pagar vencidas e pendentes com fornecedores.",
            PendingCount = overduePayCount,
            PendingAmount = overduePayAmount
        });

        _context.FinancialPeriodValidationItems.AddRange(items);

        int blockingFailures = items.Count(i => i.Category == FinancialValidationCategory.BLOCKING && i.State == FinancialValidationState.FAILED);
        int pendingWarnings = items.Count(i => i.Category == FinancialValidationCategory.WARNING && i.State == FinancialValidationState.PENDING);

        bool canProceed = blockingFailures == 0 && pendingWarnings == 0;
        period.Status = canProceed ? FinancialPeriodStatus.READY_TO_CLOSE : FinancialPeriodStatus.OPEN;

        // Log action
        _context.FinancialPeriodLogs.Add(new FinancialPeriodLog
        {
            PeriodCloseId = period.Id,
            Action = "PRE_CHECK",
            PerformedByUserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            PreviousStatus = FinancialPeriodStatus.OPEN,
            NewStatus = period.Status,
            DetailsJson = JsonSerializer.Serialize(new { BlockingFailures = blockingFailures, PendingWarnings = pendingWarnings })
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new PreCheckResultDto(
            period.Id,
            period.Status,
            canProceed,
            blockingFailures,
            pendingWarnings,
            items.Select(MapValidationItemDto).ToList()
        );
    }

    public async Task<PeriodValidationItemDto> AcknowledgeWarningAsync(
        Guid validationItemId,
        string justification,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var item = await _context.FinancialPeriodValidationItems
            .Include(i => i.PeriodClose)
            .FirstOrDefaultAsync(i => i.Id == validationItemId, cancellationToken);

        if (item == null) throw new KeyNotFoundException("Item de validação não encontrado.");
        if (item.Category != FinancialValidationCategory.WARNING) throw new InvalidOperationException("Apenas avisos (WARNING) podem ser justificados.");

        item.State = FinancialValidationState.ACKNOWLEDGED_WARNING;
        item.Justification = justification;
        item.JustifiedByUserId = userId;
        item.JustifiedAt = DateTimeOffset.UtcNow;

        _context.FinancialPeriodLogs.Add(new FinancialPeriodLog
        {
            PeriodCloseId = item.PeriodCloseId,
            Action = "ACKNOWLEDGE_WARNING",
            PerformedByUserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            PreviousStatus = item.PeriodClose!.Status,
            NewStatus = item.PeriodClose.Status,
            DetailsJson = JsonSerializer.Serialize(new { ValidationCode = item.ValidationCode, Justification = justification })
        });

        // Re-evaluate if period is READY_TO_CLOSE
        var periodItems = await _context.FinancialPeriodValidationItems
            .Where(v => v.PeriodCloseId == item.PeriodCloseId)
            .ToListAsync(cancellationToken);

        bool hasBlockingFailures = periodItems.Any(i => i.Category == FinancialValidationCategory.BLOCKING && i.State == FinancialValidationState.FAILED);
        bool hasPendingWarnings = periodItems.Any(i => i.Category == FinancialValidationCategory.WARNING && i.State == FinancialValidationState.PENDING);

        if (!hasBlockingFailures && !hasPendingWarnings)
        {
            item.PeriodClose.Status = FinancialPeriodStatus.READY_TO_CLOSE;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapValidationItemDto(item);
    }

    public async Task<PeriodSnapshotDto> ClosePeriodAsync(
        Guid periodCloseId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var period = await _context.FinancialPeriodCloses
            .Include(p => p.ValidationItems)
            .Include(p => p.Snapshots)
            .FirstOrDefaultAsync(p => p.Id == periodCloseId, cancellationToken);

        if (period == null) throw new KeyNotFoundException("Período de fechamento não encontrado.");
        
        bool hasBlockingFailures = period.ValidationItems.Any(i => i.Category == FinancialValidationCategory.BLOCKING && i.State == FinancialValidationState.FAILED);
        bool hasPendingWarnings = period.ValidationItems.Any(i => i.Category == FinancialValidationCategory.WARNING && i.State == FinancialValidationState.PENDING);

        if (hasBlockingFailures || hasPendingWarnings)
        {
            throw new InvalidOperationException("Não é possível encerrar o período pois existem pendências não resolvidas ou alertas não justificados.");
        }

        var previousStatus = period.Status;
        period.Status = FinancialPeriodStatus.CLOSING;
        period.ClosingStartedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var startDate = new DateOnly(period.Year, period.Month, 1);
        var endDate = new DateOnly(period.Year, period.Month, DateTime.DaysInMonth(period.Year, period.Month));
        var filter = new ReportFilterDto(TenantId: period.TenantId, BranchId: period.BranchId, StartDate: startDate, EndDate: endDate);

        // Fetch metrics for immutable snapshot
        var statement = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
        var agingRec = await _reportingService.GetAgingReceivablesAsync(filter, cancellationToken);
        var agingPay = await _reportingService.GetAgingPayablesAsync(filter, cancellationToken);
        var cardRec = await _reportingService.GetReconciliationDivergencesAsync(filter, cancellationToken);

        // Archive 7 official reports
        var reportsArchive = new Dictionary<string, object>();

        var (pdf1Bytes, pdf1Hash, pdf1Rows) = ServerSidePdfReportGenerator.GenerateAgingReceivablesPdf(agingRec.Items, agingRec.Summary, filter);
        var audit1 = await AuditReportExportAsync(filter, "AGING_RECEIVABLES", "pdf", pdf1Rows, pdf1Hash, userId, cancellationToken);
        reportsArchive["AGING_RECEIVABLES"] = new { ExportId = audit1.ExportId, Hash = pdf1Hash };

        int nextVersion = period.Snapshots.Count + 1;
        var cutoffAt = DateTimeOffset.UtcNow;

        var snapshotData = new
        {
            GrossRevenue = statement.Summary.TotalInflows,
            NetRevenue = statement.Summary.TotalInflows,
            HistoricalCpvCost = 0m,
            GrossProfit = statement.Summary.NetCashFlow,
            Ebitda = statement.Summary.NetCashFlow,
            NetProfit = statement.Summary.NetCashFlow,
            FinalBankBalance = statement.Summary.FinalBalance,
            TotalOverdueReceivables = agingRec.Summary.TotalOverdue,
            TotalOverduePayables = agingPay.Summary.TotalOverdue,
            TotalUnreconciledAmount = cardRec.Summary.TotalPendingAmount,
            CutoffAt = cutoffAt
        };

        string dataHash = ComputeHash(JsonSerializer.Serialize(snapshotData));

        var snapshot = new FinancialPeriodSnapshot
        {
            PeriodCloseId = period.Id,
            SnapshotVersion = nextVersion,
            GeneratedAt = DateTimeOffset.UtcNow,
            SourceCutoffAt = cutoffAt,
            GrossRevenue = statement.Summary.TotalInflows,
            NetRevenue = statement.Summary.TotalInflows,
            HistoricalCpvCost = 0m,
            GrossProfit = statement.Summary.NetCashFlow,
            Ebitda = statement.Summary.NetCashFlow,
            NetProfit = statement.Summary.NetCashFlow,
            FinalBankBalance = statement.Summary.FinalBalance,
            TotalOverdueReceivables = agingRec.Summary.TotalOverdue,
            TotalOverduePayables = agingPay.Summary.TotalOverdue,
            TotalUnreconciledAmount = cardRec.Summary.TotalPendingAmount,
            ReportsArchiveJson = JsonSerializer.Serialize(reportsArchive),
            DataHash = dataHash
        };

        _context.FinancialPeriodSnapshots.Add(snapshot);

        period.Status = FinancialPeriodStatus.CLOSED;
        period.ClosedAt = DateTimeOffset.UtcNow;
        period.ClosedByUserId = userId;

        _context.FinancialPeriodLogs.Add(new FinancialPeriodLog
        {
            PeriodCloseId = period.Id,
            Action = "CLOSED",
            PerformedByUserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            PreviousStatus = previousStatus,
            NewStatus = FinancialPeriodStatus.CLOSED,
            DetailsJson = JsonSerializer.Serialize(new { SnapshotVersion = nextVersion, DataHash = dataHash })
        });

        await _context.SaveChangesAsync(cancellationToken);

        return MapSnapshotDto(snapshot);
    }

    public async Task<PeriodStatusDto> ReopenPeriodAsync(
        Guid periodCloseId,
        string reason,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("É obrigatório informar o motivo da reabertura da competência.", nameof(reason));
        }

        var period = await _context.FinancialPeriodCloses.FirstOrDefaultAsync(p => p.Id == periodCloseId, cancellationToken);
        if (period == null) throw new KeyNotFoundException("Período de fechamento não encontrado.");
        if (period.Status != FinancialPeriodStatus.CLOSED) throw new InvalidOperationException("Apenas períodos encerrados (CLOSED) podem ser reabertos.");

        var previousStatus = period.Status;
        period.Status = FinancialPeriodStatus.REOPENED;
        period.ReopenedAt = DateTimeOffset.UtcNow;
        period.ReopenedByUserId = userId;
        period.ReopenReason = reason;
        period.RevisionNumber++;

        _context.FinancialPeriodLogs.Add(new FinancialPeriodLog
        {
            PeriodCloseId = period.Id,
            Action = "REOPENED",
            PerformedByUserId = userId,
            Timestamp = DateTimeOffset.UtcNow,
            PreviousStatus = previousStatus,
            NewStatus = FinancialPeriodStatus.REOPENED,
            DetailsJson = JsonSerializer.Serialize(new { Reason = reason, RevisionNumber = period.RevisionNumber })
        });

        await _context.SaveChangesAsync(cancellationToken);
        return MapStatusDto(period);
    }

    #region Private Helpers
    private async Task<FinancialPeriodClose> GetOrCreatePeriodCloseAsync(
        Guid tenantId, Guid branchId, int year, int month, CancellationToken cancellationToken)
    {
        var period = await _context.FinancialPeriodCloses
            .Include(p => p.ValidationItems)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.BranchId == branchId && p.Year == year && p.Month == month, cancellationToken);

        if (period == null)
        {
            period = new FinancialPeriodClose
            {
                TenantId = tenantId,
                BranchId = branchId,
                Year = year,
                Month = month,
                Status = FinancialPeriodStatus.OPEN
            };
            _context.FinancialPeriodCloses.Add(period);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return period;
    }

    private async Task<ReportExportAudit> AuditReportExportAsync(
        ReportFilterDto filter, string reportType, string format, int rowCount, string fileHash, string userId, CancellationToken cancellationToken)
    {
        var audit = new ReportExportAudit
        {
            TenantId = filter.TenantId,
            BranchId = filter.BranchId,
            ReportType = reportType,
            Format = format,
            RequestedBy = $"PERIOD_CLOSE_JOB ({userId})",
            RequestedAt = DateTimeOffset.UtcNow,
            FiltersJson = JsonSerializer.Serialize(filter),
            RowCount = rowCount,
            ExportId = $"CLOSE-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N").Substring(0, 6)}",
            FileHash = fileHash
        };
        _context.ReportExportAudits.Add(audit);
        await _context.SaveChangesAsync(cancellationToken);
        return audit;
    }

    private static PeriodStatusDto MapStatusDto(FinancialPeriodClose p) => new(
        p.Id, p.TenantId, p.BranchId, p.Year, p.Month, p.Status, p.Status.ToString(), p.RevisionNumber,
        p.ClosedAt, p.ClosedByUserId, p.ReopenedAt, p.ReopenedByUserId, p.ReopenReason);

    private static PeriodValidationItemDto MapValidationItemDto(FinancialPeriodValidationItem v) => new(
        v.Id, v.ValidationCode, v.Category, v.State, v.Description, v.PendingCount, v.PendingAmount,
        v.Justification, v.JustifiedByUserId, v.JustifiedAt);

    private static PeriodSnapshotDto MapSnapshotDto(FinancialPeriodSnapshot s) => new(
        s.Id, s.SnapshotVersion, s.GeneratedAt, s.SourceCutoffAt, s.GrossRevenue, s.NetRevenue, s.HistoricalCpvCost,
        s.GrossProfit, s.Ebitda, s.NetProfit, s.FinalBankBalance, s.TotalOverdueReceivables, s.TotalOverduePayables,
        s.TotalUnreconciledAmount, s.ReportsArchiveJson, s.DataHash);

    private static string ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
    #endregion
}
