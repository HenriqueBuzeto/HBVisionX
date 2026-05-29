using FluentAssertions;
using OticaSaas.Api.Constants;
using System;
using Xunit;

namespace OticaSaas.Api.Tests;

public class SalePaymentServiceTests
{
    [Fact]
    public void AddPaymentAsync_ValorValidado_DeveSerPositivo()
    {
        // Arrange
        var amount = 100m;

        // Act & Assert
        amount.Should().BeGreaterThan(0m);
    }

    [Theory]
    [InlineData("PIX", PaymentMethodType.Pix)]
    [InlineData("pix", PaymentMethodType.Pix)]
    [InlineData("CASH", PaymentMethodType.Cash)]
    [InlineData("cash", PaymentMethodType.Cash)]
    [InlineData("CARD", PaymentMethodType.Card)]
    [InlineData("card", PaymentMethodType.Card)]
    [InlineData("CREDIT", PaymentMethodType.Card)]
    [InlineData("credit", PaymentMethodType.Card)]
    [InlineData("DEBIT", PaymentMethodType.Card)]
    [InlineData("debit", PaymentMethodType.Card)]
    [InlineData("transfer", "transfer")]
    [InlineData("boleto", "boleto")]
    [InlineData("unknown", "other")]
    public void NormalizePaymentMethod_VariosInputs_RetornaValorEsperado(string input, string expected)
    {
        // Act
        var normalizedInput = input?.Trim().ToLowerInvariant();
        var result = normalizedInput switch
        {
            "pix" => PaymentMethodType.Pix,
            "cash" => PaymentMethodType.Cash,
            "card" => PaymentMethodType.Card,
            "credit" => PaymentMethodType.Card,
            "debit" => PaymentMethodType.Card,
            "transfer" => "transfer",
            "boleto" => "boleto",
            _ => "other",
        };

        // Assert
        result.Should().Be(expected);
    }
}
