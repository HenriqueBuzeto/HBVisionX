using System.Collections.Generic;

namespace OticaSaas.Domain.Constants;

public static class CommercialTransitionPolicies
{
    private static readonly Dictionary<string, HashSet<string>> QuoteTransitions = new()
    {
        { QuoteStatus.Draft, new HashSet<string> { QuoteStatus.Open, QuoteStatus.Canceled } },
        { QuoteStatus.Open, new HashSet<string> { QuoteStatus.Accepted, QuoteStatus.Rejected, QuoteStatus.Canceled } },
        { QuoteStatus.Accepted, new HashSet<string> { QuoteStatus.Canceled } },
        { QuoteStatus.Rejected, new HashSet<string>() }, // Terminal
        { QuoteStatus.Expired, new HashSet<string>() }, // Terminal
        { QuoteStatus.Converted, new HashSet<string>() }, // Terminal
        { QuoteStatus.Canceled, new HashSet<string>() } // Terminal
    };

    private static readonly Dictionary<string, HashSet<string>> SalesOrderTransitions = new()
    {
        { SalesOrderStatus.Draft, new HashSet<string> { SalesOrderStatus.Confirmed, SalesOrderStatus.Canceled } },
        { SalesOrderStatus.Confirmed, new HashSet<string> { SalesOrderStatus.Converted, SalesOrderStatus.Expired, SalesOrderStatus.Canceled } },
        { SalesOrderStatus.Expired, new HashSet<string>() }, // Terminal
        { SalesOrderStatus.Converted, new HashSet<string>() }, // Terminal
        { SalesOrderStatus.Canceled, new HashSet<string>() } // Terminal
    };

    private static readonly Dictionary<string, HashSet<string>> SalesReturnTransitions = new()
    {
        { SalesReturnStatus.Requested, new HashSet<string> { SalesReturnStatus.InReview, SalesReturnStatus.Canceled } },
        { SalesReturnStatus.InReview, new HashSet<string> { SalesReturnStatus.Approved, SalesReturnStatus.Rejected, SalesReturnStatus.Canceled } },
        { SalesReturnStatus.Approved, new HashSet<string> { SalesReturnStatus.Processing, SalesReturnStatus.Canceled } },
        { SalesReturnStatus.Processing, new HashSet<string> { SalesReturnStatus.Completed, SalesReturnStatus.Canceled } },
        { SalesReturnStatus.Completed, new HashSet<string>() }, // Terminal
        { SalesReturnStatus.Rejected, new HashSet<string>() }, // Terminal
        { SalesReturnStatus.Canceled, new HashSet<string>() } // Terminal
    };

    public static bool CanTransitionQuote(string fromStatus, string toStatus)
    {
        if (fromStatus == toStatus) return true;
        return QuoteTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);
    }

    public static bool CanTransitionSalesOrder(string fromStatus, string toStatus)
    {
        if (fromStatus == toStatus) return true;
        return SalesOrderTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);
    }

    public static bool CanTransitionSalesReturn(string fromStatus, string toStatus)
    {
        if (fromStatus == toStatus) return true;
        return SalesReturnTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);
    }
}
