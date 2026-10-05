using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/work-orders")]
public sealed class WorkOrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;
    private readonly CrmService _crmService;

    public WorkOrdersController(AppDbContext db, AuditLogService audit, CrmService crmService)
    {
        _db = db;
        _audit = audit;
        _crmService = crmService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateWorkOrder([FromBody] CreateWorkOrderDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var workOrder = new OpticalWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = dto.SaleId,
            PrescriptionId = dto.PrescriptionId,
            CustomerId = dto.CustomerId,
            Status = "draft",
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.OpticalWorkOrders.Add(workOrder);

        if (dto.Items != null && dto.Items.Count > 0)
        {
            foreach (var itemDto in dto.Items)
            {
                var item = new OpticalWorkOrderItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    OpticalWorkOrderId = workOrder.Id,
                    ProductId = itemDto.ProductId,
                    Description = itemDto.Description,
                    Quantity = itemDto.Quantity,
                    UnitPrice = itemDto.UnitPrice,
                    ItemType = itemDto.ItemType,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.OpticalWorkOrderItems.Add(item);
            }
        }

        // Rule 7: Status history automatic log: previous = null, new = draft
        var history = new OpticalWorkOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            PreviousStatus = null,
            NewStatus = "draft",
            ChangedBy = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = "Abertura inicial da OS",
            Notes = "Status inicial configurado como draft na abertura"
        };
        _db.OpticalWorkOrderStatusHistories.Add(history);

        // Timeline entry
        var timeline = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            EventType = "status_changed",
            PreviousStatus = null,
            NewStatus = "draft",
            Description = "OS criada em rascunho",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.OpticalWorkOrderTimelines.Add(timeline);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "work_order.created", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
            after: new { workOrder.Id, workOrder.CustomerId, workOrder.Status }, cancellationToken: cancellationToken);

        return Ok(workOrder);
    }

    [HttpGet]
    public async Task<IActionResult> GetWorkOrders(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var workOrders = await _db.OpticalWorkOrders
            .Include(w => w.Items)
            .Where(w => w.TenantId == tenantId && w.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(workOrders);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetWorkOrder(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var workOrder = await _db.OpticalWorkOrders
            .Include(w => w.Items)
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId && w.DeletedAt == null, cancellationToken);
        if (workOrder == null) return NotFound();
        return Ok(workOrder);
    }

    [HttpPost("{id:guid}/transition")]
    public async Task<IActionResult> TransitionWorkOrder(Guid id, [FromBody] TransitionWorkOrderDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var workOrder = await _db.OpticalWorkOrders
            .Include(w => w.Items)
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId && w.DeletedAt == null, cancellationToken);

        if (workOrder == null) return NotFound();

        // Cancel after assembled is blocked in this sprint
        if (dto.NewStatus == "cancelled" && 
            (workOrder.Status == "assembled" || workOrder.Status == "quality_check" || workOrder.Status == "ready_for_delivery" || workOrder.Status == "delivered"))
        {
            return BadRequest(new { error = "Não é permitido cancelar uma ordem de serviço que já foi montada." });
        }

        if (!workOrder.CanTransitionTo(dto.NewStatus))
        {
            return BadRequest(new { error = $"Transição inválida de {workOrder.Status} para {dto.NewStatus}." });
        }

        var previousStatus = workOrder.Status;

        // SLA and Stock logic transitions
        if (dto.NewStatus == "sent_to_lab")
        {
            if (!dto.LaboratoryId.HasValue || !dto.PromisedDate.HasValue)
            {
                return BadRequest(new { error = "LaboratoryId e PromisedDate são obrigatórios para envio ao laboratório." });
            }

            var lab = await _db.Laboratories.FirstOrDefaultAsync(l => l.Id == dto.LaboratoryId.Value && l.TenantId == tenantId && l.DeletedAt == null, cancellationToken);
            if (lab == null) return BadRequest(new { error = "Laboratório não encontrado ou inativo." });
            if (lab.BranchId != Guid.Empty && lab.BranchId != dto.BranchId)
            {
                return BadRequest(new { error = "Laboratório não pertence a esta filial." });
            }

            // Reserve stock - blocks if available stock is insufficient
            foreach (var item in workOrder.Items.Where(i => i.ProductId.HasValue))
            {
                var balance = await _db.StockBalances
                    .FirstOrDefaultAsync(sb => sb.TenantId == tenantId && sb.BranchId == dto.BranchId && sb.ProductId == item.ProductId.Value, cancellationToken);
                
                decimal available = balance != null ? (balance.PhysicalQuantity - balance.ReservedQuantity) : 0;
                if (available < item.Quantity)
                {
                    return BadRequest(new { error = "Estoque insuficiente para reservar componentes da OS." });
                }

                if (balance == null)
                {
                    balance = new StockBalance
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = dto.BranchId,
                        ProductId = item.ProductId.Value,
                        PhysicalQuantity = 0,
                        ReservedQuantity = item.Quantity,
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = userId
                    };
                    _db.StockBalances.Add(balance);
                }
                else
                {
                    balance.ReservedQuantity += item.Quantity;
                    balance.UpdatedAt = DateTimeOffset.UtcNow;
                    balance.UpdatedBy = userId;
                }

                // Create StockMovement for reservation
                var reservationMovement = new StockMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = dto.BranchId,
                    ProductId = item.ProductId.Value,
                    PhysicalDelta = 0,
                    PhysicalBefore = balance.PhysicalQuantity,
                    PhysicalAfter = balance.PhysicalQuantity,
                    MovementType = "reservation",
                    ReferenceType = "OpticalWorkOrder",
                    ReferenceId = workOrder.Id,
                    Reason = dto.Reason ?? "Reserva para envio ao laboratório",
                    UserId = userId,
                    Status = "posted",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.StockMovements.Add(reservationMovement);
            }

            workOrder.SentToLabAt = DateTimeOffset.UtcNow;
            workOrder.LaboratoryId = dto.LaboratoryId;
            workOrder.PromisedDate = dto.PromisedDate;
            workOrder.ExpectedDeliveryDate = workOrder.SentToLabAt.Value.Date.AddDays(lab.DefaultDeadlineDays);
        }
        else if (dto.NewStatus == "received_from_lab")
        {
            workOrder.ReceivedFromLabAt = DateTimeOffset.UtcNow;
        }
        else if (dto.NewStatus == "assembled")
        {
            // Idempotency: Block if already assembled
            if (workOrder.AssembledProductId.HasValue)
            {
                return BadRequest(new { error = "Ordem de serviço já montada." });
            }

            // Check if ReservedQuantity is sufficient
            foreach (var item in workOrder.Items.Where(i => i.ProductId.HasValue))
            {
                var balance = await _db.StockBalances
                    .FirstOrDefaultAsync(sb => sb.TenantId == tenantId && sb.BranchId == dto.BranchId && sb.ProductId == item.ProductId.Value, cancellationToken);
                
                if (balance == null || balance.ReservedQuantity < item.Quantity)
                {
                    return BadRequest(new { error = "Quantidade reservada insuficiente para montagem." });
                }
            }

            // Consume components
            foreach (var item in workOrder.Items.Where(i => i.ProductId.HasValue))
            {
                var balance = await _db.StockBalances
                    .FirstOrDefaultAsync(sb => sb.TenantId == tenantId && sb.BranchId == dto.BranchId && sb.ProductId == item.ProductId.Value, cancellationToken);

                decimal qtyBefore = balance!.PhysicalQuantity;
                balance.PhysicalQuantity -= item.Quantity;
                balance.ReservedQuantity -= item.Quantity;
                balance.UpdatedAt = DateTimeOffset.UtcNow;
                balance.UpdatedBy = userId;

                // Create StockMovement: assembly_consumption
                var consumptionMovement = new StockMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = dto.BranchId,
                    ProductId = item.ProductId.Value,
                    PhysicalDelta = -item.Quantity,
                    PhysicalBefore = qtyBefore,
                    PhysicalAfter = balance.PhysicalQuantity,
                    MovementType = "assembly_consumption",
                    ReferenceType = "OpticalWorkOrder",
                    ReferenceId = workOrder.Id,
                    Reason = dto.Reason ?? "Consumo de componentes para montagem",
                    UserId = userId,
                    Status = "posted",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.StockMovements.Add(consumptionMovement);
            }

            // Create unique finished product
            var sku = $"OS-{workOrder.Id.ToString()[..8].ToUpper()}-MONTADO";
            var finishedProduct = await _db.Products
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Sku == sku, cancellationToken);
            if (finishedProduct == null)
            {
                finishedProduct = new Product
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Sku = sku,
                    Name = $"Óculos Montado - OS {workOrder.Id.ToString()[..8].ToUpper()}",
                    ProductType = "assembled_glasses",
                    Status = "active",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.Products.Add(finishedProduct);
            }

            // Increment physical balance of the finished product
            var finishedBalance = await _db.StockBalances
                .FirstOrDefaultAsync(sb => sb.TenantId == tenantId && sb.BranchId == dto.BranchId && sb.ProductId == finishedProduct.Id, cancellationToken);
            decimal finishedQtyBefore = 0;
            if (finishedBalance == null)
            {
                finishedBalance = new StockBalance
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = dto.BranchId,
                    ProductId = finishedProduct.Id,
                    PhysicalQuantity = 1,
                    ReservedQuantity = 0,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.StockBalances.Add(finishedBalance);
            }
            else
            {
                finishedQtyBefore = finishedBalance.PhysicalQuantity;
                finishedBalance.PhysicalQuantity += 1;
                finishedBalance.UpdatedAt = DateTimeOffset.UtcNow;
                finishedBalance.UpdatedBy = userId;
            }

            // Create StockMovement: assembly_production
            var productionMovement = new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                ProductId = finishedProduct.Id,
                PhysicalDelta = 1,
                PhysicalBefore = finishedQtyBefore,
                PhysicalAfter = finishedBalance.PhysicalQuantity,
                MovementType = "assembly_production",
                ReferenceType = "OpticalWorkOrder",
                ReferenceId = workOrder.Id,
                Reason = dto.Reason ?? "Produção de óculos montados",
                UserId = userId,
                Status = "posted",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _db.StockMovements.Add(productionMovement);

            workOrder.AssembledProductId = finishedProduct.Id;
            workOrder.AssembledAt = DateTimeOffset.UtcNow;
        }
        else if (dto.NewStatus == "cancelled")
        {
            // Release reservations
            foreach (var item in workOrder.Items.Where(i => i.ProductId.HasValue))
            {
                var balance = await _db.StockBalances
                    .FirstOrDefaultAsync(sb => sb.TenantId == tenantId && sb.BranchId == dto.BranchId && sb.ProductId == item.ProductId.Value, cancellationToken);
                
                if (balance != null && balance.ReservedQuantity >= item.Quantity)
                {
                    balance.ReservedQuantity -= item.Quantity;
                    balance.UpdatedAt = DateTimeOffset.UtcNow;
                    balance.UpdatedBy = userId;

                    // Create StockMovement for unreservation
                    var releaseMovement = new StockMovement
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BranchId = dto.BranchId,
                        ProductId = item.ProductId.Value,
                        PhysicalDelta = 0,
                        PhysicalBefore = balance.PhysicalQuantity,
                        PhysicalAfter = balance.PhysicalQuantity,
                        MovementType = "unreservation",
                        ReferenceType = "OpticalWorkOrder",
                        ReferenceId = workOrder.Id,
                        Reason = dto.Reason ?? "Cancelamento da reserva por cancelamento da OS",
                        UserId = userId,
                        Status = "posted",
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = userId
                    };
                    _db.StockMovements.Add(releaseMovement);
                }
            }
        }
        else if (dto.NewStatus == "delivered")
        {
            workOrder.ActualDeliveryDate = DateTimeOffset.UtcNow;
        }

        workOrder.Status = dto.NewStatus;
        workOrder.UpdatedAt = DateTimeOffset.UtcNow;
        workOrder.UpdatedBy = userId;

        // technical history
        var history = new OpticalWorkOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            PreviousStatus = previousStatus,
            NewStatus = dto.NewStatus,
            ChangedBy = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = dto.Reason ?? $"Transição de status para {dto.NewStatus}",
            Notes = dto.Notes
        };
        _db.OpticalWorkOrderStatusHistories.Add(history);

        // timeline entry
        string eventType = dto.NewStatus switch
        {
            "sent_to_lab" => "lab_sent",
            "received_from_lab" => "lab_received",
            "quality_check" => "quality_check",
            _ => "status_changed"
        };

        var timeline = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            EventType = eventType,
            PreviousStatus = previousStatus,
            NewStatus = dto.NewStatus,
            Description = dto.Reason ?? $"Transição de status de {previousStatus} para {dto.NewStatus}",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow,
            MetadataJson = dto.MetadataJson
        };
        _db.OpticalWorkOrderTimelines.Add(timeline);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "work_order.transitioned", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
            before: new { Status = previousStatus },
            after: new { Status = dto.NewStatus, workOrder.SentToLabAt, workOrder.ReceivedFromLabAt, workOrder.ActualDeliveryDate },
            cancellationToken: cancellationToken);

        return Ok(workOrder);
    }

    [HttpPost("{id:guid}/quality-check")]
    public async Task<IActionResult> QualityCheck(Guid id, [FromBody] QualityCheckDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var workOrder = await _db.OpticalWorkOrders
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId && w.DeletedAt == null, cancellationToken);

        if (workOrder == null) return NotFound();

        if (workOrder.Status != "quality_check")
        {
            return BadRequest(new { error = "Ordem de serviço não está em controle de qualidade." });
        }

        var status = dto.QualityStatus?.ToLowerInvariant();
        if (status != "approved" && status != "rejected")
        {
            return BadRequest(new { error = "Status de qualidade inválido. Deve ser 'approved' ou 'rejected'." });
        }

        if (status == "rejected" && string.IsNullOrWhiteSpace(dto.Notes))
        {
            return BadRequest(new { error = "Justificativa é obrigatória em caso de reprovação." });
        }

        var previousStatus = workOrder.Status;
        var newStatus = status == "approved" ? "ready_for_delivery" : "ready_for_assembly";

        workOrder.QualityStatus = status;
        workOrder.QualityNotes = dto.Notes;
        workOrder.QualityCheckedAt = DateTimeOffset.UtcNow;
        workOrder.QualityCheckedBy = userId;
        workOrder.Status = newStatus;
        workOrder.UpdatedAt = DateTimeOffset.UtcNow;
        workOrder.UpdatedBy = userId;

        // Log to technical history
        var history = new OpticalWorkOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedBy = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = dto.Notes ?? $"Controle de qualidade: {status}",
            Notes = dto.Notes
        };
        _db.OpticalWorkOrderStatusHistories.Add(history);

        // Timeline entry
        var eventType = status == "approved" ? "quality_approved" : "quality_rejected";
        var timeline = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            EventType = eventType,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Description = dto.Notes ?? $"OS {status} no controle de qualidade",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.OpticalWorkOrderTimelines.Add(timeline);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, $"work_order.{eventType}", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
            before: new { Status = previousStatus },
            after: new { Status = newStatus, workOrder.QualityStatus, workOrder.QualityNotes },
            cancellationToken: cancellationToken);

        return Ok(workOrder);
    }

    [HttpPost("{id:guid}/notify-ready-for-delivery")]
    public async Task<IActionResult> NotifyReadyForDelivery(Guid id, [FromBody] NotifyReadyForDeliveryDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var workOrder = await _db.OpticalWorkOrders
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId && w.DeletedAt == null, cancellationToken);

        if (workOrder == null) return NotFound();

        if (workOrder.Status != "ready_for_delivery")
        {
            return BadRequest(new { error = "Ordem de serviço deve estar pronta para entrega para notificar o cliente." });
        }

        // Timeline entry
        var timeline = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            EventType = "customer_notified",
            PreviousStatus = workOrder.Status,
            NewStatus = workOrder.Status,
            Description = "Cliente notificado que a OS está pronta para entrega",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.OpticalWorkOrderTimelines.Add(timeline);

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "work_order.customer_notified", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
            before: new { workOrder.Status },
            after: new { workOrder.Status, Notified = true },
            cancellationToken: cancellationToken);

        return Ok(workOrder);
    }

    [HttpPost("{id:guid}/deliver")]
    public async Task<IActionResult> Deliver(Guid id, [FromBody] DeliverWorkOrderDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request?.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
        try { tx = await _db.Database.BeginTransactionAsync(cancellationToken); } catch { }

        var workOrder = await _db.OpticalWorkOrders
            .FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId && w.DeletedAt == null, cancellationToken);

        if (workOrder == null) return NotFound();

        // 1. Deliver can only occur in ready_for_delivery status.
        if (workOrder.Status == "delivered")
        {
            // Deliver_CannotRunTwice validation
            return BadRequest(new { error = "A entrega já foi realizada." });
        }
        if (workOrder.Status != "ready_for_delivery")
        {
            return BadRequest(new { error = "A ordem de serviço deve estar pronta para entrega." });
        }

        // 2. If no signature URL, RecipientName is mandatory.
        if (string.IsNullOrWhiteSpace(dto.CustomerSignatureUrl) && string.IsNullOrWhiteSpace(dto.DeliveryRecipientName))
        {
            return BadRequest(new { error = "O nome do recebedor é obrigatório quando não há assinatura." });
        }

        // 3. Financial check
        var features = await _db.TenantFeatures
            .FirstOrDefaultAsync(f => f.TenantId == tenantId, cancellationToken);
        var allowDeliveryWithDebt = features?.AllowDeliveryWithDebt ?? false;

        // Query outstanding debt for the customer
        var hasDebt = false;
        var receivables = await _db.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.CustomerId == workOrder.CustomerId && r.DeletedAt == null)
            .ToListAsync(cancellationToken);

        if (receivables.Any(r => (r.Status == "open" || r.Status == "overdue") && r.OriginalAmount > r.PaidAmount))
        {
            hasDebt = true;
        }

        if (hasDebt && !allowDeliveryWithDebt)
        {
            // Block delivery due to debt.
            // Create timeline event and AuditEvent before returning 409
            var blockTimeline = new OpticalWorkOrderTimeline
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                OpticalWorkOrderId = workOrder.Id,
                EventType = "delivery_blocked_due_debt",
                PreviousStatus = workOrder.Status,
                NewStatus = workOrder.Status,
                Description = "Entrega bloqueada devido a pendências financeiras do cliente.",
                UserId = userId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.OpticalWorkOrderTimelines.Add(blockTimeline);
            await _db.SaveChangesAsync(cancellationToken);
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
                await tx.DisposeAsync();
            }

            await _audit.LogAsync(tenantId, "work_order.delivery_blocked_due_debt", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
                before: new { workOrder.Status },
                after: new { workOrder.Status, DeliveryBlocked = true },
                cancellationToken: cancellationToken);

            return Conflict(new { error = "Cliente possui pendências financeiras. A entrega não pode ser concluída." });
        }

        // Allow delivery. Update order fields.
        var previousStatus = workOrder.Status;
        workOrder.Status = "delivered";
        workOrder.DeliveredAt = DateTimeOffset.UtcNow;
        workOrder.DeliveredBy = userId; // operator logado
        workOrder.DeliveryRecipientName = dto.DeliveryRecipientName;
        workOrder.DeliveryDocument = dto.DeliveryDocument;
        workOrder.DeliveryNotes = dto.DeliveryNotes;
        workOrder.CustomerSignatureUrl = dto.CustomerSignatureUrl;
        workOrder.UpdatedAt = DateTimeOffset.UtcNow;
        workOrder.UpdatedBy = userId;

        // Technical History
        var history = new OpticalWorkOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            PreviousStatus = previousStatus,
            NewStatus = "delivered",
            ChangedBy = userId,
            ChangedAt = DateTime.UtcNow,
            Reason = dto.DeliveryNotes ?? "Entrega concluída",
            Notes = dto.DeliveryNotes
        };
        _db.OpticalWorkOrderStatusHistories.Add(history);

        // Timeline entry
        var timeline = new OpticalWorkOrderTimeline
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            OpticalWorkOrderId = workOrder.Id,
            EventType = "delivery_completed",
            PreviousStatus = previousStatus,
            NewStatus = "delivered",
            Description = "Entrega realizada com sucesso",
            UserId = userId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.OpticalWorkOrderTimelines.Add(timeline);

        // If allowDeliveryWithDebt was true and there was debt, log that too
        if (hasDebt && allowDeliveryWithDebt)
        {
            var warningTimeline = new OpticalWorkOrderTimeline
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                OpticalWorkOrderId = workOrder.Id,
                EventType = "delivery_allowed_with_debt",
                PreviousStatus = previousStatus,
                NewStatus = "delivered",
                Description = "Entrega realizada com sucesso (liberada mesmo com pendência financeira).",
                UserId = userId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.OpticalWorkOrderTimelines.Add(warningTimeline);
        }

        // Post-sale CRM task creation
        // Idempotency: deliver twice must not duplicate sequences.
        // Check if there is an existing playbook or playbook enrollment for this customer/tenant
        var playbook = await _db.CrmPlaybooks
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.TriggerCondition == "optical.post_sale.started" && p.DeletedAt == null, cancellationToken);

        if (playbook == null)
        {
            playbook = new CrmPlaybook
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Pós-Venda Óptico",
                Description = "Fluxo de pós-venda para óculos entregues",
                TriggerCondition = "optical.post_sale.started",
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _db.CrmPlaybooks.Add(playbook);

            var steps = new List<CrmPlaybookStep>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PlaybookId = playbook.Id,
                    Order = 0,
                    DayOffset = 30,
                    Type = "human_handoff",
                    Name = "Verificar adaptação dos óculos",
                    RequiresHumanAction = true,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PlaybookId = playbook.Id,
                    Order = 1,
                    DayOffset = 180,
                    Type = "human_handoff",
                    Name = "Contato de revisão e manutenção",
                    RequiresHumanAction = true,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    PlaybookId = playbook.Id,
                    Order = 2,
                    DayOffset = 365,
                    Type = "human_handoff",
                    Name = "Lembrete de exame oftalmológico",
                    RequiresHumanAction = true,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                }
            };
            foreach (var step in steps)
            {
                _db.CrmPlaybookSteps.Add(step);
            }
        }

        // Enroll customer if not already enrolled in this playbook
        var existingEnrollment = await _db.CrmPlaybookEnrollments
            .FirstOrDefaultAsync(e => e.TenantId == tenantId && e.PlaybookId == playbook.Id && e.CustomerId == workOrder.CustomerId, cancellationToken);

        if (existingEnrollment == null)
        {
            var enrollment = new CrmPlaybookEnrollment
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PlaybookId = playbook.Id,
                CustomerId = workOrder.CustomerId,
                Status = "Active",
                CurrentStepIndex = 0,
                EnrolledAt = DateTimeOffset.UtcNow,
                StartedAt = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.CrmPlaybookEnrollments.Add(enrollment);
            playbook.TotalEnrollments++;

            var postSaleTimeline = new OpticalWorkOrderTimeline
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                OpticalWorkOrderId = workOrder.Id,
                EventType = "post_sale_started",
                PreviousStatus = previousStatus,
                NewStatus = "delivered",
                Description = "Fluxo de pós-venda CRM iniciado",
                UserId = userId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.OpticalWorkOrderTimelines.Add(postSaleTimeline);
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (tx != null)
        {
            await tx.CommitAsync(cancellationToken);
            await tx.DisposeAsync();
        }

        // Trigger CRM event
        try
        {
            if (_crmService is not null)
            {
                await _crmService.TriggerEventAsync(tenantId, "optical.post_sale.started", workOrder.CustomerId, workOrder.SaleId, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            // Log warning or handle quietly to avoid breaking main transaction
        }

        await _audit.LogAsync(tenantId, "work_order.delivery_completed", "OpticalWorkOrder", workOrder.Id, userId, dto.BranchId,
            before: new { Status = previousStatus },
            after: new { Status = "delivered", workOrder.DeliveredAt, workOrder.DeliveredBy, workOrder.DeliveryRecipientName },
            cancellationToken: cancellationToken);

        return Ok(workOrder);
    }
}

public sealed class QualityCheckDto
{
    public Guid BranchId { get; set; }
    public string QualityStatus { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public sealed class NotifyReadyForDeliveryDto
{
    public Guid BranchId { get; set; }
}

public sealed class DeliverWorkOrderDto
{
    public Guid BranchId { get; set; }
    public string? DeliveryRecipientName { get; set; }
    public string? DeliveryDocument { get; set; }
    public string? DeliveryNotes { get; set; }
    public string? CustomerSignatureUrl { get; set; }
}

public sealed class CreateWorkOrderDto
{
    public Guid BranchId { get; set; }
    public Guid? SaleId { get; set; }
    public Guid PrescriptionId { get; set; }
    public Guid CustomerId { get; set; }
    public string? Notes { get; set; }
    public List<CreateWorkOrderItemDto> Items { get; set; } = new();
}

public sealed class CreateWorkOrderItemDto
{
    public Guid? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string ItemType { get; set; } = "other"; // frame, lens, treatment, service, other
}

public sealed class TransitionWorkOrderDto
{
    public Guid BranchId { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public Guid? LaboratoryId { get; set; }
    public DateTime? PromisedDate { get; set; }
    public string? MetadataJson { get; set; }
}

