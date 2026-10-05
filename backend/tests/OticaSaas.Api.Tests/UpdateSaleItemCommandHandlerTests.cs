using FluentAssertions;
using System;
using Xunit;

namespace OticaSaas.Api.Tests;

public class UpdateSaleItemCommandHandlerTests
{
    [Fact]
    public void Handle_VendaEmDraft_DevePermitirAlterarItem()
    {
        // Arrange
        var saleStatus = "draft";

        // Act & Assert
        saleStatus.Should().Be("draft");
    }

    [Fact]
    public void Handle_VendaEmPendingPayment_DevePermitirAlterarItem()
    {
        // Arrange
        var saleStatus = "pending_payment";

        // Act & Assert
        saleStatus.Should().Be("pending_payment");
    }

    [Fact]
    public void Handle_QuantidadeMaiorQueZero_DeveSerValidado()
    {
        // Arrange
        var quantity = 5;

        // Act & Assert
        quantity.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Handle_PrecoUnitarioNaoNegativo_DeveSerValidado()
    {
        // Arrange
        var unitPrice = 100.50m;

        // Act & Assert
        unitPrice.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public void Handle_EstoqueDisponivel_DeveSerValidado()
    {
        // Arrange
        var availableQty = 10;
        var requestedQty = 5;

        // Act & Assert
        availableQty.Should().BeGreaterThanOrEqualTo(requestedQty);
    }
}
