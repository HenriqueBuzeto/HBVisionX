using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class SalesOrder : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SellerId { get; set; } // Representing User
    public Guid? SellerProfileId { get; set; } // Representing SellerProfile

    // Source link
    public Guid? SourceQuoteId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "DRAFT"; // Set via Constants.SalesOrderStatus.Draft

    public DateTimeOffset? ValidUntil { get; set; }
    public DateTimeOffset? ConvertedAt { get; set; }
    
    // OCC concurrency token
    public long Version { get; set; } = 1;
    
    public string? IdempotencyKey { get; set; }

    // Commercial Terms
    public string? PaymentTermsSnapshot { get; set; }
    public string? ConventionSnapshot { get; set; }
    public string? Notes { get; set; }

    // Global Discount Intent
    public DiscountType GlobalDiscountType { get; set; } = DiscountType.None;
    public decimal GlobalDiscountValue { get; set; }

    // Derived values
    public decimal SubtotalAmount { get; set; } // Sum of all LineTotals
    public decimal GlobalDiscountAmount { get; set; } // Applied to SubtotalAmount
    public decimal TotalAmount { get; set; } // SubtotalAmount - GlobalDiscountAmount

    public Customer? Customer { get; set; }
    public User? Seller { get; set; }
    public SellerProfile? SellerProfile { get; set; }
    public Branch? Branch { get; set; }
    public Quote? SourceQuote { get; set; }

    private readonly List<SalesOrderItem> _items = new();
    public IReadOnlyCollection<SalesOrderItem> Items => _items.AsReadOnly();

    private readonly List<SalesOrderEventLog> _events = new();
    public IReadOnlyCollection<SalesOrderEventLog> Events => _events.AsReadOnly();

    public void AddItem(SalesOrderItem item)
    {
        _items.Add(item);
    }

    public void AddEvent(SalesOrderEventLog log)
    {
        _events.Add(log);
    }

    public void ClearItems()
    {
        _items.Clear();
    }
}
