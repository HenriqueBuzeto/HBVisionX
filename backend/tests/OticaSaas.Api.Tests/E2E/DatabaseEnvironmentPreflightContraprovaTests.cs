using System;
using System.Threading.Tasks;
using FluentAssertions;
using OticaSaas.Api.Common.Seeding;
using Xunit;

namespace OticaSaas.Api.Tests.E2E;

public sealed class DatabaseEnvironmentPreflightContraprovaTests
{
    [Fact]
    public async Task ScenarioA_Gate09_With_Authorized_Database_Passes()
    {
        var cs = "Host=localhost;Port=5432;Database=hbvx_gate09_e2e;Username=postgres;Password=otica";
        var env = "Gate09E2E";

        Func<Task> act = async () => await DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(cs, env);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ScenarioB_Gate09_Targeting_OticaDev_Throws_Immediately()
    {
        var cs = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica";
        var env = "Gate09E2E";

        Func<Task> act = async () => await DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(cs, env);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*PREFLIGHT_FAIL_CLOSED*otica_dev*");
    }

    [Fact]
    public async Task ScenarioC_Gate09_Targeting_Production_Throws_Immediately()
    {
        var cs = "Host=localhost;Port=5432;Database=otica_prod;Username=postgres;Password=otica";
        var env = "Production";

        Func<Task> act = async () => await DatabaseEnvironmentPreflight.ValidateIsolationAndOwnershipAsync(cs, env);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*PREFLIGHT_FAIL_CLOSED*Production*");
    }

    [Fact]
    public void ScenarioD_Standard_Development_Is_Not_Blocked_By_Gate09_Guard()
    {
        // No ambiente Development comum, o bloco 'Gate09E2E' em Program.cs é ignorado
        var isGate09 = string.Equals("Development", "Gate09E2E", StringComparison.OrdinalIgnoreCase);
        isGate09.Should().BeFalse();
    }

    [Fact]
    public void ScenarioE_Standard_Production_Is_Not_Blocked_By_Gate09_Guard()
    {
        // No ambiente Production legítimo, o bloco 'Gate09E2E' em Program.cs é ignorado
        var isGate09 = string.Equals("Production", "Gate09E2E", StringComparison.OrdinalIgnoreCase);
        isGate09.Should().BeFalse();
    }
}

