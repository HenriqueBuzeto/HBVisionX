using System;
using System.Linq;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Domain.Services;

public class QuoteMathCalculator
{
    public void Recalculate(Quote quote)
    {
        if (quote == null) throw new ArgumentNullException(nameof(quote));

        decimal subtotal = 0m;

        foreach (var item in quote.Items)
        {
            // 1. Gross Line Amount
            item.GrossLineAmount = Math.Round(item.Quantity * item.UnitPriceSnapshot, 2, MidpointRounding.AwayFromZero);

            // 2. Item Discount
            item.DiscountAmount = CalculateDiscount(item.DiscountType, item.DiscountValue, item.GrossLineAmount);

            // 3. Line Total
            item.LineTotal = Math.Round(item.GrossLineAmount - item.DiscountAmount, 2, MidpointRounding.AwayFromZero);

            subtotal += item.LineTotal;
        }

        // 4. Subtotal
        quote.SubtotalAmount = Math.Round(subtotal, 2, MidpointRounding.AwayFromZero);

        // 5. Global Discount
        quote.GlobalDiscountAmount = CalculateDiscount(quote.GlobalDiscountType, quote.GlobalDiscountValue, quote.SubtotalAmount);

        // 6. Total
        quote.TotalAmount = Math.Round(quote.SubtotalAmount - quote.GlobalDiscountAmount, 2, MidpointRounding.AwayFromZero);
    }

    private decimal CalculateDiscount(DiscountType type, decimal value, decimal baseAmount)
    {
        if (value < 0)
            throw new InvalidOperationException("Discount value cannot be negative.");

        if (type == DiscountType.Percentage && value > 100m)
            throw new InvalidOperationException("Percentage discount cannot exceed 100%.");

        if (type == DiscountType.None || value <= 0)
            return 0m;

        decimal amount = 0m;

        if (type == DiscountType.Percentage)
        {
            // value is e.g. 10 for 10%
            amount = Math.Round(baseAmount * (value / 100m), 2, MidpointRounding.AwayFromZero);
        }
        else if (type == DiscountType.FixedAmount)
        {
            amount = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }

        if (amount > baseAmount)
            throw new InvalidOperationException("Discount amount cannot exceed base amount.");

        return amount;
    }
}
