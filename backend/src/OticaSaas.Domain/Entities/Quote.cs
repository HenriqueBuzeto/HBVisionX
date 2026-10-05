using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class Quote : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    
    // Prospect snapshot if no CustomerId is provided
    public string? ProspectNameSnapshot { get; set; }
    public string? ProspectContactSnapshot { get; set; }

    public Guid SellerId { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public string Status { get; set; } = Constants.QuoteStatus.Draft;
    
    // Nullable depending on application-layer configuration (e.g. required for OPEN)
    public DateTimeOffset? ValidUntil { get; set; }

    // OCC concurrency token
    public long Version { get; set; } = 1;

    // Commercial Terms
    public string? PaymentTermsSnapshot { get; set; }
    public string? ConventionSnapshot { get; set; }
    public string? ExternalObservation { get; set; }

    // Global Discount Intent
    public DiscountType GlobalDiscountType { get; set; } = DiscountType.None;
    public decimal GlobalDiscountValue { get; set; }

    // Derived values
    public decimal SubtotalAmount { get; set; } // Sum of all LineTotals
    public decimal GlobalDiscountAmount { get; set; } // Applied to SubtotalAmount
    public decimal TotalAmount { get; set; } // SubtotalAmount - GlobalDiscountAmount

    public Customer? Customer { get; set; }
    public User? Seller { get; set; }
    public Branch? Branch { get; set; }

    private readonly List<QuoteItem> _items = new();
    public IReadOnlyCollection<QuoteItem> Items => _items.AsReadOnly();

    private readonly List<QuoteEventLog> _events = new();
    public IReadOnlyCollection<QuoteEventLog> Events => _events.AsReadOnly();

    public void AddItem(QuoteItem item)
    {
        _items.Add(item);
    }

    public void AddEvent(QuoteEventLog log)
    {
        _events.Add(log);
    }

    public void ClearItems()
    {
        _items.Clear();
    }
}
