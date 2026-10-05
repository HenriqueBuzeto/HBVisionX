using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Discovery.Services;

public sealed class ColumnProfilingService : IColumnProfilingService
{
    private static readonly Regex CpfRegex = new(@"^\d{3}\.?\d{3}\.?\d{3}-?\d{2}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<List<ColumnProfile>> ProfileTableAsync(
        string connectionString,
        string schemaName,
        string tableName,
        List<DiscoveredColumn> columns,
        CancellationToken cancellationToken)
    {
        var profiles = new List<ColumnProfile>();

        using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        // Fetch row count
        long totalRows = 0;
        using (var cmdCount = conn.CreateCommand())
        {
            cmdCount.CommandText = $"SELECT COUNT(*) FROM \"{schemaName}\".\"{tableName}\";";
            var countVal = await cmdCount.ExecuteScalarAsync(cancellationToken);
            if (countVal != null) totalRows = Convert.ToInt64(countVal);
        }

        if (totalRows == 0)
        {
            foreach (var col in columns)
            {
                profiles.Add(new ColumnProfile(
                    ColumnName: col.ColumnName,
                    NullPercentage: 100.0,
                    DistinctCount: 0,
                    MinValue: null,
                    MaxValue: null,
                    AverageLength: 0,
                    PatternClassification: "Unknown",
                    ContainsSensitiveData: false
                ));
            }
            return profiles;
        }

        foreach (var col in columns)
        {
            long nullCount = 0;
            long distinctCount = 0;
            string? minVal = null;
            string? maxVal = null;
            double avgLen = 0;
            string pattern = "Unknown";
            bool isSensitive = false;

            // 1. Check Nulls
            using (var cmdNull = conn.CreateCommand())
            {
                cmdNull.CommandText = $"SELECT COUNT(*) FROM \"{schemaName}\".\"{tableName}\" WHERE \"{col.ColumnName}\" IS NULL;";
                var nullVal = await cmdNull.ExecuteScalarAsync(cancellationToken);
                if (nullVal != null) nullCount = Convert.ToInt64(nullVal);
            }

            // 2. Check Distinct & Min/Max (Only for reasonable column types)
            var dtype = col.DataType.ToLowerInvariant();
            bool isSupportedForAnalysis = dtype.Contains("char") || dtype.Contains("text") || dtype.Contains("int") || dtype.Contains("date") || dtype.Contains("numeric");

            if (isSupportedForAnalysis)
            {
                try
                {
                    using var cmdStats = conn.CreateCommand();
                    cmdStats.CommandText = $@"
                        SELECT COUNT(DISTINCT ""{col.ColumnName}""), 
                               MIN(""{col.ColumnName}""::text), 
                               MAX(""{col.ColumnName}""::text),
                               AVG(LENGTH(""{col.ColumnName}""::text))
                        FROM ""{schemaName}"".""{tableName}""
                        WHERE ""{col.ColumnName}"" IS NOT NULL;";
                    
                    using var statsReader = await cmdStats.ExecuteReaderAsync(cancellationToken);
                    if (await statsReader.ReadAsync(cancellationToken))
                    {
                        distinctCount = statsReader.IsDBNull(0) ? 0 : statsReader.GetInt64(0);
                        try
                        {
                            minVal = statsReader.IsDBNull(1) ? null : statsReader.GetValue(1)?.ToString();
                        }
                        catch { }
                        try
                        {
                            maxVal = statsReader.IsDBNull(2) ? null : statsReader.GetValue(2)?.ToString();
                        }
                        catch { }
                        avgLen = statsReader.IsDBNull(3) ? 0 : Convert.ToDouble(statsReader.GetValue(3));
                    }
                }
                catch
                {
                    // Fail gracefully for complex types
                }
            }

            // 3. Classification & Sensitive Data Detection (Pattern matching against a small sample of values)
            if (totalRows > 0 && (col.DataType.Contains("char") || col.DataType.Contains("text")))
            {
                var samples = new List<string>();
                using (var cmdSample = conn.CreateCommand())
                {
                    cmdSample.CommandText = $"SELECT \"{col.ColumnName}\"::text FROM \"{schemaName}\".\"{tableName}\" WHERE \"{col.ColumnName}\" IS NOT NULL LIMIT 50;";
                    using var sampleReader = await cmdSample.ExecuteReaderAsync(cancellationToken);
                    while (await sampleReader.ReadAsync(cancellationToken))
                    {
                        try
                        {
                            var sVal = sampleReader.IsDBNull(0) ? null : sampleReader.GetValue(0)?.ToString();
                            if (!string.IsNullOrWhiteSpace(sVal)) samples.Add(sVal);
                        }
                        catch { }
                    }
                }

                // Match patterns
                int cpfMatches = samples.Count(s => CpfRegex.IsMatch(s.Trim()));
                int emailMatches = samples.Count(s => EmailRegex.IsMatch(s.Trim()));
                int phoneMatches = samples.Count(s => s.Length >= 8 && s.Length <= 15 && s.All(c => char.IsDigit(c) || c == '(' || c == ')' || c == '-' || c == ' ' || c == '+'));

                if (cpfMatches > samples.Count * 0.5 && samples.Count > 0)
                {
                    pattern = "CPF";
                    isSensitive = true;
                }
                else if (emailMatches > samples.Count * 0.5 && samples.Count > 0)
                {
                    pattern = "Email";
                    isSensitive = true;
                }
                else if (phoneMatches > samples.Count * 0.5 && samples.Count > 0)
                {
                    pattern = "Phone";
                    isSensitive = true;
                }

                // Simple check based on column name
                var colLower = col.ColumnName.ToLowerInvariant();
                if (colLower.Contains("cpf") || colLower.Contains("cnpj") || colLower.Contains("documento"))
                {
                    pattern = colLower.Contains("cnpj") ? "CNPJ" : "CPF";
                    isSensitive = true;
                }
                else if (colLower.Contains("email") || colLower.Contains("mail"))
                {
                    pattern = "Email";
                    isSensitive = true;
                }
                else if (colLower.Contains("fone") || colLower.Contains("telefone") || colLower.Contains("celular") || colLower.Contains("whatsapp"))
                {
                    pattern = "Phone";
                    isSensitive = true;
                }
            }

            // LGPD: Mask sensitive data values in memory
            if (isSensitive)
            {
                minVal = minVal != null ? "***" : null;
                maxVal = maxVal != null ? "***" : null;
            }

            double nullPct = totalRows > 0 ? (double)nullCount / totalRows * 100.0 : 100.0;

            profiles.Add(new ColumnProfile(
                ColumnName: col.ColumnName,
                NullPercentage: Math.Round(nullPct, 2),
                DistinctCount: distinctCount,
                MinValue: minVal,
                MaxValue: maxVal,
                AverageLength: Math.Round(avgLen, 2),
                PatternClassification: pattern,
                ContainsSensitiveData: isSensitive
            ));
        }

        return profiles;
    }
}
