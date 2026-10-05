using System;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Domain.Services;

public class QuoteStatusEvaluator : IQuoteStatusEvaluator
{
    private readonly Func<DateTimeOffset> _nowProvider;

    public QuoteStatusEvaluator() : this(() => DateTimeOffset.UtcNow)
    {
    }

    public QuoteStatusEvaluator(Func<DateTimeOffset> nowProvider)
    {
        _nowProvider = nowProvider ?? throw new ArgumentNullException(nameof(nowProvider));
    }

    public string GetEffectiveStatus(Quote quote)
    {
        if (quote == null) throw new ArgumentNullException(nameof(quote));

        if (quote.Status == Constants.QuoteStatus.Open && !quote.ValidUntil.HasValue)
        {
            throw new InvalidOperationException("Quote cannot be OPEN without a ValidUntil date.");
        }

        if (quote.Status == Constants.QuoteStatus.Open && quote.ValidUntil.Value < _nowProvider())
        {
            return Constants.QuoteStatus.Expired;
        }

        return quote.Status;
    }

    public bool IsEffectivelyExpired(Quote quote)
    {
        return GetEffectiveStatus(quote) == Constants.QuoteStatus.Expired;
    }
}
