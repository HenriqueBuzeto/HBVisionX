using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Application.DTOs.Purchases;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/purchase-orders")]
public sealed class PurchaseOrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPurchaseOrderNumberGenerator _numberGenerator;
    private readonly IPurchaseOrderApprovalService _approvalService;
    private readonly IPurchaseOrderSnapshotHasher _hasher;
    private readonly IIdempotencyService _idempotency;

    public PurchaseOrdersController(
        AppDbContext db,
        IPurchaseOrderNumberGenerator numberGenerator,
        IPurchaseOrderApprovalService approvalService,
        IPurchaseOrderSnapshotHasher hasher,
        IIdempotencyService idempotency)
    {
        _db = db;
        _numberGenerator = numberGenerator;
        _approvalService = approvalService;
        _hasher = hasher;
        _idempotency = idempotency;
    }

    private string ComputeSha256Hash(object obj)
    {
        var json = JsonSerializer.Serialize(obj);
        var bytes = Encoding.UTF8.GetBytes(json);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    [HttpGet("kpis")]
    [RequirePermission(Permissions.Purchases.View)]
    public async Task<IActionResult> GetKpis(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        
        var orders = await _db.PurchaseOrders
            .Where(o => o.TenantId == tenantId && o.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var kpis = new
        {
            TotalDraft = orders.Count(o => o.Status == PurchaseOrderStatus.Draft),
            TotalPendingApproval = orders.Count(o => o.Status == PurchaseOrderStatus.PendingApproval),
            TotalApproved = orders.Count(o => o.Status == PurchaseOrderStatus.Approved),
            TotalSent = orders.Count(o => o.Status == PurchaseOrderStatus.SentToSupplier),
            TotalAmountDraft = orders.Where(o => o.Status == PurchaseOrderStatus.Draft).Sum(o => o.TotalAmount),
            TotalAmountPending = orders.Where(o => o.Status == PurchaseOrderStatus.PendingApproval).Sum(o => o.TotalAmount),
            TotalAmountApproved = orders.Where(o => o.Status == PurchaseOrderStatus.Approved).Sum(o => o.TotalAmount)
        };

        return Ok(kpis);
    }

    [HttpGet]
    [RequirePermission(Permissions.Purchases.View)]
    public async Task<IActionResult> GetPurchaseOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null,
        [FromQuery] string? searchQuery = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _db.PurchaseOrders
            .Include(o => o.Supplier)
            .Where(o => o.TenantId == tenantId && o.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(o => o.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PurchaseOrderStatus>(status, true, out var orderStatus))
        {
            query = query.Where(o => o.Status == orderStatus);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            query = query.Where(o => o.OrderNumber.Contains(searchQuery) || (o.Supplier != null && o.Supplier.Name.Contains(searchQuery)));
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.IssuedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new PurchaseOrderDto(
                o.Id,
                o.BranchId,
                o.SupplierId,
                o.Supplier != null ? o.Supplier.Name : string.Empty,
                o.OrderNumber,
                o.Version,
                o.Status.ToString(),
                o.OrderType,
                o.Priority,
                o.IssuedAt,
                o.EstimatedDeliveryDate,
                o.BuyerId,
                string.Empty,
                o.CostCenterId,
                o.PaymentCondition,
                o.ExternalReference,
                o.SubtotalAmount,
                o.ItemsDiscountAmount,
                o.GeneralDiscountAmount,
                o.FreightAmount,
                o.InsuranceAmount,
                o.OtherExpensesAmount,
                o.EstimatedTaxesAmount,
                o.TotalAmount,
                o.InternalNotes,
                o.SupplierNotes,
                o.RejectionReason,
                o.CancellationReason,
                o.CorrectionNotes,
                o.OrderSnapshotHash,
                o.ApprovalCycleId,
                new List<PurchaseOrderItemDto>()
            ))
            .ToListAsync(cancellationToken);

        return Ok(new { items, totalItems, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Purchases.View)]
    public async Task<IActionResult> GetPurchaseOrder(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var order = await _db.PurchaseOrders
            .Include(o => o.Supplier)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        var dto = new PurchaseOrderDto(
            order.Id,
            order.BranchId,
            order.SupplierId,
            order.Supplier != null ? order.Supplier.Name : string.Empty,
            order.OrderNumber,
            order.Version,
            order.Status.ToString(),
            order.OrderType,
            order.Priority,
            order.IssuedAt,
            order.EstimatedDeliveryDate,
            order.BuyerId,
            string.Empty,
            order.CostCenterId,
            order.PaymentCondition,
            order.ExternalReference,
            order.SubtotalAmount,
            order.ItemsDiscountAmount,
            order.GeneralDiscountAmount,
            order.FreightAmount,
            order.InsuranceAmount,
            order.OtherExpensesAmount,
            order.EstimatedTaxesAmount,
            order.TotalAmount,
            order.InternalNotes,
            order.SupplierNotes,
            order.RejectionReason,
            order.CancellationReason,
            order.CorrectionNotes,
            order.OrderSnapshotHash,
            order.ApprovalCycleId,
            order.Items.Select(i => new PurchaseOrderItemDto(
                i.Id,
                i.ProductId,
                string.Empty,
                i.ProductVariantId,
                i.SupplierProductCode,
                i.UnitOfMeasure,
                i.Description,
                i.QuantityOrdered,
                i.QuantityReceived,
                i.QuantityCanceled,
                i.UnitCost,
                i.DiscountAmount,
                i.AdditionalAmount,
                i.TotalCost,
                i.ItemNotes
            )).ToList()
        );

        return Ok(dto);
    }

    [HttpPost]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> CreatePurchaseOrder([FromBody] CreatePurchaseOrderDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var branchId = dto.BranchId;

        // Idempotência
        Request.Headers.TryGetValue("X-Idempotency-Key", out var idempotencyKeyValues);
        var idempotencyKey = idempotencyKeyValues.FirstOrDefault();
        var route = "/api/purchase-orders [POST]";
        var requestHash = ComputeSha256Hash(dto);

        if (!string.IsNullOrEmpty(idempotencyKey))
        {
            var (isProcessed, statusCode, payload, status) = await _idempotency.TryGetExistingResponseAsync(
                tenantId, branchId, route, idempotencyKey, requestHash, cancellationToken);

            if (isProcessed)
            {
                return StatusCode(statusCode ?? 200, JsonSerializer.Deserialize<object>(payload ?? "{}"));
            }

            if (status == "processing")
            {
                return StatusCode(409, new { message = "Operação paralela em processamento. Aguarde." });
            }

            if (status == "conflict")
            {
                return StatusCode(409, new { message = "Conflito: Chave utilizada com payload diferente." });
            }

            var begin = await _idempotency.BeginProcessingAsync(
                tenantId, branchId, userId, route, idempotencyKey, requestHash, cancellationToken);
            if (!begin)
            {
                return StatusCode(409, new { message = "Conflito de concorrência no registro de idempotência." });
            }
        }

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var orderNumber = await _numberGenerator.GenerateNumberAsync(tenantId, branchId, DateTime.UtcNow.Year, cancellationToken);

            var order = new PurchaseOrder
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = dto.SupplierId,
                OrderNumber = orderNumber,
                Status = PurchaseOrderStatus.Draft,
                OrderType = dto.OrderType,
                Priority = dto.Priority,
                IssuedAt = DateTimeOffset.UtcNow,
                EstimatedDeliveryDate = dto.EstimatedDeliveryDate,
                BuyerId = userId,
                CostCenterId = dto.CostCenterId,
                PaymentCondition = dto.PaymentCondition,
                ExternalReference = dto.ExternalReference,
                GeneralDiscountAmount = dto.GeneralDiscountAmount,
                FreightAmount = dto.FreightAmount,
                InsuranceAmount = dto.InsuranceAmount,
                OtherExpensesAmount = dto.OtherExpensesAmount,
                EstimatedTaxesAmount = dto.EstimatedTaxesAmount,
                InternalNotes = dto.InternalNotes,
                SupplierNotes = dto.SupplierNotes,
                Version = 1
            };

            _db.PurchaseOrders.Add(order);

            foreach (var itemDto in dto.Items)
            {
                var item = new PurchaseOrderItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PurchaseOrderId = order.Id,
                    ProductId = itemDto.ProductId,
                    ProductVariantId = itemDto.ProductVariantId,
                    SupplierProductCode = itemDto.SupplierProductCode,
                    UnitOfMeasure = itemDto.UnitOfMeasure,
                    Description = itemDto.Description,
                    QuantityOrdered = itemDto.QuantityOrdered,
                    QuantityReceived = 0,
                    QuantityCanceled = 0,
                    UnitCost = itemDto.UnitCost,
                    DiscountAmount = itemDto.DiscountAmount,
                    AdditionalAmount = itemDto.AdditionalAmount,
                    TotalCost = (itemDto.QuantityOrdered * itemDto.UnitCost) - itemDto.DiscountAmount + itemDto.AdditionalAmount,
                    ItemNotes = itemDto.ItemNotes
                };
                _db.PurchaseOrderItems.Add(item);
            }

            order.RecalculateTotals();

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            var responseObj = new { order.Id, order.OrderNumber, order.Status, order.TotalAmount };

            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                await _idempotency.SaveResponseAsync(tenantId, branchId, route, idempotencyKey, 201, JsonSerializer.Serialize(responseObj), cancellationToken);
            }

            return CreatedAtAction(nameof(GetPurchaseOrder), new { id = order.Id }, responseObj);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                await _idempotency.MarkFailedAsync(tenantId, branchId, route, idempotencyKey, ex.Message, cancellationToken);
            }
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> UpdatePurchaseOrder(Guid id, [FromBody] UpdatePurchaseOrderDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var order = await _db.PurchaseOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

            if (order == null) return NotFound();

            // Concorrência Otimista
            _db.Entry(order).Property(x => x.Version).OriginalValue = dto.Version;

            if (order.Status != PurchaseOrderStatus.Draft && order.Status != PurchaseOrderStatus.ReturnedForCorrection)
            {
                return BadRequest(new { message = "Apenas rascunhos ou pedidos devolvidos para correção podem ser editados." });
            }

            order.EstimatedDeliveryDate = dto.EstimatedDeliveryDate;
            order.CostCenterId = dto.CostCenterId;
            order.PaymentCondition = dto.PaymentCondition;
            order.ExternalReference = dto.ExternalReference;
            order.GeneralDiscountAmount = dto.GeneralDiscountAmount;
            order.FreightAmount = dto.FreightAmount;
            order.InsuranceAmount = dto.InsuranceAmount;
            order.OtherExpensesAmount = dto.OtherExpensesAmount;
            order.EstimatedTaxesAmount = dto.EstimatedTaxesAmount;
            order.InternalNotes = dto.InternalNotes;
            order.SupplierNotes = dto.SupplierNotes;

            // Remove itens deletados
            foreach (var rId in dto.RemovedItemIds)
            {
                var existingItem = order.Items.FirstOrDefault(i => i.Id == rId);
                if (existingItem != null)
                {
                    _db.PurchaseOrderItems.Remove(existingItem);
                }
            }

            // Atualiza ou insere itens
            foreach (var itemDto in dto.Items)
            {
                if (itemDto.Id.HasValue)
                {
                    var existingItem = order.Items.FirstOrDefault(i => i.Id == itemDto.Id.Value);
                    if (existingItem != null)
                    {
                        existingItem.ProductId = itemDto.ProductId;
                        existingItem.ProductVariantId = itemDto.ProductVariantId;
                        existingItem.SupplierProductCode = itemDto.SupplierProductCode;
                        existingItem.UnitOfMeasure = itemDto.UnitOfMeasure;
                        existingItem.Description = itemDto.Description;
                        existingItem.QuantityOrdered = itemDto.QuantityOrdered;
                        existingItem.UnitCost = itemDto.UnitCost;
                        existingItem.DiscountAmount = itemDto.DiscountAmount;
                        existingItem.AdditionalAmount = itemDto.AdditionalAmount;
                        existingItem.TotalCost = (itemDto.QuantityOrdered * itemDto.UnitCost) - itemDto.DiscountAmount + itemDto.AdditionalAmount;
                        existingItem.ItemNotes = itemDto.ItemNotes;
                    }
                }
                else
                {
                    var newItem = new PurchaseOrderItem
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        PurchaseOrderId = order.Id,
                        ProductId = itemDto.ProductId,
                        ProductVariantId = itemDto.ProductVariantId,
                        SupplierProductCode = itemDto.SupplierProductCode,
                        UnitOfMeasure = itemDto.UnitOfMeasure,
                        Description = itemDto.Description,
                        QuantityOrdered = itemDto.QuantityOrdered,
                        UnitCost = itemDto.UnitCost,
                        DiscountAmount = itemDto.DiscountAmount,
                        AdditionalAmount = itemDto.AdditionalAmount,
                        TotalCost = (itemDto.QuantityOrdered * itemDto.UnitCost) - itemDto.DiscountAmount + itemDto.AdditionalAmount,
                        ItemNotes = itemDto.ItemNotes
                    };
                    _db.PurchaseOrderItems.Add(newItem);
                }
            }

            order.RecalculateTotals();
            order.Version++; // Incrementa versão de concorrência

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            return Ok(new { order.Id, order.Version, order.TotalAmount });
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return StatusCode(409, new { message = "Conflito de concorrência: O pedido foi alterado por outro usuário." });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/submit")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken)
    {
        var userId = TenantUserResolver.GetUserId(User);
        await _approvalService.SubmitForApprovalAsync(id, userId, cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(Permissions.Purchases.Approve)]
    public async Task<IActionResult> Approve(Guid id, [FromBody] string? Reason, CancellationToken cancellationToken)
    {
        var userId = TenantUserResolver.GetUserId(User);
        await _approvalService.ApproveAsync(id, userId, Reason, cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] string Reason, CancellationToken cancellationToken)
    {
        var userId = TenantUserResolver.GetUserId(User);
        await _approvalService.RejectAsync(id, userId, Reason, cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/return-for-correction")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> ReturnForCorrection(Guid id, [FromBody] string Reason, CancellationToken cancellationToken)
    {
        var userId = TenantUserResolver.GetUserId(User);
        await _approvalService.ReturnForCorrectionAsync(id, userId, Reason, cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(Permissions.Purchases.Cancel)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] string Reason, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var order = await _db.PurchaseOrders
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        order.Cancel(userId, Reason);
        order.Version++;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/send-to-supplier")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> SendToSupplier(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var order = await _db.PurchaseOrders
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        order.SendToSupplier(userId);
        order.Version++;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/confirm-supplier")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> ConfirmSupplier(Guid id, [FromBody] ConfirmSupplierDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var order = await _db.PurchaseOrders
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        _db.Entry(order).Property(x => x.Version).OriginalValue = dto.Version;

        order.ConfirmSupplier(userId, dto.ConfirmedDeliveryDate, dto.SupplierContact, dto.ExternalReference, dto.Notes);
        order.Version++;

        await _db.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("{id:guid}/duplicate")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> Duplicate(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var order = await _db.PurchaseOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        var duplicatedOrder = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = order.BranchId,
            SupplierId = order.SupplierId,
            OrderNumber = await _numberGenerator.GenerateNumberAsync(tenantId, order.BranchId, DateTime.UtcNow.Year, cancellationToken),
            Status = PurchaseOrderStatus.Draft,
            OrderType = order.OrderType,
            Priority = order.Priority,
            IssuedAt = DateTimeOffset.UtcNow,
            BuyerId = userId,
            CostCenterId = order.CostCenterId,
            PaymentCondition = order.PaymentCondition,
            ExternalReference = order.ExternalReference,
            GeneralDiscountAmount = order.GeneralDiscountAmount,
            FreightAmount = order.FreightAmount,
            InsuranceAmount = order.InsuranceAmount,
            OtherExpensesAmount = order.OtherExpensesAmount,
            EstimatedTaxesAmount = order.EstimatedTaxesAmount,
            InternalNotes = order.InternalNotes,
            SupplierNotes = order.SupplierNotes,
            Version = 1
        };

        _db.PurchaseOrders.Add(duplicatedOrder);

        foreach (var item in order.Items)
        {
            var duplicatedItem = new PurchaseOrderItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseOrderId = duplicatedOrder.Id,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                SupplierProductCode = item.SupplierProductCode,
                UnitOfMeasure = item.UnitOfMeasure,
                Description = item.Description,
                QuantityOrdered = item.QuantityOrdered,
                QuantityReceived = 0,
                QuantityCanceled = 0,
                UnitCost = item.UnitCost,
                DiscountAmount = item.DiscountAmount,
                AdditionalAmount = item.AdditionalAmount,
                TotalCost = (item.QuantityOrdered * item.UnitCost) - item.DiscountAmount + item.AdditionalAmount,
                ItemNotes = item.ItemNotes
            };
            _db.PurchaseOrderItems.Add(duplicatedItem);
        }

        duplicatedOrder.RecalculateTotals();
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { duplicatedOrder.Id, duplicatedOrder.OrderNumber });
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Purchases.Create)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var order = await _db.PurchaseOrders
            .FirstOrDefaultAsync(o => o.Id == id && o.TenantId == tenantId && o.DeletedAt == null, cancellationToken);

        if (order == null) return NotFound();

        if (order.Status != PurchaseOrderStatus.Draft)
        {
            return BadRequest(new { message = "Apenas rascunhos podem ser excluídos." });
        }

        order.DeletedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/pdf")]
    [RequirePermission(Permissions.Purchases.View)]
    public IActionResult GetPdf(Guid id)
    {
        // Retorna um documento PDF simulado (ou texto formatado) para fins de conferência
        var pdfContent = $"PEDIDO DE COMPRA - OTICA SAAS\nId: {id}\nGerado em: {DateTimeOffset.UtcNow}";
        return File(Encoding.UTF8.GetBytes(pdfContent), "application/pdf", $"Pedido-{id}.pdf");
    }
}
