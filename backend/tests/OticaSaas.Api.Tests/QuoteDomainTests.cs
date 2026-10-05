using System;
using System.Linq;
using Xunit;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;

namespace OticaSaas.Api.Tests.Domain;

public class QuoteDomainTests
{
    [Fact]
    public void QuoteMathCalculator_NoDiscount_CalculatesCorrectly()
    {
        var quote = new Quote();
        quote.AddItem(new QuoteItem { Quantity = 2, UnitPriceSnapshot = 150.00m });
        
        var calculator = new QuoteMathCalculator();
        calculator.Recalculate(quote);

        Assert.Equal(300.00m, quote.Items.First().GrossLineAmount);
        Assert.Equal(0m, quote.Items.First().DiscountAmount);
        Assert.Equal(300.00m, quote.Items.First().LineTotal);
        
        Assert.Equal(300.00m, quote.SubtotalAmount);
        Assert.Equal(0m, quote.GlobalDiscountAmount);
        Assert.Equal(300.00m, quote.TotalAmount);
    }

    [Fact]
    public void QuoteMathCalculator_ItemPercentageDiscount_CalculatesCorrectly()
    {
        var quote = new Quote();
        quote.AddItem(new QuoteItem { 
            Quantity = 2, 
            UnitPriceSnapshot = 150.00m,
            DiscountType = DiscountType.Percentage,
            DiscountValue = 10m // 10%
        });
        
        var calculator = new QuoteMathCalculator();
        calculator.Recalculate(quote);

        Assert.Equal(30.00m, quote.Items.First().DiscountAmount);
        Assert.Equal(270.00m, quote.Items.First().LineTotal);
        Assert.Equal(270.00m, quote.TotalAmount);
    }

    [Fact]
    public void QuoteMathCalculator_GlobalFixedDiscount_CalculatesCorrectly()
    {
        var quote = new Quote();
        quote.AddItem(new QuoteItem { Quantity = 1, UnitPriceSnapshot = 50.00m });
        quote.AddItem(new QuoteItem { Quantity = 1, UnitPriceSnapshot = 50.00m });
        
        quote.GlobalDiscountType = DiscountType.FixedAmount;
        quote.GlobalDiscountValue = 15.00m; // R$ 15 off total

        var calculator = new QuoteMathCalculator();
        calculator.Recalculate(quote);

        Assert.Equal(100.00m, quote.SubtotalAmount);
        Assert.Equal(15.00m, quote.GlobalDiscountAmount);
        Assert.Equal(85.00m, quote.TotalAmount);
    }

    [Fact]
    public void QuoteMathCalculator_Rounding_Midpoint_CalculatesCorrectly()
    {
        var quote = new Quote();
        quote.AddItem(new QuoteItem { 
            Quantity = 1, 
            UnitPriceSnapshot = 10.05m,
            DiscountType = DiscountType.Percentage,
            DiscountValue = 12.5m // 12.5% of 10.05 = 1.25625 -> rounds to 1.26
        });
        
        var calculator = new QuoteMathCalculator();
        calculator.Recalculate(quote);

        Assert.Equal(1.26m, quote.Items.First().DiscountAmount);
        Assert.Equal(8.79m, quote.Items.First().LineTotal); // 10.05 - 1.26 = 8.79
    }

    [Fact]
    public void QuoteStatusEvaluator_Draft_NeverExpires()
    {
        var now = DateTimeOffset.Parse("2026-08-18T10:00:00Z");
        var evaluator = new QuoteStatusEvaluator(() => now);

        var quote = new Quote { Status = OticaSaas.Domain.Constants.QuoteStatus.Draft, ValidUntil = now.AddDays(-1) };

        var effectiveStatus = evaluator.GetEffectiveStatus(quote);
        Assert.Equal(OticaSaas.Domain.Constants.QuoteStatus.Draft, effectiveStatus);
    }

    [Fact]
    public void QuoteStatusEvaluator_OpenExpired_ReturnsExpired()
    {
        var now = DateTimeOffset.Parse("2026-08-18T10:00:00Z");
        var evaluator = new QuoteStatusEvaluator(() => now);

        var quote = new Quote { Status = OticaSaas.Domain.Constants.QuoteStatus.Open, ValidUntil = now.AddMinutes(-1) };

        var effectiveStatus = evaluator.GetEffectiveStatus(quote);
        Assert.Equal(OticaSaas.Domain.Constants.QuoteStatus.Expired, effectiveStatus);
        Assert.True(evaluator.IsEffectivelyExpired(quote));
    }

    [Fact]
    public void QuoteStatusEvaluator_OpenValid_ReturnsOpen()
    {
        var now = DateTimeOffset.Parse("2026-08-18T10:00:00Z");
        var evaluator = new QuoteStatusEvaluator(() => now);

        var quote = new Quote { Status = OticaSaas.Domain.Constants.QuoteStatus.Open, ValidUntil = now.AddMinutes(1) };

        var effectiveStatus = evaluator.GetEffectiveStatus(quote);
        Assert.Equal(OticaSaas.Domain.Constants.QuoteStatus.Open, effectiveStatus);
        Assert.False(evaluator.IsEffectivelyExpired(quote));
    }

    [Fact]
    public void QuoteStatusEvaluator_OpenMissingValidUntil_Throws()
    {
        var now = DateTimeOffset.Parse("2026-08-18T10:00:00Z");
        var evaluator = new QuoteStatusEvaluator(() => now);

        var quote = new Quote { Status = OticaSaas.Domain.Constants.QuoteStatus.Open, ValidUntil = null };

        Assert.Throws<InvalidOperationException>(() => evaluator.GetEffectiveStatus(quote));
    }

    [Fact]
    public void QuoteTransitionPolicies_ValidateMatrix()
    {
        Assert.True(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Draft, OticaSaas.Domain.Constants.QuoteStatus.Open));
        
        Assert.False(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Open, OticaSaas.Domain.Constants.QuoteStatus.Expired));

        Assert.False(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Open, OticaSaas.Domain.Constants.QuoteStatus.Converted));

        Assert.True(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Open, OticaSaas.Domain.Constants.QuoteStatus.Accepted));

        Assert.False(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Draft, OticaSaas.Domain.Constants.QuoteStatus.Accepted));

        Assert.False(OticaSaas.Domain.Constants.CommercialTransitionPolicies.CanTransitionQuote(
            OticaSaas.Domain.Constants.QuoteStatus.Expired, OticaSaas.Domain.Constants.QuoteStatus.Open));
    }
    [Fact]
    public void QuoteItem_SnapshotPreservation_IndependentOfProduct()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Original Name", Price = 100m };
        var quoteItem = new QuoteItem 
        { 
            ProductId = product.Id,
            ProductNameSnapshot = product.Name,
            UnitPriceSnapshot = product.Price.Value
        };

        // Simulate product changing in catalog
        product.Name = "Changed Name";
        product.Price = 150m;

        // QuoteItem should remain independent
        Assert.Equal("Original Name", quoteItem.ProductNameSnapshot);
        Assert.Equal(100m, quoteItem.UnitPriceSnapshot);
    }
}
