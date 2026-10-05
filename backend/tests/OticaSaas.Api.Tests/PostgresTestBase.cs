using System;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PostgresTestBase : IAsyncLifetime
{
    private PostgreSqlContainer? _postgresContainer;
    private string _connectionString = string.Empty;
    private string? _fallbackDbName;
    private bool _isFallback;

    public string ConnectionString => _connectionString;

    public async Task InitializeAsync()
    {
        // Check if Testcontainers can be skipped if local Postgres is active
        var masterConnStr = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=otica";
        bool localPostgresOk = false;
        try
        {
            using var testConn = new NpgsqlConnection(masterConnStr);
            await testConn.OpenAsync();
            localPostgresOk = true;
        }
        catch
        {
            localPostgresOk = false;
        }

        if (localPostgresOk)
        {
            _isFallback = true;
            _fallbackDbName = $"otica_test_{Guid.NewGuid():N}";
            using (var conn = new NpgsqlConnection(masterConnStr))
            {
                await conn.OpenAsync();
                using (var cmd = new NpgsqlCommand($"CREATE DATABASE {_fallbackDbName};", conn))
                {
                    await cmd.ExecuteNonQueryAsync();
                }
            }

            _connectionString = $"Host=localhost;Port=5432;Database={_fallbackDbName};Username=postgres;Password=otica";
        }
        else
        {
            try
            {
                // Attempt to start Postgres via Testcontainers
                _postgresContainer = new PostgreSqlBuilder()
                    .WithImage("postgres:16-alpine")
                    .WithDatabase("otica_test")
                    .WithUsername("postgres")
                    .WithPassword("otica")
                    .Build();

                await _postgresContainer.StartAsync();
                _connectionString = _postgresContainer.GetConnectionString();
                _isFallback = false;
            }
            catch (Exception)
            {
                _isFallback = true;
                _fallbackDbName = $"otica_test_{Guid.NewGuid():N}";
                using (var conn = new NpgsqlConnection(masterConnStr))
                {
                    await conn.OpenAsync();
                    using (var cmd = new NpgsqlCommand($"CREATE DATABASE {_fallbackDbName};", conn))
                    {
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                _connectionString = $"Host=localhost;Port=5432;Database={_fallbackDbName};Username=postgres;Password=otica";
            }
        }

        // Apply migrations
        using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (_postgresContainer != null)
        {
            await _postgresContainer.DisposeAsync();
        }
        else if (_isFallback && !string.IsNullOrEmpty(_fallbackDbName))
        {
            try
            {
                var masterConnStr = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=otica";
                using var conn = new NpgsqlConnection(masterConnStr);
                await conn.OpenAsync();
                
                // Terminate other connections to drop the database cleanly
                var killConnSql = $@"
                    SELECT pg_terminate_backend(pg_stat_activity.pid)
                    FROM pg_stat_activity
                    WHERE pg_stat_activity.datname = '{_fallbackDbName}'
                      AND pid <> pg_backend_pid();";
                using (var killCmd = new NpgsqlCommand(killConnSql, conn))
                {
                    await killCmd.ExecuteNonQueryAsync();
                }

                using (var dropCmd = new NpgsqlCommand($"DROP DATABASE {_fallbackDbName};", conn))
                {
                    await dropCmd.ExecuteNonQueryAsync();
                }
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connectionString, npgsqlOptionsAction: npgsqlOptions => 
            {
                npgsqlOptions.CommandTimeout(60); // Increase timeout for tests
            })
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .Options;

        return new AppDbContext(options);
    }

    public static async Task SeedRequiredRelationsAsync(AppDbContext context, Guid tenantId, Guid branchId, Guid? supplierId = null, Guid? productId = null)
    {
        // Check if Tenant exists
        var tenant = await context.Tenants.FindAsync(tenantId);
        if (tenant == null)
        {
            tenant = new OticaSaas.Domain.Entities.Tenant
            {
                Id = tenantId,
                Name = "Tenant Teste",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            context.Tenants.Add(tenant);
        }

        // Check if Branch exists
        var branch = await context.Branches.FindAsync(branchId);
        if (branch == null)
        {
            branch = new OticaSaas.Domain.Entities.Branch
            {
                Id = branchId,
                TenantId = tenantId,
                Name = "Filial Teste",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            context.Branches.Add(branch);
        }

        // Default Warehouse for tests that don't explicitly specify one (defaults to Guid.Empty in properties)
        var emptyWarehouse = await context.Warehouses.FindAsync(Guid.Empty);
        if (emptyWarehouse == null)
        {
            await context.SaveChangesAsync(); // Save tenant and branch before executing raw SQL
            await context.Database.ExecuteSqlRawAsync(
                "INSERT INTO warehouses (id, tenant_id, branch_id, name, type, is_active, created_at, updated_at) " +
                "VALUES ({0}, {1}, {2}, 'Default Test Warehouse', 'STANDARD', true, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP) " +
                "ON CONFLICT (id) DO NOTHING",
                Guid.Empty, tenantId, branchId);
        }

        // Check if Supplier exists
        if (supplierId.HasValue)
        {
            var supplier = await context.Suppliers.FindAsync(supplierId.Value);
            if (supplier == null)
            {
                supplier = new OticaSaas.Domain.Entities.Supplier
                {
                    Id = supplierId.Value,
                    TenantId = tenantId,
                    Name = "Fornecedor Teste"
                };
                context.Suppliers.Add(supplier);
            }
        }

        // Check if Product exists
        if (productId.HasValue)
        {
            var product = await context.Products.FindAsync(productId.Value);
            if (product == null)
            {
                product = new OticaSaas.Domain.Entities.Product
                {
                    Id = productId.Value,
                    TenantId = tenantId,
                    Name = "Produto Teste",
                    Sku = "SKU-TESTE",
                    ProductType = "accessory"
                };
                context.Products.Add(product);
            }
        }

        await context.SaveChangesAsync();
    }
}
