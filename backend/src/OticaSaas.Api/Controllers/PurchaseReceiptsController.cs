using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Application.DTOs.Purchases;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/purchase-receipts")]
public sealed class PurchaseReceiptsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPurchaseReceiptNumberGenerator _numberGenerator;
    private readonly IPurchaseReceiptToleranceService _toleranceService;
    private readonly IPurchaseReceiptManualApprovalService _manualApprovalService;
    private readonly IPurchaseReceiptPostingService _postingService;
    private readonly IPurchaseReceiptReversalService _reversalService;
    private readonly IPurchaseReceiptScannerService _scannerService;

    public PurchaseReceiptsController(
        AppDbContext db,
        IPurchaseReceiptNumberGenerator numberGenerator,
        IPurchaseReceiptToleranceService toleranceService,
        IPurchaseReceiptManualApprovalService manualApprovalService,
        IPurchaseReceiptPostingService postingService,
        IPurchaseReceiptReversalService reversalService,
        IPurchaseReceiptScannerService scannerService)
    {
        _db = db;
        _numberGenerator = numberGenerator;
        _toleranceService = toleranceService;
        _manualApprovalService = manualApprovalService;
        _postingService = postingService;
        _reversalService = reversalService;
        _scannerService = scannerService;
    }

    private bool HasPermission(string permission) =>
        User.Claims.Any(c => c.Type == "permission" && c.Value == permission);

    private Guid GetUserId() => TenantUserResolver.GetUserId(User);

    private Guid GetTenantId() => TenantUserResolver.GetTenantId(User, Request.Headers);

    private PurchaseReceiptDto MapToDto(PurchaseReceipt receipt, bool canViewCost)
    {
        return new PurchaseReceiptDto
        {
            Id = receipt.Id,
            BranchId = receipt.BranchId,
            SourceType = receipt.SourceType,
            PurchaseOrderId = receipt.PurchaseOrderId,
            ManualAuthorizationId = receipt.ManualAuthorizationId,
            ReceiptNumber = receipt.ReceiptNumber,
            Status = receipt.Status.ToString(),
            ReceivedAt = receipt.ReceivedAt,
            ReceivedById = receipt.ReceivedById,
            CarrierId = receipt.CarrierId,
            VolumesCount = receipt.VolumesCount,
            Notes = receipt.Notes,
            Version = receipt.Version,
            Items = receipt.Items.Select(i => new PurchaseReceiptItemDto
            {
                Id = i.Id,
                PurchaseOrderItemId = i.PurchaseOrderItemId,
                ProductId = i.ProductId,
                ProductVariantId = i.ProductVariantId,
                SupplierProductCode = i.SupplierProductCode,
                Description = i.Description,
                PurchaseUnitOfMeasure = i.PurchaseUnitOfMeasure,
                StockUnitOfMeasure = i.StockUnitOfMeasure,
                ConversionFactor = i.ConversionFactor,
                QuantityPhysicallyReceived = i.QuantityPhysicallyReceived,
                QuantityInStockUnit = i.QuantityInStockUnit,
                ExpectedUnitCost = canViewCost ? i.ExpectedUnitCost : null,
                Dispositions = i.Dispositions.Select(d => new PurchaseReceiptItemDispositionDto
                {
                    Id = d.Id,
                    DispositionType = d.DispositionType,
                    Quantity = d.Quantity,
                    WarehouseId = d.WarehouseId,
                    ReasonId = d.ReasonId,
                    Notes = d.Notes
                }).ToList()
            }).ToList()
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetReceipts(
        [FromQuery] string? status = null,
        [FromQuery] string? searchQuery = null,
        [FromQuery] Guid? branchId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission("purchases.receipt.view")) return Forbid();

        var tenantId = GetTenantId();
        var query = _db.PurchaseReceipts
            .Include(r => r.Items)
            .ThenInclude(i => i.Dispositions)
            .Where(r => r.TenantId == tenantId && r.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PurchaseReceiptStatus>(status, true, out var receiptStatus))
        {
            query = query.Where(r => r.Status == receiptStatus);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            query = query.Where(r => r.ReceiptNumber.Contains(searchQuery));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var canViewCost = HasPermission("purchases.receipt.view_cost");
        var dtos = items.Select(r => MapToDto(r, canViewCost)).ToList();

        return Ok(new { items = dtos, totalItems, page, pageSize });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetReceiptById(Guid id, CancellationToken cancellationToken)
    {
        if (!HasPermission("purchases.receipt.view")) return Forbid();

        var tenantId = GetTenantId();
        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Items)
            .ThenInclude(i => i.Dispositions)
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && r.DeletedAt == null, cancellationToken);

        if (receipt == null) return NotFound();

        return Ok(MapToDto(receipt, HasPermission("purchases.receipt.view_cost")));
    }

    [HttpPost]
    public async Task<IActionResult> CreateReceipt([FromBody] CreatePurchaseReceiptDto dto, CancellationToken cancellationToken)
    {
        if (!HasPermission("purchases.receipt.create")) return Forbid();

        if (dto.SourceType == "MANUAL_AUTHORIZED" && !HasPermission("purchases.receipt.manual.create"))
            return Forbid();

        var tenantId = GetTenantId();
        var userId = GetUserId();

        var number = await _numberGenerator.GenerateReceiptNumberAsync(tenantId, dto.BranchId, DateTime.UtcNow.Year, cancellationToken);

        var receipt = new PurchaseReceipt
        {
            TenantId = tenantId,
            BranchId = dto.BranchId,
            SourceType = dto.SourceType,
            PurchaseOrderId = dto.PurchaseOrderId,
            ManualAuthorizationId = dto.ManualAuthorizationId,
            ReceiptNumber = number,
            Status = dto.SourceType == "MANUAL_AUTHORIZED" ? PurchaseReceiptStatus.AwaitingManualApproval : PurchaseReceiptStatus.Draft,
            CarrierId = dto.CarrierId,
            VolumesCount = dto.VolumesCount,
            Notes = dto.Notes,
            Version = 1,
            Items = dto.Items.Select(i => new PurchaseReceiptItem
            {
                TenantId = tenantId,
                PurchaseOrderItemId = i.PurchaseOrderItemId,
                ProductId = i.ProductId,
                ProductVariantId = i.ProductVariantId,
                SupplierProductCode = i.SupplierProductCode,
                Description = i.Description,
                PurchaseUnitOfMeasure = i.PurchaseUnitOfMeasure,
                StockUnitOfMeasure = i.StockUnitOfMeasure,
                ConversionFactor = i.ConversionFactor,
                QuantityPhysicallyReceived = i.QuantityPhysicallyReceived,
                QuantityInStockUnit = i.QuantityPhysicallyReceived * i.ConversionFactor,
                ExpectedUnitCost = 0m, // Provisório
                Dispositions = i.Dispositions.Select(d => new PurchaseReceiptItemDisposition
                {
                    TenantId = tenantId,
                    DispositionType = d.DispositionType,
                    Quantity = d.Quantity,
                    WarehouseId = d.WarehouseId,
                    ReasonId = d.ReasonId,
                    Notes = d.Notes
                }).ToList()
            }).ToList()
        };

        _db.PurchaseReceipts.Add(receipt);
        await _db.SaveChangesAsync(cancellationToken);

        // Record history
        _db.PurchaseReceiptStatusHistories.Add(new PurchaseReceiptStatusHistory
        {
            TenantId = tenantId,
            PurchaseReceiptId = receipt.Id,
            PreviousStatus = null,
            NextStatus = receipt.Status.ToString(),
            ChangedBy = userId,
            ReceiptVersion = 1
        });
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetReceiptById), new { id = receipt.Id }, MapToDto(receipt, HasPermission("purchases.receipt.view_cost")));
    }

    [HttpPost("{id}/post")]
    public async Task<IActionResult> PostReceipt(Guid id, CancellationToken cancellationToken)
    {
        if (!HasPermission("purchases.receipt.post")) return Forbid();

        var userId = GetUserId();
        await _postingService.PostReceiptAsync(id, userId, cancellationToken);
        return Ok(new { Message = "Recebimento efetivado com sucesso." });
    }

    [HttpPost("{id}/reverse")]
    public async Task<IActionResult> ReverseReceipt(Guid id, [FromBody] string Reason, CancellationToken cancellationToken)
    {
        if (!HasPermission("purchases.receipt.reverse")) return Forbid();

        var userId = GetUserId();
        await _reversalService.ReverseReceiptAsync(id, userId, Reason, cancellationToken);
        return Ok(new { Message = "Recebimento revertido com sucesso." });
    }

    [HttpPost("{id}/scan")]
    public async Task<IActionResult> ScanReceipt(Guid id, [FromBody] ScanRequestDto dto, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        try
        {
            var result = await _scannerService.ScanAsync(id, dto.Barcode, dto.Quantity, dto.Version, tenantId, userId, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}

public class ScanRequestDto
{
    public string Barcode { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public long Version { get; set; }
}
