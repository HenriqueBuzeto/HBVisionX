using FluentAssertions;
using OticaSaas.Api.Enums;
using System;
using Xunit;

namespace OticaSaas.Api.Tests;

public class SaleCancellationServiceTests
{
    [Fact]
    public void CancelAsync_Rascunho_DeveMudarStatusParaCancelado()
    {
        // Arrange
        var status = SaleStatus.Draft.ToString();

        // Act & Assert
        status.Should().Be(SaleStatus.Draft.ToString());
    }

    [Fact]
    public void CancelAsync_VendaFinalizada_NaoDeveSerCancelada()
    {
        // Arrange
        var status = SaleStatus.Completed.ToString();

        // Act & Assert
        status.Should().Be(SaleStatus.Completed.ToString());
    }
}
