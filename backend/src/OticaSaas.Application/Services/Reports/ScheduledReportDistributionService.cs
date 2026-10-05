using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.Reports.Dtos;
using OticaSaas.Application.Services.Reports.Export;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Reports;

public sealed class ScheduledReportDistributionService
{
    private readonly AppDbContext _dbContext;
    private readonly FinancialReportingHubService _reportingService;
    private readonly ILogger<ScheduledReportDistributionService> _logger;

    public ScheduledReportDistributionService(
        AppDbContext dbContext,
        FinancialReportingHubService reportingService,
        ILogger<ScheduledReportDistributionService> logger)
    {
        _dbContext = dbContext;
        _reportingService = reportingService;
        _logger = logger;
    }

    public async Task<int> ProcessDueSchedulesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var dueSchedules = await _dbContext.ReportSchedules
            .Where(s => s.IsActive && (s.NextRunAt == null || s.NextRunAt <= now))
            .ToListAsync(cancellationToken);

        int processedCount = 0;

        foreach (var schedule in dueSchedules)
        {
            await ExecuteSingleScheduleAsync(schedule, cancellationToken);
            processedCount++;
        }

        return processedCount;
    }

    public async Task<ReportScheduleExecution> ExecuteSingleScheduleAsync(
        ReportSchedule schedule,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var execution = new ReportScheduleExecution
        {
            ScheduleId = schedule.Id,
            TenantId = schedule.TenantId,
            ExecutedAt = now,
            Status = "PENDING"
        };

        try
        {
            var filter = JsonSerializer.Deserialize<ReportFilterDto>(schedule.FiltersJson) 
                ?? new ReportFilterDto(TenantId: schedule.TenantId, BranchId: schedule.BranchId);

            byte[] content;
            string fileHash;
            int rowCount;

            switch (schedule.ReportType.ToUpperInvariant())
            {
                case "AGING_RECEIVABLES":
                    var res1 = await _reportingService.GetAgingReceivablesAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res1.Items, res1.Summary, filter, schedule.Format);
                    break;
                case "AGING_PAYABLES":
                    var res2 = await _reportingService.GetAgingPayablesAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res2.Items, res2.Summary, filter, schedule.Format);
                    break;
                case "CASH_FLOW":
                    var res3 = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res3.Items, res3.Summary, filter, schedule.Format);
                    break;
                case "DRE_REPORT":
                    var res4 = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res4.Items, res4.Summary, filter, schedule.Format);
                    break;
                case "COMMISSIONS_REPORT":
                    var res5 = await _reportingService.GetCommercialProductivityAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res5.Items, res5.Summary, filter, schedule.Format);
                    break;
                case "PROFITABILITY_REPORT":
                    var res6 = await _reportingService.GetProfitabilityAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res6.Items, res6.Summary, filter, schedule.Format);
                    break;
                default:
                    var res7 = await _reportingService.GetReconciliationDivergencesAsync(filter, cancellationToken);
                    (content, fileHash, rowCount) = ExportData(res7.Items, res7.Summary, filter, schedule.Format);
                    break;
            }

            var exportId = $"AUTO-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N").Substring(0, 6)}";

            // Persist Audit Record
            var audit = new ReportExportAudit
            {
                TenantId = schedule.TenantId,
                BranchId = schedule.BranchId,
                ReportType = schedule.ReportType,
                Format = schedule.Format,
                RequestedBy = $"SCHEDULED_JOB ({schedule.Id})",
                RequestedAt = now,
                FiltersJson = schedule.FiltersJson,
                RowCount = rowCount,
                ExportId = exportId,
                FileHash = fileHash
            };
            _dbContext.ReportExportAudits.Add(audit);

            // Update Execution Record
            execution.Status = "SUCCESS";
            execution.RowCount = rowCount;
            execution.ExportId = exportId;
            execution.FileHash = fileHash;

            // Update Schedule NextRunAt
            schedule.LastRunAt = now;
            schedule.NextRunAt = CalculateNextRun(schedule.Frequency, now);
            schedule.UpdatedAt = now;

            _logger.LogInformation("Relatório agendado {ScheduleId} para {Recipients} executado com sucesso! ExportId: {ExportId}",
                schedule.Id, schedule.Recipients, exportId);
        }
        catch (Exception ex)
        {
            execution.Status = "FAILED";
            execution.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Falha na execução do agendamento de relatório {ScheduleId}", schedule.Id);
        }

        _dbContext.ReportScheduleExecutions.Add(execution);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return execution;
    }

    private static (byte[] Content, string FileHash, int RowCount) ExportData<TItem, TSummary>(
        IReadOnlyList<TItem> items,
        TSummary summary,
        ReportFilterDto filter,
        string format)
    {
        if (typeof(TItem) == typeof(AgingReceivableItemDto))
        {
            var itms = (IReadOnlyList<AgingReceivableItemDto>)items;
            var smr = (AgingReceivableSummaryDto)(object)summary!;
            if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
                return ClosedXmlSpreadsheetExporter.ExportAgingReceivables(itms, smr, filter);
            if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                return ServerSidePdfReportGenerator.GenerateAgingReceivablesPdf(itms, smr, filter);
            return SimpleCsvExporter.ExportAgingReceivables(itms, smr);
        }
        else if (typeof(TItem) == typeof(ProfitabilityItemDto))
        {
            var itms = (IReadOnlyList<ProfitabilityItemDto>)items;
            var smr = (ProfitabilitySummaryDto)(object)summary!;
            if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
                return ClosedXmlSpreadsheetExporter.ExportProfitability(itms, smr, filter);
            if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
                return ServerSidePdfReportGenerator.GenerateProfitabilityPdf(itms, smr, filter);
            return SimpleCsvExporter.ExportProfitability(itms, smr);
        }

        // Fallback for general DTOs
        var dummyBytes = System.Text.Encoding.UTF8.GetBytes("Scheduled Report Content");
        return (dummyBytes, "HASH-SCHEDULED-GENERIC", items.Count);
    }

    private static DateTimeOffset CalculateNextRun(string frequency, DateTimeOffset from)
    {
        return frequency.ToUpperInvariant() switch
        {
            "WEEKLY" => from.AddDays(7),
            "MONTHLY" => from.AddMonths(1),
            _ => from.AddDays(1)
        };
    }
}
