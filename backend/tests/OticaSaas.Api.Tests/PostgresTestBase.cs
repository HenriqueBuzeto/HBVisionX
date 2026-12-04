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
                _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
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

        // Ensure credit subsystem tables exist (idempotent DDL in case migration did not generate table DDL)
        await context.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS customer_credit_profiles (
                id uuid NOT NULL PRIMARY KEY,
                tenant_id uuid NOT NULL,
                customer_id uuid NOT NULL,
                approved_credit_limit numeric NOT NULL DEFAULT 0,
                cached_current_exposure numeric NOT NULL DEFAULT 0,
                cached_reserved_exposure numeric NOT NULL DEFAULT 0,
                score integer NOT NULL DEFAULT 500,
                model_version text NOT NULL DEFAULT 'v1.0',
                risk_class integer NOT NULL DEFAULT 1,
                status integer NOT NULL DEFAULT 1,
                last_evaluated_at timestamp with time zone NULL,
                next_review_due_date timestamp with time zone NULL,
                version bytea NOT NULL DEFAULT '\x0000000000000001'::bytea,
                created_at timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                updated_at timestamp with time zone NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_customer_credit_profiles_tenant_id_customer_id ON customer_credit_profiles (tenant_id, customer_id);

            CREATE TABLE IF NOT EXISTS customer_credit_policies (
                id uuid NOT NULL PRIMARY KEY,
                tenant_id uuid NOT NULL,
                branch_id uuid NULL,
                policy_name text NOT NULL DEFAULT '',
                policy_version text NOT NULL DEFAULT '1.0',
                effective_from timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                effective_to timestamp with time zone NULL,
                max_overdue_days_before_block integer NOT NULL DEFAULT 15,
                max_overdue_amount_before_block numeric NOT NULL DEFAULT 100.00,
                max_utilization_percent numeric NOT NULL DEFAULT 100.00,
                min_score_for_automatic_approval integer NOT NULL DEFAULT 600,
                manual_review_score_threshold integer NOT NULL DEFAULT 400,
                default_credit_limit numeric NOT NULL DEFAULT 1000.00,
                maximum_automatic_limit numeric NOT NULL DEFAULT 5000.00,
                review_interval_days integer NOT NULL DEFAULT 90,
                allow_exception_request boolean NOT NULL DEFAULT true,
                priority_order integer NOT NULL DEFAULT 1,
                is_active boolean NOT NULL DEFAULT true,
                version bytea NOT NULL DEFAULT '\x0000000000000001'::bytea,
                created_at timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS customer_credit_reservations (
                id uuid NOT NULL PRIMARY KEY,
                tenant_id uuid NOT NULL,
                customer_id uuid NOT NULL,
                branch_id uuid NULL,
                credit_profile_id uuid NOT NULL,
                sale_draft_id text NOT NULL DEFAULT '',
                idempotency_key text NOT NULL DEFAULT '',
                reserved_amount numeric NOT NULL DEFAULT 0,
                status integer NOT NULL DEFAULT 1,
                reserved_at timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                expires_at timestamp with time zone NOT NULL,
                converted_at timestamp with time zone NULL,
                released_at timestamp with time zone NULL,
                converted_receivable_id uuid NULL,
                approval_request_id uuid NULL,
                version bytea NOT NULL DEFAULT '\x0000000000000001'::bytea
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ix_customer_credit_reservations_tenant_id_idempotency_key ON customer_credit_reservations (tenant_id, idempotency_key);
            CREATE INDEX IF NOT EXISTS ix_customer_credit_reservations_tenant_customer_status ON customer_credit_reservations (tenant_id, customer_id, status);

            CREATE TABLE IF NOT EXISTS customer_credit_limit_revisions (
                id uuid NOT NULL PRIMARY KEY,
                tenant_id uuid NOT NULL,
                customer_id uuid NOT NULL,
                credit_profile_id uuid NOT NULL,
                previous_limit numeric NOT NULL DEFAULT 0,
                new_limit numeric NOT NULL DEFAULT 0,
                change_reason text NOT NULL DEFAULT '',
                origin text NOT NULL DEFAULT 'SYSTEM',
                approval_request_id uuid NULL,
                approved_by_user_id text NULL,
                effective_at timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS customer_credit_score_logs (
                id uuid NOT NULL PRIMARY KEY,
                tenant_id uuid NOT NULL,
                customer_id uuid NOT NULL,
                credit_profile_id uuid NOT NULL,
                previous_score integer NOT NULL DEFAULT 0,
                new_score integer NOT NULL DEFAULT 0,
                risk_class integer NOT NULL DEFAULT 1,
                model_version text NOT NULL DEFAULT 'v1.0',
                inputs_snapshot_json text NOT NULL DEFAULT '{{}}',
                factors_json text NOT NULL DEFAULT '{{}}',
                evaluation_reason text NOT NULL DEFAULT '',
                evaluated_at timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            -- Ensure sale_payments method check constraint includes gift_card/giftcard
            ALTER TABLE sale_payments DROP CONSTRAINT IF EXISTS ck_sale_payments_method_valid;
            ALTER TABLE sale_payments ADD CONSTRAINT ck_sale_payments_method_valid CHECK (method IN ('pix','cash','card','transfer','boleto','other','gift_card','giftcard'));
        ");
    }

    private static readonly System.Text.RegularExpressions.Regex AuthorizedTempDbRegex =
        new(@"^otica_test_[0-9a-f]{32}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    internal static bool IsAuthorizedTemporaryDatabaseForDrop(string? dbName, string? expectedDbName, string? host)
    {
        if (string.IsNullOrWhiteSpace(dbName) || string.IsNullOrWhiteSpace(expectedDbName) || string.IsNullOrWhiteSpace(host))
            return false;

        var normalizedHost = host.Trim();
        if (!normalizedHost.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            !normalizedHost.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!string.Equals(dbName, expectedDbName, StringComparison.Ordinal))
            return false;

        return AuthorizedTempDbRegex.IsMatch(dbName);
    }

    public async Task DisposeAsync()
    {
        if (_postgresContainer != null)
        {
            await _postgresContainer.DisposeAsync();
        }
        else if (_isFallback && !string.IsNullOrEmpty(_fallbackDbName))
        {
            const string authorizedHost = "localhost";
            if (!IsAuthorizedTemporaryDatabaseForDrop(_fallbackDbName, _fallbackDbName, authorizedHost))
            {
                Console.Error.WriteLine($"[PostgresTestBase] Fail-closed: refusing to drop unauthorized database '{_fallbackDbName}'.");
                return;
            }

            try
            {
                // Clear only the pool associated with the temporary database being dropped
                using (var tempPoolConn = new NpgsqlConnection(_connectionString))
                {
                    NpgsqlConnection.ClearPool(tempPoolConn);
                }

                var masterConnStr = $"Host={authorizedHost};Port=5432;Database=postgres;Username=postgres;Password=otica";
                using var conn = new NpgsqlConnection(masterConnStr);
                await conn.OpenAsync();

                Exception? lastError = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    var killConnSql = @"
                        SELECT pg_terminate_backend(pg_stat_activity.pid)
                        FROM pg_stat_activity
                        WHERE pg_stat_activity.datname = @dbName
                          AND pid <> pg_backend_pid();";
                    using (var killCmd = new NpgsqlCommand(killConnSql, conn))
                    {
                        killCmd.Parameters.AddWithValue("dbName", _fallbackDbName);
                        await killCmd.ExecuteNonQueryAsync();
                    }

                    try
                    {
                        var safeIdent = _fallbackDbName.Replace("\"", "\"\"");
                        using var dropCmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{safeIdent}\";", conn);
                        await dropCmd.ExecuteNonQueryAsync();
                        lastError = null;
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastError = ex;
                        if (attempt < 2)
                            await Task.Delay(150);
                    }
                }

                if (lastError != null)
                {
                    Console.Error.WriteLine($"[PostgresTestBase] Teardown warning: failed to drop '{_fallbackDbName}' after 3 attempts: {lastError.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[PostgresTestBase] Teardown error for '{_fallbackDbName}': {ex.Message}");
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
