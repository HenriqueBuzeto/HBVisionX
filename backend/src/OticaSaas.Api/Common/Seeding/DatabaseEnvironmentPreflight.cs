using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace OticaSaas.Api.Common.Seeding;

public static class DatabaseEnvironmentPreflight
{
    public const string AuthorizedDatabaseName = "hbvx_gate09_e2e";
    public const string AuthorizedRestoreDatabaseName = "hbvx_gate10c_restore";

    public static async Task ValidateIsolationAndOwnershipAsync(
        string connectionString, 
        string environmentName, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("PREFLIGHT_FAIL_CLOSED: Connection string vazia ou nula não é permitida.");
        }

        if (string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("PREFLIGHT_FAIL_CLOSED: Execução proibida em ambiente Production.");
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var configuredDb = builder.Database?.Trim().ToLowerInvariant() ?? string.Empty;

        // Regra permanente estrita de preservação
        if (configuredDb.Contains("otica_dev") || configuredDb.Contains("prod"))
        {
            throw new InvalidOperationException(
                $"PREFLIGHT_FAIL_CLOSED: Destino proibido detectado na connection string: '{configuredDb}'. " +
                $"O banco otica_dev e bases de produção estão TERMINANTEMENTE BLOQUEADOS.");
        }

        var isAuthorized = string.Equals(configuredDb, AuthorizedDatabaseName, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(configuredDb, AuthorizedRestoreDatabaseName, StringComparison.OrdinalIgnoreCase);

        if (!isAuthorized)
        {
            throw new InvalidOperationException(
                $"PREFLIGHT_FAIL_CLOSED: Base configurada '{configuredDb}' é diferente das bases exclusivas autorizadas ('{AuthorizedDatabaseName}', '{AuthorizedRestoreDatabaseName}').");
        }

        // Validação ativa da conexão física aberta
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT current_database(), current_user;";
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("PREFLIGHT_FAIL_CLOSED: Falha ao consultar metadados da conexão aberta.");
        }

        var actualDb = reader.GetString(0);
        var actualUser = reader.GetString(1);

        var isActualAuthorized = string.Equals(actualDb, AuthorizedDatabaseName, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(actualDb, AuthorizedRestoreDatabaseName, StringComparison.OrdinalIgnoreCase);

        if (!isActualAuthorized)
        {
            throw new InvalidOperationException(
                $"PREFLIGHT_FAIL_CLOSED: Conexão física aberta apontou para '{actualDb}', mas as bases autorizadas são ('{AuthorizedDatabaseName}', '{AuthorizedRestoreDatabaseName}'). Execução bloqueada.");
        }

        if (actualDb.Contains("otica_dev") || actualDb.Contains("prod"))
        {
            throw new InvalidOperationException(
                $"PREFLIGHT_FAIL_CLOSED: Tentativa de operar contra base protegida '{actualDb}'. Execução bloqueada imediatamente.");
        }
    }
}

