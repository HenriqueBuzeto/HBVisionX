using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Reports;
using OticaSaas.Application.Services.Reports.Dtos;
using OticaSaas.Application.Services.Reports.Export;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/financial/reports")]
public sealed class FinancialReportsHubController : ControllerBase
{
    private readonly FinancialReportingHubService _reportingService;
    private readonly AppDbContext _dbContext;
    private readonly BranchScopeResolver _branchScopeResolver;
    private readonly ILogger<FinancialReportsHubController> _logger;

    public FinancialReportsHubController(
        FinancialReportingHubService reportingService,
        AppDbContext dbContext,
        BranchScopeResolver branchScopeResolver,
        ILogger<FinancialReportsHubController> logger)
    {
        _reportingService = reportingService;
        _dbContext = dbContext;
        _branchScopeResolver = branchScopeResolver;
        _logger = logger;
    }

    #region Helper: Build Filter & Scope
    private async Task<(ReportFilterDto Filter, string BranchName, IActionResult? ErrorResult)> BuildFilterAndValidateScopeAsync(
        Guid? branchId,
        DateOnly? startDate,
        DateOnly? endDate,
        string? searchTerm,
        string? status,
        Guid? customerId,
        Guid? supplierId,
        Guid? sellerId,
        Guid? categoryId,
        Guid? bankAccountId,
        int pageNumber,
        int pageSize,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // RBAC validation
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, userId, permissionCode, cancellationToken);
            if (!decision.Allowed)
            {
                return (null!, string.Empty, Forbid());
            }
        }

        // Branch scope check
        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, cancellationToken);

        Guid? effectiveBranchId = branchId;
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            if (branchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return (null!, string.Empty, Forbid("Acesso negado para a filial solicitada."));
            }
            effectiveBranchId = scopeContext.LocalBranchId.Value;
        }

        string branchName = "Todas as Filiais";
        if (effectiveBranchId.HasValue)
        {
            var branch = await _dbContext.Branches.AsNoTracking()
                .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == effectiveBranchId.Value, cancellationToken);
            if (branch != null)
            {
                branchName = branch.Name;
            }
        }

        var filter = new ReportFilterDto(
            TenantId: tenantId,
            BranchId: effectiveBranchId,
            StartDate: startDate,
            EndDate: endDate,
            SearchTerm: searchTerm,
            Status: status,
            CustomerId: customerId,
            SupplierId: supplierId,
            SellerId: sellerId,
            CategoryId: categoryId,
            BankAccountId: bankAccountId,
            PageNumber: pageNumber < 1 ? 1 : pageNumber,
            PageSize: pageSize < 1 ? 50 : pageSize
        );

        return (filter, branchName, null);
    }

    private async Task AuditExportAsync(
        ReportFilterDto filter,
        string reportType,
        string format,
        int rowCount,
        string fileHash,
        CancellationToken cancellationToken)
    {
        try
        {
            var requestedBy = User.Identity?.Name ?? TenantUserResolver.GetUserId(User).ToString();
            var exportId = $"EXP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N").Substring(0, 6)}";

            var audit = new ReportExportAudit
            {
                TenantId = filter.TenantId,
                BranchId = filter.BranchId,
                ReportType = reportType,
                Format = format.ToLowerInvariant(),
                RequestedBy = requestedBy,
                RequestedAt = DateTimeOffset.UtcNow,
                FiltersJson = JsonSerializer.Serialize(filter),
                RowCount = rowCount,
                ExportId = exportId,
                FileHash = fileHash
            };

            _dbContext.Set<ReportExportAudit>().Add(audit);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao registrar auditoria de exportação para {ReportType} ({Format})", reportType, format);
        }
    }
    #endregion

    #region 1. Aging de Contas a Receber
    [HttpGet("aging-receivables")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetAgingReceivables(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        [FromQuery] Guid? customerId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, customerId, null, null, null, null,
            pageNumber, pageSize, "financial.reports.aging.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetAgingReceivablesAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("aging-receivables/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportAgingReceivables(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        [FromQuery] Guid? customerId,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, customerId, null, null, null, null,
            1, int.MaxValue, "financial.reports.aging.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetAgingReceivablesAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateAgingReceivablesPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"aging_receivables_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportAgingReceivables(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"aging_receivables_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportAgingReceivables(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"aging_receivables_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "AGING_RECEIVABLES", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 2. Aging de Contas a Pagar
    [HttpGet("aging-payables")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetAgingPayables(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        [FromQuery] Guid? supplierId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, null, supplierId, null, null, null,
            pageNumber, pageSize, "financial.reports.aging.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetAgingPayablesAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("aging-payables/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportAgingPayables(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        [FromQuery] Guid? supplierId,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, null, supplierId, null, null, null,
            1, int.MaxValue, "financial.reports.aging.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetAgingPayablesAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateAgingPayablesPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"aging_payables_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportAgingPayables(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"aging_payables_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportAgingPayables(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"aging_payables_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "AGING_PAYABLES", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 3. Fluxo de Caixa
    [HttpGet("cash-flow")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetCashFlow(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? bankAccountId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, null, null, null, null, null, bankAccountId,
            pageNumber, pageSize, "financial.reports.cashflow.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("cash-flow/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportCashFlow(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? bankAccountId,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, null, null, null, null, null, bankAccountId,
            1, int.MaxValue, "financial.reports.cashflow.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateConsolidatedStatementPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"cash_flow_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportConsolidatedStatement(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"cash_flow_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportConsolidatedStatement(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"cash_flow_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "CASH_FLOW", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 4. DRE Gerencial
    [HttpGet("dre")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetDre(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, null, null, null, null, null, null,
            1, 100, "financial.reports.dre.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("dre/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportDre(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, null, null, null, null, null, null,
            1, 100, "financial.reports.dre.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetConsolidatedStatementAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateConsolidatedStatementPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"dre_report_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportConsolidatedStatement(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"dre_report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportConsolidatedStatement(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"dre_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "DRE_REPORT", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 5. Produção Comercial & Comissões
    [HttpGet("commissions")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetCommissions(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? sellerId,
        [FromQuery] string? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, status, null, null, sellerId, null, null,
            pageNumber, pageSize, "financial.reports.commissions.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetCommercialProductivityAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("commissions/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportCommissions(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? sellerId,
        [FromQuery] string? status,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, null, status, null, null, sellerId, null, null,
            1, int.MaxValue, "financial.reports.commissions.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetCommercialProductivityAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateCommissionsPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"commissions_report_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportCommissions(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"commissions_report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportCommissions(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"commissions_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "COMMISSIONS_REPORT", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 6. Rentabilidade de Vendas & Produtos (CPV Histórico)
    [HttpGet("profitability")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetProfitability(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] Guid? categoryId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, null, null, null, null, categoryId, null,
            pageNumber, pageSize, "financial.reports.profitability.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetProfitabilityAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("profitability/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportProfitability(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] Guid? categoryId,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, null, null, null, null, categoryId, null,
            1, int.MaxValue, "financial.reports.profitability.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetProfitabilityAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateProfitabilityPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"profitability_report_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportProfitability(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"profitability_report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportProfitability(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"profitability_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "PROFITABILITY_REPORT", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion

    #region 7. Conciliação de Cartões
    [HttpGet("card-reconciliation")]
    [RequirePermission(Permissions.Reports.FinancialView)]
    public async Task<IActionResult> GetCardReconciliation(
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (filter, _, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, null, null, null, null, null,
            pageNumber, pageSize, "financial.reports.reconciliation.read", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetReconciliationDivergencesAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("card-reconciliation/export")]
    [RequirePermission(Permissions.Reports.FinancialExport)]
    public async Task<IActionResult> ExportCardReconciliation(
        [FromQuery] string format,
        [FromQuery] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? searchTerm,
        [FromQuery] string? status,
        CancellationToken cancellationToken = default)
    {
        var (filter, branchName, error) = await BuildFilterAndValidateScopeAsync(
            branchId, startDate, endDate, searchTerm, status, null, null, null, null, null,
            1, int.MaxValue, "financial.reports.reconciliation.export", cancellationToken);

        if (error != null) return error;

        var result = await _reportingService.GetReconciliationDivergencesAsync(filter, cancellationToken);
        byte[] content; string contentType; string fileName; string fileHash; int rowCount;

        if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ServerSidePdfReportGenerator.GenerateReconciliationPdf(result.Items, result.Summary, filter, branchName);
            contentType = "text/html";
            fileName = $"card_reconciliation_{DateTime.Now:yyyyMMdd_HHmmss}.html";
        }
        else if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            (content, fileHash, rowCount) = ClosedXmlSpreadsheetExporter.ExportCardReconciliation(result.Items, result.Summary, filter, branchName);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            fileName = $"card_reconciliation_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        }
        else
        {
            (content, fileHash, rowCount) = SimpleCsvExporter.ExportReconciliation(result.Items, result.Summary);
            contentType = "text/csv; charset=utf-8";
            fileName = $"card_reconciliation_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        }

        await AuditExportAsync(filter, "CARD_RECONCILIATION", format, rowCount, fileHash, cancellationToken);
        return File(content, contentType, fileName);
    }
    #endregion
}
