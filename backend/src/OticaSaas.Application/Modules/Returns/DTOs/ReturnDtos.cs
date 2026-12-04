using MediatR;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.Returns.DTOs;

public class ReturnListDto
{
    public Guid Id { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public Guid OriginalSaleId { get; set; }
    public string? OriginalSaleNumber { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal ReturnedAmount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RefundStatus { get; set; } = string.Empty;
    public int ItemsCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class ReturnDetailDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string ReturnNumber { get; set; } = string.Empty;
    public Guid OriginalSaleId { get; set; }
    public string? OriginalSaleNumber { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid SellerId { get; set; }
    public string? SellerName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RefundStatus { get; set; } = string.Empty;
    public decimal TotalRefundAmount { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    public long Version { get; set; }
    public Guid? ReplacementSalesOrderId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<ReturnItemDetailDto> Items { get; set; } = new();
    public List<ReturnEventLogDetailDto> Events { get; set; } = new();
}

public class ReturnItemDetailDto
{
    public Guid Id { get; set; }
    public Guid OriginalSaleItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal RefundAmount { get; set; }
    public string InventoryDisposition { get; set; } = string.Empty;
}

public class ReturnEventLogDetailDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
}

public class SaleReturnLookupDto
{
    public Guid SaleId { get; set; }
    public string? SaleNumber { get; set; }
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid? SellerId { get; set; }
    public string? SellerName { get; set; }
    public DateTimeOffset? SoldAt { get; set; }
    public decimal TotalAmount { get; set; }
    public List<SaleReturnLookupItemDto> Items { get; set; } = new();
}

public class SaleReturnLookupItemDto
{
    public Guid SaleItemId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal SoldQuantity { get; set; }
    public decimal AlreadyReturnedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal UnitPrice { get; set; }
}

