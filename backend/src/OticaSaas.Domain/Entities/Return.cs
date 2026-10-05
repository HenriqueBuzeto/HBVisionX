using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class Return : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid SellerId { get; set; }
    public Guid OriginalSaleId { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public string Status { get; set; } = Constants.ReturnStatus.Draft;
    public string RefundStatus { get; set; } = Constants.RefundStatus.NoRefund;
    
    public decimal TotalRefundAmount { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    
    public long Version { get; set; } = 1;

    public Branch? Branch { get; set; }
    public Customer? Customer { get; set; }
    public User? Seller { get; set; }
    public Sale? OriginalSale { get; set; }
    
    public Guid? ReplacementSalesOrderId { get; set; }

    private readonly List<ReturnItem> _items = new();
    public IReadOnlyCollection<ReturnItem> Items => _items.AsReadOnly();

    private readonly List<ReturnEventLog> _events = new();
    public IReadOnlyCollection<ReturnEventLog> Events => _events.AsReadOnly();

    public void AddItem(ReturnItem item)
    {
        _items.Add(item);
    }

    public void AddEvent(ReturnEventLog log)
    {
        _events.Add(log);
    }
}
