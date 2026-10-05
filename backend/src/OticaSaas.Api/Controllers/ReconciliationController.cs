using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Reconciliation;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

public sealed record MatchManualRequest(List<Guid> StatementItemIds, List<Guid> CandidateIds, string Notes);
public sealed record ReverseGroupRequest(string Reason);

[ApiController]
[Authorize]
[Route("api/financial/reconciliation")]
public sealed class ReconciliationController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BankReconciliationService _bankService;
    private readonly AcquirerReconciliationService _acquirerService;

    public ReconciliationController(
        AppDbContext dbContext,
        BankReconciliationService bankService,
        AcquirerReconciliationService acquirerService)
    {
        _dbContext = dbContext;
        _bankService = bankService;
        _acquirerService = acquirerService;
    }

    #region Bancária

    /// <summary>
    /// POST /api/financial/reconciliation/bank/import
    /// </summary>
    [HttpPost("bank/import")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> ImportBankStatement(
        [FromForm] IFormFile file,
        [FromForm] Guid branchId,
        [FromForm] Guid bankAccountId)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Arquivo OFX não fornecido." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var reader = new StreamReader(file.OpenReadStream());
        var ofxContent = await reader.ReadToEndAsync();

        var import = await _bankService.ImportStatementAsync(tenantId, branchId, bankAccountId, file.FileName, ofxContent, userId);
        return Ok(import);
    }

    /// <summary>
    /// GET /api/financial/reconciliation/bank/items
    /// </summary>
    [HttpGet("bank/items")]
    [HasPermission("financial", "view")]
    public async Task<IActionResult> GetBankItems(
        [FromQuery] Guid branchId,
        [FromQuery] Guid bankAccountId,
        [FromQuery] BankStatementItemStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 50 : pageSize;

        var query = _dbContext.BankStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.BankAccountId == bankAccountId);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.TxDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { data = items, total, page, pageSize });
    }

    /// <summary>
    /// GET /api/financial/reconciliation/bank/summary
    /// </summary>
    [HttpGet("bank/summary")]
    [HasPermission("financial", "view")]
    public async Task<IActionResult> GetBankSummary([FromQuery] Guid branchId, [FromQuery] Guid bankAccountId)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var items = await _dbContext.BankStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.BankAccountId == bankAccountId)
            .ToListAsync();

        var pendingCount = items.Count(i => i.Status == BankStatementItemStatus.PENDING);
        var suggestedCount = items.Count(i => i.Status == BankStatementItemStatus.SUGGESTED);
        var matchedCount = items.Count(i => i.Status == BankStatementItemStatus.MATCHED || i.Status == BankStatementItemStatus.AUTO_MATCHED);
        var totalAmount = items.Sum(i => i.Amount);

        return Ok(new { pendingCount, suggestedCount, matchedCount, totalAmount });
    }

    /// <summary>
    /// POST /api/financial/reconciliation/bank/auto-match
    /// </summary>
    [HttpPost("bank/auto-match")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> AutoMatchBank([FromQuery] Guid branchId, [FromQuery] Guid bankAccountId)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        await _bankService.AutoMatchPendingItemsAsync(tenantId, branchId, bankAccountId, userId);
        return Ok(new { message = "Auto-matching bancário concluído." });
    }

    /// <summary>
    /// POST /api/financial/reconciliation/bank/match
    /// </summary>
    [HttpPost("bank/match")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> MatchBankManual([FromQuery] Guid branchId, [FromBody] MatchManualRequest request)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        await _bankService.ReconcileManuallyAsync(tenantId, branchId, request.StatementItemIds, request.CandidateIds, request.Notes, userId);
        return Ok(new { message = "Conciliação bancária efetuada com sucesso." });
    }

    /// <summary>
    /// POST /api/financial/reconciliation/bank/groups/{groupId}/reverse
    /// </summary>
    [HttpPost("bank/groups/{groupId:guid}/reverse")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> ReverseBankGroup([FromRoute] Guid groupId, [FromBody] ReverseGroupRequest request)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        await _bankService.ReverseReconciliationGroupAsync(tenantId, groupId, request.Reason, userId);
        return Ok(new { message = "Conciliação bancária revertida de forma imutável." });
    }

    #endregion

    #region Adquirentes

    /// <summary>
    /// POST /api/financial/reconciliation/acquirer/import
    /// </summary>
    [HttpPost("acquirer/import")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> ImportAcquirerStatement(
        [FromForm] IFormFile file,
        [FromForm] Guid branchId,
        [FromForm] string acquirerName,
        [FromForm] string merchantId)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Arquivo CSV não fornecido." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var reader = new StreamReader(file.OpenReadStream());
        var csvContent = await reader.ReadToEndAsync();

        var import = await _acquirerService.ImportStatementAsync(tenantId, branchId, acquirerName, merchantId, file.FileName, csvContent, userId);
        return Ok(import);
    }

    /// <summary>
    /// GET /api/financial/reconciliation/acquirer/items
    /// </summary>
    [HttpGet("acquirer/items")]
    [HasPermission("financial", "view")]
    public async Task<IActionResult> GetAcquirerItems(
        [FromQuery] Guid branchId,
        [FromQuery] string acquirerName,
        [FromQuery] AcquirerStatementItemStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 50 : pageSize;

        var query = _dbContext.AcquirerStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.AcquirerName == acquirerName);

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.TransactionDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { data = items, total, page, pageSize });
    }

    /// <summary>
    /// GET /api/financial/reconciliation/acquirer/summary
    /// </summary>
    [HttpGet("acquirer/summary")]
    [HasPermission("financial", "view")]
    public async Task<IActionResult> GetAcquirerSummary([FromQuery] Guid branchId, [FromQuery] string acquirerName)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var items = await _dbContext.AcquirerStatementItems
            .Where(i => i.TenantId == tenantId && i.BranchId == branchId && i.AcquirerName == acquirerName)
            .ToListAsync();

        var pendingCount = items.Count(i => i.Status == AcquirerStatementItemStatus.PENDING);
        var divergentCount = items.Count(i => i.Status == AcquirerStatementItemStatus.DIVERGENT);
        var matchedCount = items.Count(i => i.Status == AcquirerStatementItemStatus.MATCHED || i.Status == AcquirerStatementItemStatus.AUTO_MATCHED);
        var totalFeeDiscrepancy = items.Sum(i => i.FeeDiscrepancyAmount);

        return Ok(new { pendingCount, divergentCount, matchedCount, totalFeeDiscrepancy });
    }

    /// <summary>
    /// POST /api/financial/reconciliation/acquirer/auto-match
    /// </summary>
    [HttpPost("acquirer/auto-match")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> AutoMatchAcquirer([FromQuery] Guid branchId, [FromQuery] string acquirerName)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        await _acquirerService.AutoMatchPendingItemsAsync(tenantId, branchId, acquirerName, userId);
        return Ok(new { message = "Auto-matching de adquirente concluído." });
    }

    /// <summary>
    /// POST /api/financial/reconciliation/acquirer/groups/{groupId}/reverse
    /// </summary>
    [HttpPost("acquirer/groups/{groupId:guid}/reverse")]
    [HasPermission("financial", "reconcile")]
    public async Task<IActionResult> ReverseAcquirerGroup([FromRoute] Guid groupId, [FromBody] ReverseGroupRequest request)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        await _acquirerService.ReverseReconciliationGroupAsync(tenantId, groupId, request.Reason, userId);
        return Ok(new { message = "Conciliação de adquirente revertida de forma imutável." });
    }

    #endregion
}
