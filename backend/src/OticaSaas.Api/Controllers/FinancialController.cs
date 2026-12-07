using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OticaSaas.Api.Attributes;
using OticaSaas.Domain.Common;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/financial")]
public sealed class FinancialController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IIdempotencyService _idempotencyService;
    private readonly OticaSaas.Application.Services.Credit.CustomerCreditEngineService _creditEngine;

    public FinancialController(
        AppDbContext dbContext,
        IIdempotencyService idempotencyService,
        OticaSaas.Application.Services.Credit.CustomerCreditEngineService creditEngine)
    {
        _dbContext = dbContext;
        _idempotencyService = idempotencyService;
        _creditEngine = creditEngine;
    }

    #region Receivables (Contas a Receber)

    [HttpGet("receivables")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/receivables")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> ListReceivables(
        [FromRoute] Guid? branchId,
        [FromQuery] string? status,
        [FromQuery] Guid? customerId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _dbContext.FinancialReceivables
            .Include(r => r.Customer)
            .Include(r => r.Branch)
            .Include(r => r.Payments)
            .Include(r => r.Reversals)
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(r => r.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var stUpper = status.ToUpper();
            if (stUpper == "OVERDUE")
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                query = query.Where(r => r.Status != "PAID" && r.Status != "CANCELED" && r.DueDate < today && r.PaidAmount < r.OriginalAmount);
            }
            else
            {
                query = query.Where(r => r.Status == stUpper || r.Status == status);
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(r => r.ReceivableNumber.ToLower().Contains(s)
                || r.Description.ToLower().Contains(s)
                || (r.Customer != null && r.Customer.Name.ToLower().Contains(s)));
        }

        if (startDate.HasValue)
        {
            query = query.Where(r => r.DueDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(r => r.DueDate <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var rawItems = await query
            .OrderByDescending(r => r.DueDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(r => new
        {
            r.Id,
            r.BranchId,
            BranchName = r.Branch != null ? r.Branch.Name : string.Empty,
            r.CustomerId,
            CustomerName = r.Customer != null ? r.Customer.Name : null,
            r.SaleId,
            r.ReceivableNumber,
            r.Description,
            r.OriginalAmount,
            r.Amount,
            r.EffectiveAmount,
            r.PaidAmount,
            r.RemainingAmount,
            r.IsOverdue,
            r.IssueDate,
            r.DueDate,
            r.PaidDate,
            r.Status,
            r.Source,
            r.PaymentMethod,
            r.InstallmentNumber,
            r.TotalInstallments,
            r.Version,
            r.CreatedAt
        });

        return Ok(new { items, page, pageSize, total });
    }

    [HttpGet("/api/v1/branches/{branchId:guid}/financial/receivables/summary")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetReceivablesSummary(
        [FromRoute] Guid branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var query = _dbContext.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.BranchId == branchId && r.DeletedAt == null);

        if (startDate.HasValue)
        {
            query = query.Where(r => r.DueDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(r => r.DueDate <= endDate.Value);
        }

        var list = await query.Include(r => r.Payments).Include(r => r.Reversals).ToListAsync(cancellationToken);

        var openAmount = list.Where(r => r.Status == "OPEN").Sum(r => r.RemainingAmount);
        var partiallyPaidAmount = list.Where(r => r.Status == "PARTIALLY_PAID").Sum(r => r.RemainingAmount);
        var overdueAmount = list.Where(r => r.IsOverdue).Sum(r => r.RemainingAmount);
        var paidMonthAmount = list.Where(r => r.Status == "PAID").Sum(r => r.EffectiveAmount);
        var totalAmount = list.Sum(r => r.EffectiveAmount);

        return Ok(new
        {
            totalOpenAmount = openAmount + partiallyPaidAmount,
            openCount = list.Count(r => r.Status == "OPEN"),
            partiallyPaidAmount,
            partiallyPaidCount = list.Count(r => r.Status == "PARTIALLY_PAID"),
            overdueAmount,
            overdueCount = list.Count(r => r.IsOverdue),
            paidMonthAmount,
            paidCount = list.Count(r => r.Status == "PAID"),
            totalAmount,
            totalCount = list.Count
        });
    }

    [HttpGet("receivables/{id:guid}")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/receivables/{id:guid}")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetReceivableById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var receivable = await _dbContext.FinancialReceivables
            .Include(r => r.Customer)
            .Include(r => r.Branch)
            .Include(r => r.Sale)
                .ThenInclude(s => s.Items)
            .Include(r => r.Payments)
            .Include(r => r.Reversals)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && r.DeletedAt == null, cancellationToken);

        if (receivable == null) return NotFound(new { message = "Recebível não encontrado" });

        var response = new
        {
            receivable.Id,
            receivable.TenantId,
            receivable.BranchId,
            BranchName = receivable.Branch?.Name,
            receivable.CustomerId,
            CustomerName = receivable.Customer?.Name,
            CustomerDocument = receivable.Customer?.Cpf,
            receivable.SaleId,
            SaleNumber = receivable.Sale?.SaleNumber,
            SaleStatus = receivable.Sale?.Status,
            SaleTotal = receivable.Sale?.TotalAmount,
            SaleItems = receivable.Sale?.Items.Select(i => new
            {
                i.Id,
                ProductName = i.Description,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal
            }),
            receivable.ReceivableNumber,
            receivable.Description,
            receivable.OriginalAmount,
            receivable.Amount,
            receivable.EffectiveAmount,
            receivable.PaidAmount,
            receivable.RemainingAmount,
            receivable.IsOverdue,
            receivable.IssueDate,
            receivable.DueDate,
            receivable.PaidDate,
            receivable.Status,
            receivable.Source,
            receivable.PaymentMethod,
            receivable.InstallmentNumber,
            receivable.TotalInstallments,
            receivable.Version,
            receivable.CreatedAt,
            Payments = receivable.Payments.OrderByDescending(p => p.PaidAt).Select(p => new
            {
                p.Id,
                p.Amount,
                p.DiscountAmount,
                p.InterestAmount,
                p.PenaltyAmount,
                p.PaidAt,
                p.PaymentMethod,
                p.UserId,
                p.IdempotencyKey,
                p.Notes
            }),
            Reversals = receivable.Reversals.OrderByDescending(r => r.RevertedAt).Select(rv => new
            {
                rv.Id,
                rv.FinancialReceivablePaymentId,
                rv.RevertedAmount,
                rv.RevertedAt,
                rv.UserId,
                rv.Reason
            })
        };

        return Ok(response);
    }

    [HttpPost("receivables")]
    [RequirePermission(Permissions.Finance.ReceivablesSettle)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/receivables")]
    [RequirePermission(Permissions.Finance.ReceivablesSettle)]
    [Authorize(Policy = "financeiro.receber.criar_manual")]
    public async Task<IActionResult> CreateReceivable([FromRoute] Guid? branchId, [FromBody] CreateReceivableDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var targetBranchId = branchId ?? dto.BranchId;

        var currentYear = DateTime.UtcNow.Year;
        var recNumber = $"REC-{currentYear}-MANU-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var receivable = new FinancialReceivable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = targetBranchId,
            CustomerId = dto.CustomerId,
            ReceivableNumber = recNumber,
            Description = dto.Description,
            OriginalAmount = dto.Amount,
            Amount = dto.Amount,
            IssueDate = dto.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = dto.DueDate,
            PaidDate = dto.Status == "PAID" ? (dto.PaidDate ?? DateOnly.FromDateTime(DateTime.UtcNow)) : null,
            Status = dto.Status ?? "OPEN",
            Source = "manual",
            OriginType = "Manual",
            OriginId = null,
            PaymentMethod = dto.PaymentMethod,
            PaidAmount = dto.Status == "PAID" ? dto.Amount : 0m,
            InstallmentNumber = dto.InstallmentNumber ?? 1,
            TotalInstallments = dto.TotalInstallments ?? 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _dbContext.FinancialReceivables.Add(receivable);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(receivable);
    }

    [HttpPost("receivables/{id:guid}/pay")]
    [RequirePermission(Permissions.Finance.ReceivablesSettle)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/receivables/{id:guid}/pay")]
    [RequirePermission(Permissions.Finance.ReceivablesSettle)]
    [Authorize(Policy = "financeiro.receber.baixar")]
    public async Task<IActionResult> PayReceivable(
        [FromRoute] Guid id,
        [FromBody] PayReceivableDto dto,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var receivable = await _dbContext.FinancialReceivables
            .Include(r => r.Payments)
            .Include(r => r.Reversals)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && r.DeletedAt == null, cancellationToken);

        if (receivable == null) return NotFound(new { message = "Recebível não encontrado" });

        // OCC check
        if (!string.IsNullOrWhiteSpace(ifMatch) && int.TryParse(ifMatch.Replace("\"", ""), out var expectedVersion))
        {
            if (receivable.Version != expectedVersion)
            {
                return StatusCode(409, new { message = "O recebível foi alterado por outro usuário. Recarregue os dados.", currentVersion = receivable.Version });
            }
        }

        var payAmount = dto.Amount > 0 ? dto.Amount : receivable.RemainingAmount;
        var payment = new FinancialReceivablePayment(
            tenantId,
            receivable.BranchId,
            receivable.Id,
            amount: payAmount,
            discountAmount: dto.DiscountAmount ?? 0m,
            interestAmount: dto.InterestAmount ?? 0m,
            penaltyAmount: dto.PenaltyAmount ?? 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: dto.PaymentMethod ?? "pix",
            userId: userId,
            idempotencyKey: idempotencyKey,
            notes: dto.Notes
        );

        try
        {
            receivable.RegisterPayment(payment);
            receivable.UpdatedBy = userId;
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (receivable.CustomerId.HasValue)
            {
                await _creditEngine.RebuildExposureAsync(tenantId, receivable.CustomerId.Value, cancellationToken);
            }

            return Ok(receivable);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("receivables/{id:guid}/reversals")]
    [RequirePermission(Permissions.Finance.ReceivablesReverse)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/receivables/{id:guid}/reversals")]
    [RequirePermission(Permissions.Finance.ReceivablesReverse)]
    [Authorize(Policy = "financeiro.receber.estornar")]
    public async Task<IActionResult> ReverseReceivablePayment(
        [FromRoute] Guid id,
        [FromBody] ReversePaymentDto dto,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            return BadRequest(new { message = "O motivo do estorno é obrigatório." });
        }

        var receivable = await _dbContext.FinancialReceivables
            .Include(r => r.Payments)
            .Include(r => r.Reversals)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && r.DeletedAt == null, cancellationToken);

        if (receivable == null) return NotFound(new { message = "Recebível não encontrado." });

        var latestPayment = receivable.Payments.OrderByDescending(p => p.PaidAt).FirstOrDefault();
        if (latestPayment == null)
        {
            return BadRequest(new { message = "Não há pagamentos registrados para estornar." });
        }

        var reversal = new FinancialReceivablePaymentReversal(
            tenantId,
            receivable.BranchId,
            receivable.Id,
            latestPayment.Id,
            revertedAmount: latestPayment.Amount,
            revertedAt: DateTimeOffset.UtcNow,
            userId: userId,
            reason: dto.Reason
        );

        try
        {
            receivable.RegisterReversal(reversal);
            receivable.UpdatedBy = userId;
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (receivable.CustomerId.HasValue)
            {
                await _creditEngine.RebuildExposureAsync(tenantId, receivable.CustomerId.Value, cancellationToken);
            }

            return Ok(receivable);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("receivables/{id:guid}/cancel")]
    [RequirePermission(Permissions.Finance.ReceivablesReverse)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/receivables/{id:guid}/cancel")]
    [RequirePermission(Permissions.Finance.ReceivablesReverse)]
    [Authorize(Policy = "financeiro.receber.cancelar")]
    public async Task<IActionResult> CancelReceivable([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var receivable = await _dbContext.FinancialReceivables
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && r.DeletedAt == null, cancellationToken);

        if (receivable == null) return NotFound(new { message = "Recebível não encontrado" });

        if (receivable.PaidAmount > 0)
        {
            return BadRequest(new { message = "Recebíveis com baixas parciais ou totais não podem ser cancelados diretamente. Realize o estorno primeiro." });
        }

        receivable.Status = "CANCELED";
        receivable.Version++;
        receivable.UpdatedAt = DateTimeOffset.UtcNow;
        receivable.UpdatedBy = userId;

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (receivable.CustomerId.HasValue)
        {
            await _creditEngine.RebuildExposureAsync(tenantId, receivable.CustomerId.Value, cancellationToken);
        }

        return Ok(new { success = true, message = "Recebível cancelado com sucesso." });
    }

    [HttpPost("receivables/pay-batch")]
    [RequirePermission(Permissions.Finance.ReceivablesSettle)]
    [RequireActiveCashSession]
    public async Task<IActionResult> PayBatch([FromBody] PayBatchDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        if (!Request.Headers.TryGetValue("X-Idempotency-Key", out var idempotencyKeyValues))
        {
            return BadRequest(new { message = "X-Idempotency-Key header is required" });
        }
        var idempotencyKey = idempotencyKeyValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new { message = "X-Idempotency-Key cannot be empty" });
        }

        var requestJson = JsonSerializer.Serialize(dto);
        using var sha256 = SHA256.Create();
        var requestHash = Convert.ToHexString(sha256.ComputeHash(Encoding.UTF8.GetBytes(requestJson)));

        var route = "/api/financial/receivables/pay-batch";
        var (isProcessed, cachedStatusCode, cachedPayload, status) = await _idempotencyService.TryGetExistingResponseAsync(
            tenantId, dto.BranchId, route, idempotencyKey, requestHash, cancellationToken);

        if (status == "conflict")
        {
            return StatusCode(409, new { message = "Idempotency key already used with a different request payload." });
        }
        if (status == "processing")
        {
            return StatusCode(409, new { message = "Request is currently being processed." });
        }
        if (isProcessed && cachedStatusCode.HasValue)
        {
            var cachedObj = JsonSerializer.Deserialize<object>(cachedPayload ?? "{}");
            return StatusCode(cachedStatusCode.Value, cachedObj);
        }

        var began = await _idempotencyService.BeginProcessingAsync(
            tenantId, dto.BranchId, userId, route, idempotencyKey, requestHash, cancellationToken);

        if (!began)
        {
            return StatusCode(409, new { message = "Request is currently being processed or already processed." });
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var receivableIds = dto.SelectedReceivableIds;
            if (receivableIds == null || receivableIds.Length == 0)
            {
                var errMsg = "Pelo menos um recebível deve ser selecionado.";
                await _idempotencyService.MarkFailedAsync(tenantId, dto.BranchId, route, idempotencyKey, errMsg, cancellationToken);
                return BadRequest(new { message = errMsg });
            }

            var receivables = await _dbContext.FinancialReceivables
                .FromSqlRaw("SELECT * FROM financial_receivables WHERE tenant_id = {0} AND id = ANY({1}) AND status != 'paid' AND deleted_at IS NULL ORDER BY due_date FOR UPDATE", tenantId, receivableIds)
                .ToListAsync(cancellationToken);

            if (receivables.Count == 0)
            {
                var errMsg = "Nenhum recebível em aberto foi encontrado para os IDs informados.";
                await _idempotencyService.MarkFailedAsync(tenantId, dto.BranchId, route, idempotencyKey, errMsg, cancellationToken);
                return BadRequest(new { message = errMsg });
            }

            if (receivables.Any(r => r.CustomerId != dto.CustomerId))
            {
                var errMsg = "Os recebíveis selecionados pertencem a clientes diferentes.";
                await _idempotencyService.MarkFailedAsync(tenantId, dto.BranchId, route, idempotencyKey, errMsg, cancellationToken);
                return BadRequest(new { message = errMsg });
            }

            var totalOpenAmount = receivables.Sum(r => r.Amount - r.PaidAmount);
            if (dto.AmountPaid > totalOpenAmount)
            {
                var errMsg = "Valor recebido excede o saldo em aberto do cliente.";
                await _idempotencyService.MarkFailedAsync(tenantId, dto.BranchId, route, idempotencyKey, errMsg, cancellationToken);
                return BadRequest(new { message = errMsg });
            }

            var payment = new ReceivablePayment
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                CustomerId = dto.CustomerId,
                PaymentDate = DateTimeOffset.UtcNow,
                AmountPaid = dto.AmountPaid,
                PaymentMethod = dto.PaymentMethod,
                CashSessionId = dto.CashSessionId,
                TerminalId = Guid.TryParse(Request.Headers["X-Terminal-Id"].FirstOrDefault(), out var termId) ? termId : null,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };
            _dbContext.ReceivablePayments.Add(payment);

            var remaining = dto.AmountPaid;
            var responseAllocations = new List<object>();

            foreach (var rec in receivables)
            {
                if (remaining <= 0) break;

                var currentBalance = rec.Amount - rec.PaidAmount;
                var allocated = Math.Min(remaining, currentBalance);

                var allocation = new ReceivablePaymentAllocation
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ReceivablePaymentId = payment.Id,
                    FinancialReceivableId = rec.Id,
                    AllocatedAmount = allocated,
                    PreviousRemainingAmount = currentBalance,
                    NewRemainingAmount = currentBalance - allocated
                };
                _dbContext.ReceivablePaymentAllocations.Add(allocation);

                rec.PaidAmount += allocated;
                rec.RemainingAmount = currentBalance - allocated;
                rec.Status = rec.RemainingAmount == 0 ? "paid" : "open";
                rec.PaidDate = DateOnly.FromDateTime(DateTime.UtcNow.Date);
                rec.Version += 1;
                rec.UpdatedAt = DateTimeOffset.UtcNow;
                rec.UpdatedBy = userId;

                remaining -= allocated;

                responseAllocations.Add(new
                {
                    receivableId = rec.Id,
                    previousRemainingAmount = currentBalance,
                    allocatedAmount = allocated,
                    newRemainingAmount = rec.RemainingAmount,
                    status = rec.Status
                });
            }

            var isCash = dto.PaymentMethod.Equals("dinheiro", StringComparison.OrdinalIgnoreCase);
            var cashMovement = new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                CashSessionId = dto.CashSessionId,
                Amount = dto.AmountPaid,
                Type = "in",
                PaymentMethod = dto.PaymentMethod,
                Description = dto.Notes ?? "Recebimento em lote",
                Category = isCash ? "cash" : "electronic",
                TerminalId = payment.TerminalId ?? Guid.Empty,
                CorrelationId = Guid.TryParse(Request.Headers["X-Correlation-Id"].FirstOrDefault(), out var corrId) ? corrId : (Guid?)null,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _dbContext.CashMovements.Add(cashMovement);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            // Recompor imediatamente a exposição de crédito do cliente após a baixa de parcelas
            await _creditEngine.RebuildExposureAsync(tenantId, payment.CustomerId, cancellationToken);

            var responseObj = new
            {
                paymentId = payment.Id,
                customerId = payment.CustomerId,
                amountPaid = payment.AmountPaid,
                paymentMethod = payment.PaymentMethod,
                cashMovementCategory = cashMovement.Category,
                allocations = responseAllocations,
                receiptNumber = $"REC-{payment.Id.ToString().Substring(0, 8).ToUpper()}"
            };

            var successPayload = JsonSerializer.Serialize(responseObj);
            await _idempotencyService.SaveResponseAsync(tenantId, dto.BranchId, route, idempotencyKey, 200, successPayload, cancellationToken);

            return Ok(responseObj);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            await _idempotencyService.MarkFailedAsync(tenantId, dto.BranchId, route, idempotencyKey, ex.Message, cancellationToken);
            return StatusCode(500, new { message = "Ocorreu um erro interno no servidor.", error = ex.Message });
        }
    }

    [HttpPost("receivables/payments/{paymentId:guid}/reverse")]
    [RequirePermission(Permissions.Finance.ReceivablesReverse)]
    [RequireActiveCashSession]
    public async Task<IActionResult> ReversePayment(Guid paymentId, [FromBody] ReversePaymentDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (!Request.Headers.TryGetValue("X-Idempotency-Key", out var idempotencyKeyValues))
        {
            return BadRequest(new { message = "X-Idempotency-Key header is required" });
        }
        var idempotencyKey = idempotencyKeyValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new { message = "X-Idempotency-Key cannot be empty" });
        }

        var requestJson = JsonSerializer.Serialize(dto);
        using var sha256 = SHA256.Create();
        var requestHash = Convert.ToHexString(sha256.ComputeHash(Encoding.UTF8.GetBytes(requestJson)));

        var route = $"/api/financial/receivables/payments/{paymentId}/reverse";
        var (isProcessed, cachedStatusCode, cachedPayload, status) = await _idempotencyService.TryGetExistingResponseAsync(
            tenantId, tenantId, route, idempotencyKey, requestHash, cancellationToken);

        if (status == "conflict")
        {
            return StatusCode(409, new { message = "Idempotency key already used with a different request payload." });
        }
        if (status == "processing")
        {
            return StatusCode(409, new { message = "Request is currently being processed." });
        }
        if (isProcessed && cachedStatusCode.HasValue)
        {
            var cachedObj = JsonSerializer.Deserialize<object>(cachedPayload ?? "{}");
            return StatusCode(cachedStatusCode.Value, cachedObj);
        }

        var began = await _idempotencyService.BeginProcessingAsync(
            tenantId, tenantId, userId, route, idempotencyKey, requestHash, cancellationToken);

        if (!began)
        {
            return StatusCode(409, new { message = "Request is currently being processed or already processed." });
        }

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var alreadyReversed = await _dbContext.ReceivablePaymentReversals
                .AnyAsync(r => r.TenantId == tenantId && r.ReceivablePaymentId == paymentId, cancellationToken);

            if (alreadyReversed)
            {
                var errMsg = "Este recebimento já foi estornado anteriormente.";
                await _idempotencyService.MarkFailedAsync(tenantId, tenantId, route, idempotencyKey, errMsg, cancellationToken);
                return StatusCode(409, new { message = errMsg });
            }

            var payment = await _dbContext.ReceivablePayments
                .Include(p => p.Allocations)
                .FirstOrDefaultAsync(p => p.Id == paymentId && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

            if (payment == null)
            {
                var errMsg = "Recebimento original não encontrado.";
                await _idempotencyService.MarkFailedAsync(tenantId, tenantId, route, idempotencyKey, errMsg, cancellationToken);
                return NotFound(new { message = errMsg });
            }

            foreach (var alloc in payment.Allocations)
            {
                var receivables = await _dbContext.FinancialReceivables
                    .FromSqlRaw("SELECT * FROM financial_receivables WHERE tenant_id = {0} AND id = {1} FOR UPDATE", tenantId, alloc.FinancialReceivableId)
                    .ToListAsync(cancellationToken);

                var rec = receivables.FirstOrDefault();
                if (rec != null)
                {
                    rec.RemainingAmount = Math.Min(rec.Amount, rec.RemainingAmount + alloc.AllocatedAmount);
                    rec.PaidAmount = Math.Max(0m, rec.Amount - rec.RemainingAmount);
                    rec.Status = rec.RemainingAmount == 0m ? "paid" : "open";
                    if (rec.RemainingAmount == rec.Amount)
                    {
                        rec.PaidDate = null;
                    }
                    rec.Version += 1;
                    rec.UpdatedAt = DateTimeOffset.UtcNow;
                    rec.UpdatedBy = userId;
                }
            }

            var reversal = new ReceivablePaymentReversal
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ReceivablePaymentId = paymentId,
                ReversalDate = DateTimeOffset.UtcNow,
                ReversedAmount = payment.AmountPaid,
                Reason = dto.Reason,
                AuthorizedById = dto.AuthorizedById,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };
            _dbContext.ReceivablePaymentReversals.Add(reversal);

            Guid? branchId = null;
            if (Request.Headers.TryGetValue("X-Branch-Id", out var branchHeaderValue) &&
                Guid.TryParse(branchHeaderValue.FirstOrDefault(), out var parsedBranchId))
            {
                branchId = parsedBranchId;
            }
            var targetBranchId = branchId ?? payment.BranchId;

            var cashSession = await _dbContext.CashSessions
                .FirstOrDefaultAsync(cs => cs.TenantId == tenantId && cs.BranchId == targetBranchId && cs.Status == "open", cancellationToken);

            if (cashSession != null)
            {
                var isCash = payment.PaymentMethod.Equals("dinheiro", StringComparison.OrdinalIgnoreCase);
                var cashMovement = new CashMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = payment.BranchId,
                    CashSessionId = cashSession.Id,
                    Amount = -payment.AmountPaid,
                    Type = "out",
                    PaymentMethod = payment.PaymentMethod,
                    Description = $"Estorno de recebimento {paymentId}: {dto.Reason}",
                    Category = isCash ? "cash" : "electronic",
                    TerminalId = payment.TerminalId,
                    CorrelationId = Guid.TryParse(Request.Headers["X-Correlation-Id"].FirstOrDefault(), out var corrId) ? corrId : (Guid?)null,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _dbContext.CashMovements.Add(cashMovement);
            }

            var auditEvent = new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ActorUserId = userId,
                Action = "ReceivablePaymentReversal",
                Metadata = JsonSerializer.Serialize(new { message = $"Estorno de pagamento {paymentId} por {dto.Reason}. Valor: R$ {payment.AmountPaid}" }),
                OccurredAt = DateTimeOffset.UtcNow
            };
            _dbContext.AuditEvents.Add(auditEvent);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            // Recompor imediatamente a exposição de crédito do cliente após o estorno de recebimento
            await _creditEngine.RebuildExposureAsync(tenantId, payment.CustomerId, cancellationToken);

            var responseObj = new
            {
                success = true,
                message = "Recebimento estornado com sucesso.",
                reversalId = reversal.Id,
                paymentId = paymentId,
                amountReversed = payment.AmountPaid
            };

            var successPayload = JsonSerializer.Serialize(responseObj);
            await _idempotencyService.SaveResponseAsync(tenantId, tenantId, route, idempotencyKey, 200, successPayload, cancellationToken);

            return Ok(responseObj);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            await _idempotencyService.MarkFailedAsync(tenantId, tenantId, route, idempotencyKey, ex.Message, cancellationToken);
            return StatusCode(500, new { message = "Ocorreu um erro interno no servidor.", error = ex.Message });
        }
    }

    #endregion

    #region Payables (Contas a Pagar)

    [HttpGet("payables")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/payables")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    [Authorize(Policy = "financeiro.pagar.visualizar")]
    public async Task<IActionResult> ListPayables(
        [FromRoute] Guid? branchId,
        [FromQuery] string? status,
        [FromQuery] Guid? supplierId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var query = _dbContext.FinancialPayables
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Include(p => p.Payments)
            .Include(p => p.Reversals)
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(p => p.BranchId == branchId.Value);
        }

        if (supplierId.HasValue)
        {
            query = query.Where(p => p.SupplierId == supplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var stUpper = status.ToUpper();
            if (stUpper == "OVERDUE")
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                query = query.Where(p => p.Status != "PAID" && p.Status != "CANCELED" && p.DueDate < today && p.PaidAmount < p.OriginalAmount);
            }
            else
            {
                query = query.Where(p => p.Status == stUpper || p.Status == status);
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(p => p.PayableNumber.ToLower().Contains(s)
                || p.Description.ToLower().Contains(s)
                || (p.DocumentNumber != null && p.DocumentNumber.ToLower().Contains(s))
                || (p.Supplier != null && p.Supplier.Name.ToLower().Contains(s)));
        }

        if (startDate.HasValue)
        {
            query = query.Where(p => p.DueDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(p => p.DueDate <= endDate.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var rawItems = await query
            .OrderByDescending(p => p.DueDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rawItems.Select(p => new
        {
            p.Id,
            p.BranchId,
            BranchName = p.Branch != null ? p.Branch.Name : string.Empty,
            p.SupplierId,
            SupplierName = p.Supplier != null ? p.Supplier.Name : null,
            p.PurchaseId,
            p.PayableNumber,
            p.Description,
            p.OriginalAmount,
            p.Amount,
            p.EffectiveAmount,
            p.PaidAmount,
            p.RemainingAmount,
            p.IsOverdue,
            p.CompetenceDate,
            p.IssueDate,
            p.DueDate,
            p.PaidDate,
            p.Status,
            p.Source,
            p.OriginType,
            p.OriginId,
            p.DocumentType,
            p.DocumentNumber,
            p.FiscalKey,
            p.PaymentMethod,
            p.InstallmentNumber,
            p.TotalInstallments,
            p.Version,
            p.CreatedAt
        });

        return Ok(new { items, page, pageSize, total });
    }

    [HttpGet("/api/v1/branches/{branchId:guid}/financial/payables/summary")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    [Authorize(Policy = "financeiro.pagar.visualizar")]
    public async Task<IActionResult> GetPayablesSummary(
        [FromRoute] Guid branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var in7Days = today.AddDays(7);

        var query = _dbContext.FinancialPayables
            .Where(p => p.TenantId == tenantId && p.BranchId == branchId && p.DeletedAt == null);

        if (startDate.HasValue)
        {
            query = query.Where(p => p.DueDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(p => p.DueDate <= endDate.Value);
        }

        var list = await query.Include(p => p.Payments).Include(p => p.Reversals).ToListAsync(cancellationToken);

        var openAmount = list.Where(p => p.Status == "OPEN").Sum(p => p.RemainingAmount);
        var partiallyPaidAmount = list.Where(p => p.Status == "PARTIALLY_PAID").Sum(p => p.RemainingAmount);
        var overdueAmount = list.Where(p => p.IsOverdue).Sum(p => p.RemainingAmount);
        var paidMonthAmount = list.Where(p => p.Status == "PAID").Sum(p => p.EffectiveAmount);
        
        var dueTodayAmount = list.Where(p => p.Status != "PAID" && p.Status != "CANCELED" && p.DueDate == today).Sum(p => p.RemainingAmount);
        var dueTodayCount = list.Count(p => p.Status != "PAID" && p.Status != "CANCELED" && p.DueDate == today);

        var dueNext7DaysAmount = list.Where(p => p.Status != "PAID" && p.Status != "CANCELED" && p.DueDate >= today && p.DueDate <= in7Days).Sum(p => p.RemainingAmount);
        var dueNext7DaysCount = list.Count(p => p.Status != "PAID" && p.Status != "CANCELED" && p.DueDate >= today && p.DueDate <= in7Days);

        var totalAmount = list.Sum(p => p.EffectiveAmount);

        return Ok(new
        {
            totalOpenAmount = openAmount + partiallyPaidAmount,
            openCount = list.Count(p => p.Status == "OPEN"),
            partiallyPaidAmount,
            partiallyPaidCount = list.Count(p => p.Status == "PARTIALLY_PAID"),
            overdueAmount,
            overdueCount = list.Count(p => p.IsOverdue),
            dueTodayAmount,
            dueTodayCount,
            dueNext7DaysAmount,
            dueNext7DaysCount,
            paidMonthAmount,
            paidCount = list.Count(p => p.Status == "PAID"),
            totalAmount,
            totalCount = list.Count
        });
    }

    [HttpGet("payables/{id:guid}")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/payables/{id:guid}")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    [Authorize(Policy = "financeiro.pagar.visualizar")]
    public async Task<IActionResult> GetPayableById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var payable = await _dbContext.FinancialPayables
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Include(p => p.Payments)
            .Include(p => p.Reversals)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (payable == null) return NotFound(new { message = "Conta a pagar não encontrada" });

        var response = new
        {
            payable.Id,
            payable.TenantId,
            payable.BranchId,
            BranchName = payable.Branch?.Name,
            payable.SupplierId,
            SupplierName = payable.Supplier?.Name,
            SupplierDocument = payable.Supplier?.Document,
            payable.PurchaseId,
            payable.PurchaseReconciliationId,
            payable.PayableNumber,
            payable.Description,
            payable.OriginalAmount,
            payable.Amount,
            payable.EffectiveAmount,
            payable.PaidAmount,
            payable.RemainingAmount,
            payable.IsOverdue,
            payable.CompetenceDate,
            payable.IssueDate,
            payable.DueDate,
            payable.PaidDate,
            payable.Status,
            payable.Source,
            payable.OriginType,
            payable.OriginId,
            payable.DocumentType,
            payable.DocumentNumber,
            payable.FiscalKey,
            payable.PaymentMethod,
            payable.InstallmentNumber,
            payable.TotalInstallments,
            payable.Version,
            payable.CreatedAt,
            Payments = payable.Payments.OrderByDescending(p => p.PaidAt).Select(p => new
            {
                p.Id,
                p.Amount,
                p.DiscountAmount,
                p.InterestAmount,
                p.PenaltyAmount,
                p.PaidAt,
                p.PaymentMethod,
                p.CashAccountId,
                p.UserId,
                p.IdempotencyKey,
                p.Notes
            }),
            Reversals = payable.Reversals.OrderByDescending(r => r.RevertedAt).Select(rv => new
            {
                rv.Id,
                rv.FinancialPayablePaymentId,
                rv.RevertedAmount,
                rv.RevertedAt,
                rv.UserId,
                rv.Reason
            })
        };

        return Ok(response);
    }

    [HttpPost("payables")]
    [RequirePermission(Permissions.Finance.PayablesSettle)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/payables")]
    [RequirePermission(Permissions.Finance.PayablesSettle)]
    [Authorize(Policy = "financeiro.pagar.criar_manual")]
    public async Task<IActionResult> CreatePayable([FromRoute] Guid? branchId, [FromBody] CreatePayableDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var targetBranchId = branchId ?? dto.BranchId;

        var currentYear = DateTime.UtcNow.Year;
        var payNumber = $"PAG-{currentYear}-MANU-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var payable = new FinancialPayable
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = targetBranchId,
            SupplierId = dto.SupplierId,
            PayableNumber = payNumber,
            Description = dto.Description,
            OriginalAmount = dto.Amount,
            Amount = dto.Amount,
            CompetenceDate = dto.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            IssueDate = dto.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = dto.DueDate,
            PaidDate = dto.Status == "PAID" ? (dto.PaidDate ?? DateOnly.FromDateTime(DateTime.UtcNow)) : null,
            Status = dto.Status ?? "OPEN",
            Source = "manual",
            OriginType = "Manual",
            OriginId = null,
            PaidAmount = dto.Status == "PAID" ? dto.Amount : 0m,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _dbContext.FinancialPayables.Add(payable);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(payable);
    }

    [HttpPost("payables/{id:guid}/pay")]
    [RequirePermission(Permissions.Finance.PayablesSettle)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/payables/{id:guid}/pay")]
    [RequirePermission(Permissions.Finance.PayablesSettle)]
    [Authorize(Policy = "financeiro.pagar.baixar")]
    public async Task<IActionResult> PayPayable(
        [FromRoute] Guid id,
        [FromBody] PayPayableDto dto,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var payable = await _dbContext.FinancialPayables
            .Include(p => p.Payments)
            .Include(p => p.Reversals)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (payable == null) return NotFound(new { message = "Conta a pagar não encontrada" });

        // OCC Check
        if (!string.IsNullOrWhiteSpace(ifMatch) && int.TryParse(ifMatch.Replace("\"", ""), out var expectedVersion))
        {
            if (payable.Version != expectedVersion)
            {
                return StatusCode(409, new { message = "A conta a pagar foi alterada por outro usuário. Recarregue os dados.", currentVersion = payable.Version });
            }
        }

        var payAmount = dto.Amount > 0 ? dto.Amount : payable.RemainingAmount;
        var payment = new FinancialPayablePayment(
            tenantId,
            payable.BranchId,
            payable.Id,
            amount: payAmount,
            discountAmount: dto.DiscountAmount ?? 0m,
            interestAmount: dto.InterestAmount ?? 0m,
            penaltyAmount: dto.PenaltyAmount ?? 0m,
            paidAt: DateTimeOffset.UtcNow,
            paymentMethod: dto.PaymentMethod ?? "pix",
            userId: userId,
            cashAccountId: dto.CashAccountId,
            idempotencyKey: idempotencyKey,
            notes: dto.Notes
        );

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            payable.RegisterPayment(payment);
            payable.UpdatedBy = userId;

            // Integration with Active Cash Session if cash movement applies
            var cashSession = await _dbContext.CashSessions
                .FirstOrDefaultAsync(cs => cs.TenantId == tenantId && cs.BranchId == payable.BranchId && cs.Status == "open", cancellationToken);

            if (cashSession != null)
            {
                var isCash = (dto.PaymentMethod ?? "").Equals("dinheiro", StringComparison.OrdinalIgnoreCase);
                var cashMovement = new CashMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = payable.BranchId,
                    CashSessionId = cashSession.Id,
                    Amount = -payAmount,
                    Type = "out",
                    PaymentMethod = dto.PaymentMethod ?? "pix",
                    Description = $"Pagamento de conta a pagar {payable.PayableNumber}: {payable.Description}",
                    Category = isCash ? "cash" : "electronic",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _dbContext.CashMovements.Add(cashMovement);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(payable);
        }
        catch (InvalidOperationException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return StatusCode(500, new { message = "Erro interno ao registrar pagamento.", error = ex.Message });
        }
    }

    [HttpPost("payables/{id:guid}/reversals")]
    [RequirePermission(Permissions.Finance.PayablesReverse)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/payables/{id:guid}/reversals")]
    [RequirePermission(Permissions.Finance.PayablesReverse)]
    [Authorize(Policy = "financeiro.pagar.estornar")]
    public async Task<IActionResult> ReversePayablePayment(
        [FromRoute] Guid id,
        [FromBody] ReversePaymentDto dto,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            return BadRequest(new { message = "O motivo do estorno é obrigatório." });
        }

        var payable = await _dbContext.FinancialPayables
            .Include(p => p.Payments)
            .Include(p => p.Reversals)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (payable == null) return NotFound(new { message = "Conta a pagar não encontrada." });

        var latestPayment = payable.Payments.OrderByDescending(p => p.PaidAt).FirstOrDefault();
        if (latestPayment == null)
        {
            return BadRequest(new { message = "Não há pagamentos registrados para estornar." });
        }

        var reversal = new FinancialPayablePaymentReversal(
            tenantId,
            payable.BranchId,
            payable.Id,
            latestPayment.Id,
            revertedAmount: latestPayment.Amount,
            revertedAt: DateTimeOffset.UtcNow,
            userId: userId,
            reason: dto.Reason
        );

        using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            payable.RegisterReversal(reversal);
            payable.UpdatedBy = userId;

            // Reverse Cash Movement if open session exists
            var cashSession = await _dbContext.CashSessions
                .FirstOrDefaultAsync(cs => cs.TenantId == tenantId && cs.BranchId == payable.BranchId && cs.Status == "open", cancellationToken);

            if (cashSession != null)
            {
                var isCash = (latestPayment.PaymentMethod ?? "").Equals("dinheiro", StringComparison.OrdinalIgnoreCase);
                var cashMovement = new CashMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = payable.BranchId,
                    CashSessionId = cashSession.Id,
                    Amount = latestPayment.Amount,
                    Type = "in",
                    PaymentMethod = latestPayment.PaymentMethod,
                    Description = $"Estorno de pagamento de conta a pagar {payable.PayableNumber}: {dto.Reason}",
                    Category = isCash ? "cash" : "electronic",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _dbContext.CashMovements.Add(cashMovement);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(payable);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("payables/{id:guid}/cancel")]
    [RequirePermission(Permissions.Finance.PayablesReverse)]
    [HttpPost("/api/v1/branches/{branchId:guid}/financial/payables/{id:guid}/cancel")]
    [RequirePermission(Permissions.Finance.PayablesReverse)]
    [Authorize(Policy = "financeiro.pagar.cancelar")]
    public async Task<IActionResult> CancelPayable([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var payable = await _dbContext.FinancialPayables
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (payable == null) return NotFound(new { message = "Conta a pagar não encontrada" });

        if (payable.PaidAmount > 0)
        {
            return BadRequest(new { message = "Contas a pagar com baixas efetuadas não podem ser canceladas diretamente. Realize o estorno primeiro." });
        }

        payable.Status = "CANCELED";
        payable.Version++;
        payable.UpdatedAt = DateTimeOffset.UtcNow;
        payable.UpdatedBy = userId;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { success = true, message = "Conta a pagar cancelada com sucesso." });
    }

    #endregion

    #region Suppliers (Fornecedores)

    [HttpGet("suppliers")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> ListSuppliers(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

        var dbQuery = _dbContext.Suppliers
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(query))
        {
            dbQuery = dbQuery.Where(s => s.Name.Contains(query) || (s.Document != null && s.Document.Contains(query)));
        }

        var total = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery
            .OrderBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new { items, page, pageSize, total });
    }

    [HttpPost("suppliers")]
    [RequirePermission(Permissions.Finance.PayablesCreate)]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        string? phone = dto.Phone;
        string? email = dto.Email;
        if (!string.IsNullOrEmpty(dto.Contact) && string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(email))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(dto.Contact);
                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("phone", out var pProp))
                        phone = pProp.GetString();
                    if (doc.RootElement.TryGetProperty("email", out var eProp))
                        email = eProp.GetString();
                }
            }
            catch
            {
                phone = dto.Contact;
            }
        }

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = dto.Name,
            Document = dto.Document,
            Phone = phone,
            Email = email,
            ContactName = dto.ContactName,
            SupplierType = dto.SupplierType,
            StateRegistration = dto.StateRegistration,
            Address = dto.Address,
            Tags = dto.Tags,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _dbContext.Suppliers.Add(supplier);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(supplier);
    }

    [HttpPut("suppliers/{id:guid}")]
    [RequirePermission(Permissions.Finance.PayablesCreate)]
    public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] CreateSupplierDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var supplier = await _dbContext.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);

        if (supplier == null) return NotFound(new { message = "Fornecedor não encontrado" });

        string? phone = dto.Phone;
        string? email = dto.Email;
        if (!string.IsNullOrEmpty(dto.Contact) && string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(email))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(dto.Contact);
                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("phone", out var pProp))
                        phone = pProp.GetString();
                    if (doc.RootElement.TryGetProperty("email", out var eProp))
                        email = eProp.GetString();
                }
            }
            catch
            {
                phone = dto.Contact;
            }
        }

        supplier.Name = dto.Name;
        supplier.Document = dto.Document;
        supplier.Phone = phone;
        supplier.Email = email;
        supplier.ContactName = dto.ContactName;
        supplier.SupplierType = dto.SupplierType;
        supplier.StateRegistration = dto.StateRegistration;
        supplier.Address = dto.Address;
        supplier.Tags = dto.Tags;
        supplier.Notes = dto.Notes;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = userId;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(supplier);
    }

    [HttpDelete("suppliers/{id:guid}")]
    [RequirePermission(Permissions.Finance.PayablesCreate)]
    public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var supplier = await _dbContext.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);

        if (supplier == null) return NotFound(new { message = "Fornecedor não encontrado" });

        supplier.DeletedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = userId;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { success = true, message = "Fornecedor excluído com sucesso" });
    }

    #endregion

    #region Cash Flow & Dashboard KPIs

    [HttpGet("cash-flow/consolidated")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/cash-flow/consolidated")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    [Authorize(Policy = "financeiro.fluxo_caixa.visualizar")]
    public async Task<IActionResult> GetCashFlowConsolidated(
        [FromRoute] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] Guid? accountId,
        [FromQuery] string? category,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var targetBranchId = branchId ?? Guid.Empty;
        var start = startDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-15));
        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15));

        var filter = new OticaSaas.Application.Services.Financial.CashFlowFilter(
            TenantId: tenantId,
            BranchId: targetBranchId,
            StartDate: start,
            EndDate: end,
            AccountId: accountId,
            Category: category
        );

        var service = new OticaSaas.Application.Services.Financial.CashFlowConsolidatedService(_dbContext);
        var result = await service.GetConsolidatedAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("cash-flow/movements")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    [HttpGet("/api/v1/branches/{branchId:guid}/financial/cash-flow/movements")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    [Authorize(Policy = "financeiro.fluxo_caixa.visualizar")]
    public async Task<IActionResult> GetCashFlowMovements(
        [FromRoute] Guid? branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] string? category,
        [FromQuery] string? movementType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var targetBranchId = branchId ?? Guid.Empty;
        var start = startDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-15));
        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15));

        var filter = new OticaSaas.Application.Services.Financial.CashFlowFilter(
            TenantId: tenantId,
            BranchId: targetBranchId,
            StartDate: start,
            EndDate: end,
            Category: category,
            MovementType: movementType,
            Page: page,
            PageSize: pageSize
        );

        var service = new OticaSaas.Application.Services.Financial.CashFlowConsolidatedService(_dbContext);
        var result = await service.GetMovementsAsync(filter, cancellationToken);
        return Ok(result);
    }

    [HttpGet("cash-flow")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetCashFlow(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var start = startDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));

        // Actual inflows and outflows from CashMovement
        var startDateTime = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var endDateTime = new DateTimeOffset(end.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        var actualMovements = await _dbContext.CashMovements
            .AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.CreatedAt >= startDateTime && m.CreatedAt <= endDateTime)
            .ToListAsync(cancellationToken);

        // Group actuals by date
        var actualInflows = actualMovements
            .Where(m => m.Type == "in")
            .GroupBy(m => DateOnly.FromDateTime(m.CreatedAt.DateTime))
            .ToDictionary(g => g.Key, g => g.Sum(m => m.Amount));

        var actualOutflows = actualMovements
            .Where(m => m.Type == "out")
            .GroupBy(m => DateOnly.FromDateTime(m.CreatedAt.DateTime))
            .ToDictionary(g => g.Key, g => g.Sum(m => m.Amount));

        // Forecasted inflows (FinancialReceivable open)
        var forecastedReceivables = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null && r.Status == "open" && r.DueDate >= start && r.DueDate <= end)
            .GroupBy(r => r.DueDate)
            .Select(g => new { Date = g.Key, Amount = g.Sum(r => r.Amount) })
            .ToDictionaryAsync(x => x.Date, x => x.Amount, cancellationToken);

        // Forecasted outflows (FinancialPayable open)
        var forecastedPayables = await _dbContext.FinancialPayables
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null && p.Status == "open" && p.DueDate >= start && p.DueDate <= end)
            .GroupBy(p => p.DueDate)
            .Select(g => new { Date = g.Key, Amount = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.Date, x => x.Amount, cancellationToken);

        // Build list of dates in the range
        var resultList = new List<object>();
        var currentDate = start;
        while (currentDate <= end)
        {
            var inActual = actualInflows.GetValueOrDefault(currentDate, 0m);
            var outActual = actualOutflows.GetValueOrDefault(currentDate, 0m);
            var inForecast = forecastedReceivables.GetValueOrDefault(currentDate, 0m);
            var outForecast = forecastedPayables.GetValueOrDefault(currentDate, 0m);

            resultList.Add(new
            {
                date = currentDate.ToString("yyyy-MM-dd"),
                actualInflow = inActual,
                actualOutflow = outActual,
                forecastedInflow = inForecast,
                forecastedOutflow = outForecast,
                netActual = inActual - outActual,
                netForecast = inForecast - outForecast
            });

            currentDate = currentDate.AddDays(1);
        }

        return Ok(resultList);
    }

    [HttpGet("dashboard/kpis")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> GetDashboardKpis(CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var firstDayOfMonth = new DateOnly(today.Year, today.Month, 1);

        // Recebido hoje (FinancialReceivables paid today or CashMovements in today)
        var todayInflow = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null && r.Status == "paid" && r.PaidDate == today)
            .SumAsync(r => r.Amount, cancellationToken);

        // A receber hoje
        var todayForecastInflow = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null && r.Status == "open" && r.DueDate == today)
            .SumAsync(r => r.Amount, cancellationToken);

        // Vencidos (Inadimplência base)
        var overdueInflow = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null && r.Status == "open" && r.DueDate < today)
            .SumAsync(r => r.Amount, cancellationToken);

        // A vencer
        var upcomingForecastInflow = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null && r.Status == "open" && r.DueDate > today)
            .SumAsync(r => r.Amount, cancellationToken);

        // Contas pagas no mês
        var monthPaidOutflow = await _dbContext.FinancialPayables
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null && p.Status == "paid" && p.PaidDate >= firstDayOfMonth && p.PaidDate <= today)
            .SumAsync(p => p.Amount, cancellationToken);

        // Contas em aberto no mês
        var monthOpenOutflow = await _dbContext.FinancialPayables
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null && p.Status == "open" && p.DueDate >= firstDayOfMonth && p.DueDate <= today)
            .SumAsync(p => p.Amount, cancellationToken);

        // Saldo Caixa de caixas abertos
        var activeSessions = await _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Movements)
            .Where(cs => cs.TenantId == tenantId && cs.Status == "open")
            .ToListAsync(cancellationToken);

        var activeCashSessionBalance = 0m;
        foreach (var cs in activeSessions)
        {
            var netMovements = cs.Movements.Where(m => m.Type == "in").Sum(m => m.Amount) - cs.Movements.Where(m => m.Type == "out").Sum(m => m.Amount);
            activeCashSessionBalance += cs.OpeningAmount + netMovements;
        }

        // Inadimplência calculation
        var totalReceivables = await _dbContext.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null)
            .SumAsync(r => r.Amount, cancellationToken);

        var delinquencyRate = totalReceivables > 0m ? (overdueInflow / totalReceivables) : 0m;

        return Ok(new
        {
            receivedToday = todayInflow,
            toReceiveToday = todayForecastInflow,
            overdueAmount = overdueInflow,
            upcomingAmount = upcomingForecastInflow,
            paidMonth = monthPaidOutflow,
            openMonth = monthOpenOutflow,
            activeCashSessionBalance,
            delinquencyRate
        });
    }

    #endregion
}

