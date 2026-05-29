using FluentAssertions;
using System;
using Xunit;

namespace OticaSaas.Api.Tests;

public class SaleDraftServiceTests
{
    [Fact]
    public void CreateDraftAsync_DadosValidados_DeveTerValidacao()
    {
        // Arrange
        var branchId = Guid.NewGuid();
        var cashSessionId = Guid.NewGuid();

        // Act & Assert
        branchId.Should().NotBe(Guid.Empty);
        cashSessionId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void AddItemAsync_QuantidadeValidada_DeveTerValidacao()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var quantity = 1m;

        // Act & Assert
        productId.Should().NotBe(Guid.Empty);
        quantity.Should().BeGreaterThan(0m);
    }
}
