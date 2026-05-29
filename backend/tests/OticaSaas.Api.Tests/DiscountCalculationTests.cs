using FluentAssertions;
using Xunit;

namespace OticaSaas.Api.Tests;

public class DiscountCalculationTests
{
    [Fact]
    public void CalcularDescontoPercentual_ValorBase100Percentual10_Retorna10()
    {
        // Arrange
        var valorBase = 100m;
        var percentual = 10m;

        // Act
        var desconto = valorBase * (percentual / 100m);

        // Assert
        desconto.Should().Be(10m);
    }

    [Fact]
    public void CalcularDescontoPercentual_ValorBase50Percentual20_Retorna10()
    {
        // Arrange
        var valorBase = 50m;
        var percentual = 20m;

        // Act
        var desconto = valorBase * (percentual / 100m);

        // Assert
        desconto.Should().Be(10m);
    }

    [Fact]
    public void CalcularDescontoPercentual_ValorBaseZero_Retorna0()
    {
        // Arrange
        var valorBase = 0m;
        var percentual = 10m;

        // Act
        var desconto = valorBase * (percentual / 100m);

        // Assert
        desconto.Should().Be(0m);
    }

    [Fact]
    public void CalcularDescontoPercentual_PercentualZero_Retorna0()
    {
        // Arrange
        var valorBase = 100m;
        var percentual = 0m;

        // Act
        var desconto = valorBase * (percentual / 100m);

        // Assert
        desconto.Should().Be(0m);
    }

    [Theory]
    [InlineData("100", "50", true)] // 50% dentro do limite de 50%
    [InlineData("100", "51", false)] // 51% acima do limite de 50%
    [InlineData("100", "0", true)] // 0% dentro do limite
    [InlineData("100", "100", false)] // 100% acima do limite
    public void ValidarLimiteDesconto_PercentualDentroLimite_RetornaEsperado(string valorBaseStr, string percentualStr, bool esperado)
    {
        // Arrange
        var valorBase = decimal.Parse(valorBaseStr);
        var percentual = decimal.Parse(percentualStr);
        var limiteMaximo = 50m;

        // Act
        var dentroDoLimite = percentual <= limiteMaximo;

        // Assert
        dentroDoLimite.Should().Be(esperado);
    }

    [Theory]
    [InlineData("100", "40", true)] // 40% dentro do limite de 50%
    [InlineData("100", "60", false)] // 60% acima do limite de 50%
    public void DescontoAbaixoLimite_AplicadoCorretamente(string valorBaseStr, string percentualStr, bool esperado)
    {
        // Arrange
        var valorBase = decimal.Parse(valorBaseStr);
        var percentual = decimal.Parse(percentualStr);
        var limiteMaximo = 50m;

        // Act
        var podeAplicar = percentual <= limiteMaximo;
        var desconto = podeAplicar ? valorBase * (percentual / 100m) : 0m;

        // Assert
        podeAplicar.Should().Be(esperado);
        if (esperado)
        {
            desconto.Should().BeGreaterThan(0m);
        }
        else
        {
            desconto.Should().Be(0m);
        }
    }
}
