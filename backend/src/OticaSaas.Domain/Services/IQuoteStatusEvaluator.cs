using System;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Domain.Services;

public interface IQuoteStatusEvaluator
{
    string GetEffectiveStatus(Quote quote);
    bool IsEffectivelyExpired(Quote quote);
}
