using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SalesMaintenanceService
{
    private readonly AppDbContext _db;

    public SalesMaintenanceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<SaleListItemDto>> ListSalesAsync(
        Guid tenantId,
        Guid? branchId,
        Guid? customerId,
        string? status,
        string? fiscalStatus,
        DateTimeOffset? startDate,
        DateTimeOffset? endDate,
        CancellationToken cancellationToken)
    {
        var query = _db.Sales
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(x => x.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(x => x.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(fiscalStatus))
        {
            query = query.Where(x => x.FiscalStatus == fiscalStatus);
        }

        if (startDate.HasValue)
        {
            query = query.Where(x => (x.SoldAt ?? x.CreatedAt) >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(x => (x.SoldAt ?? x.CreatedAt) <= endDate.Value);
        }

        var sales = await query
            .OrderByDescending(x => x.SoldAt ?? x.CreatedAt)
            .Select(s => new SaleListItemDto
            {
                Id = s.Id,
                SaleNumber = s.SaleNumber ?? "N/A",
                Status = s.Status,
                FiscalStatus = s.FiscalStatus,
                TotalAmount = s.TotalAmount,
                SoldAt = s.SoldAt ?? s.CreatedAt,
                CustomerName = s.Customer != null ? s.Customer.Name : "Consumidor Final",
                SellerName = s.SellerUser != null ? s.SellerUser.Name : (s.SellerProfile != null && s.SellerProfile.User != null ? s.SellerProfile.User.Name : "Vendedor Geral")
            })
            .ToListAsync(cancellationToken);

        return sales;
    }

    public async Task<SaleDetailDto?> GetSaleDetailsAsync(Guid tenantId, Guid saleId, CancellationToken cancellationToken)
    {
        var sale = await _db.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == saleId && s.DeletedAt == null, cancellationToken);

        if (sale is null) return null;

        var doc = await _db.FiscalDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(fd => fd.TenantId == tenantId && fd.SaleId == saleId && fd.DeletedAt == null, cancellationToken);

        var logs = await _db.FiscalTransmissionLogs
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.FiscalDocumentId == (doc != null ? doc.Id : Guid.Empty))
            .OrderBy(l => l.CreatedAt)
            .Select(l => new TransmissionLogDto
            {
                AttemptNumber = l.AttemptNumber,
                StatusBefore = l.StatusBefore,
                StatusAfter = l.StatusAfter,
                ErrorMessage = l.ErrorMessage,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar movimentos de estoque (StockMovement usa ReferenceId e ReferenceType em vez de EntityId)
        var stockMovements = await _db.StockMovements
            .AsNoTracking()
            .Where(sm => sm.TenantId == tenantId && sm.ReferenceId == saleId && sm.DeletedAt == null)
            .Select(sm => new SaleStockMovementDto
            {
                Id = sm.Id,
                ProductId = sm.ProductId,
                Qty = sm.PhysicalDelta,
                Type = sm.MovementType,
                CreatedAt = sm.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar movimentos de caixa (CashMovement não herda de AuditableEntity/DeletedAt)
        var cashMovements = await _db.CashMovements
            .AsNoTracking()
            .Where(cm => cm.TenantId == tenantId && cm.Description != null && cm.Description.Contains(sale.SaleNumber ?? sale.Id.ToString()))
            .Select(cm => new SaleCashMovementDto
            {
                Id = cm.Id,
                Amount = cm.Amount,
                Type = cm.Type,
                Description = cm.Description,
                CreatedAt = cm.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar recebíveis (RemainingAmount, Status, DueDate, InstallmentNumber, Amount)
        var receivables = await _db.FinancialReceivables
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.SaleId == saleId && r.DeletedAt == null)
            .Select(r => new SaleReceivableDto
            {
                Id = r.Id,
                InstallmentNumber = r.InstallmentNumber ?? 1,
                OriginalAmount = r.Amount,
                RemainingAmount = r.RemainingAmount,
                Status = r.Status,
                DueDate = new DateTime(r.DueDate.Year, r.DueDate.Month, r.DueDate.Day, 0, 0, 0, DateTimeKind.Utc)
            })
            .ToListAsync(cancellationToken);

        // Buscar histórico de status (SaleStatusHistory usa ToStatus e ChangedBy)
        var statusHistory = await _db.SaleStatusHistories
            .AsNoTracking()
            .Where(h => h.SaleId == saleId && h.TenantId == tenantId)
            .OrderBy(h => h.ChangedAt)
            .Select(h => new SaleStatusHistoryDto
            {
                Status = h.ToStatus,
                ChangedAt = h.ChangedAt,
                ChangedByUserId = h.ChangedBy,
                Notes = h.Reason
            })
            .ToListAsync(cancellationToken);

        return new SaleDetailDto
        {
            Id = sale.Id,
            SaleNumber = sale.SaleNumber,
            Status = sale.Status,
            FiscalStatus = sale.FiscalStatus,
            SubtotalAmount = sale.SubtotalAmount,
            DiscountAmount = sale.DiscountAmount,
            TotalAmount = sale.TotalAmount,
            Notes = sale.Notes,
            SoldAt = sale.SoldAt ?? sale.CreatedAt,
            CustomerName = sale.Customer != null ? sale.Customer.Name : "Consumidor Final",
            AccessKey = doc?.AccessKey,
            Protocol = doc?.Protocol,
            SefazStatusCode = doc?.SefazStatusCode,
            SefazMessage = doc?.SefazMessage,
            XmlContent = doc?.XmlContent,
            Items = sale.Items.Select(i => new SaleItemDetailDto
            {
                ProductId = i.ProductId,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                LineTotal = i.LineTotal
            }).ToList(),
            TransmissionLogs = logs,
            StockMovements = stockMovements,
            CashMovements = cashMovements,
            Receivables = receivables,
            StatusHistory = statusHistory
        };
    }
}

public sealed class SaleListItemDto
{
    public Guid Id { get; set; }
    public string? SaleNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTimeOffset SoldAt { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string SellerName { get; set; } = string.Empty;
}

public sealed class SaleDetailDto
{
    public Guid Id { get; set; }
    public string? SaleNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string FiscalStatus { get; set; } = string.Empty;
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset SoldAt { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? AccessKey { get; set; }
    public string? Protocol { get; set; }
    public string? SefazStatusCode { get; set; }
    public string? SefazMessage { get; set; }
    public string? XmlContent { get; set; }
    public List<SaleItemDetailDto> Items { get; set; } = new();
    public List<TransmissionLogDto> TransmissionLogs { get; set; } = new();
    public List<SaleStockMovementDto> StockMovements { get; set; } = new();
    public List<SaleCashMovementDto> CashMovements { get; set; } = new();
    public List<SaleReceivableDto> Receivables { get; set; } = new();
    public List<SaleStatusHistoryDto> StatusHistory { get; set; } = new();
}

public sealed class SaleItemDetailDto
{
    public Guid? ProductId { get; set; }
    public string? Description { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class TransmissionLogDto
{
    public int AttemptNumber { get; set; }
    public string StatusBefore { get; set; } = string.Empty;
    public string StatusAfter { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class SaleStockMovementDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public decimal Qty { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class SaleCashMovementDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class SaleReceivableDto
{
    public Guid Id { get; set; }
    public int InstallmentNumber { get; set; }
    public decimal OriginalAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset DueDate { get; set; }
}

public sealed class SaleStatusHistoryDto
{
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public string? Notes { get; set; }
}
