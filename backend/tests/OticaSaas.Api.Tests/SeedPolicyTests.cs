using FluentAssertions;
using Xunit;
using OticaSaas.Api.Common;

namespace OticaSaas.Api.Tests;

public class SeedPolicyTests
{
    [Fact]
    public void DemoDataOptions_Default_ShouldBeDisabled()
    {
        var options = new DemoDataOptions();
        options.Enabled.Should().BeFalse("o valor padrão de DemoData:Enabled deve ser estritamente false para evitar execuções acidentais.");
    }

    [Fact]
    public void DemoDataOptions_AdminKey_Default_ShouldBeEmpty()
    {
        var options = new DemoDataOptions();
        options.AdminKey.Should().BeEmpty();
    }
}
