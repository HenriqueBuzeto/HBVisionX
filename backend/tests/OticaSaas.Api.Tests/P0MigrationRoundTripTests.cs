using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace OticaSaas.Api.Tests;

// Each test owns an isolated PostgreSQL database, never a production connection.
public sealed class P0MigrationRoundTripTests : PostgresTestBase
{
    [Fact]
    public async Task P0Migrations_Apply_Rollback_Reapply()
    {
        const string previous="20261002173142_HardenDreEconomicFoundationsIntegrity";
        const string boundary="20261130130000_P0SalesTenantBoundary";
        const string refresh="20261130132000_P0RefreshCredentialHash";
        const string mfa="20261130134000_P0StaffMfa";
        using var db=CreateContext();
        var migrator=db.GetService<IMigrator>();
        var initial=(await db.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Contains(boundary,initial);
        Assert.Contains(refresh,initial);
        Assert.Contains(mfa,initial);
        await migrator.MigrateAsync(previous);
        Assert.DoesNotContain(boundary,await db.Database.GetAppliedMigrationsAsync());
        Assert.False(await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_constraint WHERE conname={"fk_p0_sale_items_sale"}) AS \"Value\"").SingleAsync());
        await migrator.MigrateAsync();
        Assert.Equal(initial,(await db.Database.GetAppliedMigrationsAsync()).ToArray());
        Assert.True(await db.Database.SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_constraint WHERE conname={"fk_p0_sale_items_sale"} AND convalidated) AS \"Value\"").SingleAsync());
    }

    [Fact]
    public async Task CanonicalPermissionCatalog_SeedsTwice_OnMigratedPostgres()
    {
        using var db = CreateContext();
        await OticaSaas.Api.Security.PermissionCatalogSeed.SeedPermissionsAsync(
            db, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        var first = await db.Permissions.AsNoTracking().OrderBy(p => p.Code)
            .Select(p => new { p.Id, p.Code }).ToListAsync();
        Assert.Contains(first, p => p.Code == "dashboard.kpi.cash_balance.view");
        await OticaSaas.Api.Security.PermissionCatalogSeed.SeedPermissionsAsync(
            db, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        var second = await db.Permissions.AsNoTracking().OrderBy(p => p.Code)
            .Select(p => new { p.Id, p.Code }).ToListAsync();
        Assert.Equal(first, second);
    }
}