#region DTOs

public record CreateReceivableDto(
    Guid BranchId,
    Guid? CustomerId,
    string Description,
    decimal Amount,
    DateOnly DueDate,
    string? Status,
    DateOnly? IssueDate,
    DateOnly? PaidDate,
    string? PaymentMethod,
    int? InstallmentNumber,
    int? TotalInstallments
);

public record UpdateReceivableDto(
    Guid? CustomerId,
    string Description,
    decimal Amount,
    DateOnly DueDate,
    string? PaymentMethod,
    int? InstallmentNumber,
    int? TotalInstallments
);

public record PayReceivableDto(
    decimal Amount,
    decimal? DiscountAmount,
    decimal? InterestAmount,
    decimal? PenaltyAmount,
    DateOnly? PaidDate,
    string? PaymentMethod,
    string? Notes
);

public record CreatePayableDto(
    Guid BranchId,
    Guid? SupplierId,
    string Description,
    decimal Amount,
    DateOnly DueDate,
    string? Status,
    DateOnly? IssueDate,
    DateOnly? PaidDate
);

public record UpdatePayableDto(
    Guid? SupplierId,
    string Description,
    decimal Amount,
    DateOnly DueDate
);

public record PayPayableDto(
    decimal Amount,
    decimal? DiscountAmount,
    decimal? InterestAmount,
    decimal? PenaltyAmount,
    DateOnly? PaidDate,
    string? PaymentMethod,
    Guid? CashAccountId,
    string? Notes
);

public record CreateSupplierDto(
    string Name,
    string? Document,
    string? Contact,
    string? Address,
    string[]? Tags,
    string? Notes,
    string? Phone = null,
    string? Email = null,
    string? ContactName = null,
    string? SupplierType = null,
    string? StateRegistration = null
);

public record PayBatchDto(
    Guid BranchId,
    Guid CustomerId,
    decimal AmountPaid,
    string PaymentMethod,
    Guid CashSessionId,
    Guid[] SelectedReceivableIds,
    string AllocationMode,
    decimal DiscountAmount,
    decimal InterestAmount,
    string? Notes
);

public record ReversePaymentDto(
    string Reason,
    Guid? AuthorizedById
);

#endregion
