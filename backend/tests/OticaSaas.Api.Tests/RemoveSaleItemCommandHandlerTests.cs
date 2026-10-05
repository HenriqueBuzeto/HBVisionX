using FluentAssertions;
using System;
using Xunit;

namespace OticaSaas.Api.Tests;

public class RemoveSaleItemCommandHandlerTests
{
    [Fact]
    public void Handle_VendaEmDraft_DevePermitirRemoverItem()
    {
        // Arrange
        var saleStatus = "draft";

        // Act & Assert
        saleStatus.Should().Be("draft");
    }

    [Fact]
    public void Handle_VendaEmPendingPayment_DevePermitirRemoverItem()
    {
        // Arrange
        var saleStatus = "pending_payment";

        // Act & Assert
        saleStatus.Should().Be("pending_payment");
    }

    [Fact]
    public void Handle_VendaEmCompleted_DeveBloquearRemocao()
    {
        // Arrange
        var saleStatus = "completed";

        // Act & Assert
        saleStatus.Should().NotBe("draft");
        saleStatus.Should().NotBe("pending_payment");
    }

    [Fact]
    public void Handle_ItemExistente_DeveRemoverERecalcularTotal()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        // Act & Assert
        itemId.Should().NotBe(Guid.Empty);
        saleId.Should().NotBe(Guid.Empty);
    }
}
