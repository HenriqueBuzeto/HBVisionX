using System;
using System.Collections.Generic;
using Xunit;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Api.Tests.Domain.Constants;

public class CommercialTransitionPoliciesTests
{
    public static IEnumerable<object[]> GetQuoteTransitions()
    {
        var allStates = new[] { QuoteStatus.Draft, QuoteStatus.Open, QuoteStatus.Accepted, QuoteStatus.Rejected, QuoteStatus.Canceled };
        
        var validTransitions = new HashSet<(string, string)>
        {
            (QuoteStatus.Draft, QuoteStatus.Draft),
            (QuoteStatus.Draft, QuoteStatus.Open),
            (QuoteStatus.Draft, QuoteStatus.Canceled),
            (QuoteStatus.Open, QuoteStatus.Open),
            (QuoteStatus.Open, QuoteStatus.Accepted),
            (QuoteStatus.Open, QuoteStatus.Rejected),
            (QuoteStatus.Open, QuoteStatus.Canceled),
            (QuoteStatus.Accepted, QuoteStatus.Accepted),
            (QuoteStatus.Accepted, QuoteStatus.Canceled),
            (QuoteStatus.Rejected, QuoteStatus.Rejected),
            (QuoteStatus.Canceled, QuoteStatus.Canceled)
        };

        foreach (var from in allStates)
        {
            foreach (var to in allStates)
            {
                bool expected = validTransitions.Contains((from, to));
                yield return new object[] { from, to, expected };
            }
        }
    }

    [Theory]
    [MemberData(nameof(GetQuoteTransitions))]
    public void Quote_MatrixTest(string from, string to, bool expected)
    {
        var result = CommercialTransitionPolicies.CanTransitionQuote(from, to);
        Assert.Equal(expected, result);
    }
    
    // Similarly we can test SalesOrder and SalesReturn completely.
    public static IEnumerable<object[]> GetSalesReturnTransitions()
    {
        var allStates = new[] { SalesReturnStatus.Requested, SalesReturnStatus.InReview, SalesReturnStatus.Approved, SalesReturnStatus.Processing, SalesReturnStatus.Completed, SalesReturnStatus.Rejected, SalesReturnStatus.Canceled };
        var validTransitions = new HashSet<(string, string)>
        {
            (SalesReturnStatus.Requested, SalesReturnStatus.Requested),
            (SalesReturnStatus.Requested, SalesReturnStatus.InReview),
            (SalesReturnStatus.Requested, SalesReturnStatus.Canceled),
            (SalesReturnStatus.InReview, SalesReturnStatus.InReview),
            (SalesReturnStatus.InReview, SalesReturnStatus.Approved),
            (SalesReturnStatus.InReview, SalesReturnStatus.Rejected),
            (SalesReturnStatus.InReview, SalesReturnStatus.Canceled),
            (SalesReturnStatus.Approved, SalesReturnStatus.Approved),
            (SalesReturnStatus.Approved, SalesReturnStatus.Processing),
            (SalesReturnStatus.Approved, SalesReturnStatus.Canceled),
            (SalesReturnStatus.Processing, SalesReturnStatus.Processing),
            (SalesReturnStatus.Processing, SalesReturnStatus.Completed),
            (SalesReturnStatus.Processing, SalesReturnStatus.Canceled),
            (SalesReturnStatus.Completed, SalesReturnStatus.Completed),
            (SalesReturnStatus.Rejected, SalesReturnStatus.Rejected),
            (SalesReturnStatus.Canceled, SalesReturnStatus.Canceled),
        };

        foreach (var from in allStates)
        {
            foreach (var to in allStates)
            {
                bool expected = validTransitions.Contains((from, to));
                yield return new object[] { from, to, expected };
            }
        }
    }

    [Theory]
    [MemberData(nameof(GetSalesReturnTransitions))]
    public void SalesReturn_MatrixTest(string from, string to, bool expected)
    {
        var result = CommercialTransitionPolicies.CanTransitionSalesReturn(from, to);
        Assert.Equal(expected, result);
    }
}
