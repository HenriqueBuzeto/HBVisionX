using Microsoft.EntityFrameworkCore.Diagnostics;
using System;
using System.Data.Common;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence;

public class SlowQueryInterceptor : DbCommandInterceptor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SlowQueryInterceptor> _logger;

    public SlowQueryInterceptor(IServiceProvider serviceProvider, ILogger<SlowQueryInterceptor> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        CheckSlowQuery(command, eventData);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        CheckSlowQuery(command, eventData);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    private void CheckSlowQuery(DbCommand command, CommandExecutedEventData eventData)
    {
        if (eventData.Duration.TotalMilliseconds > 500)
        {
            var sanitizedSql = MaskSensitiveData(command.CommandText);
            var durationMs = eventData.Duration.TotalMilliseconds;

            _logger.LogWarning("[SlowQuery] Query levou {DurationMs}ms. SQL: {Sql}", durationMs, sanitizedSql);

            // Log event in database via SystemErrorEvent in a fire-and-forget or background thread
            Task.Run(async () =>
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var errorEvent = new SystemErrorEvent
                    {
                        Id = Guid.NewGuid(),
                        Severity = "Warning",
                        Source = "SlowQueryDetector",
                        ExceptionType = "SlowQueryException",
                        MessageSanitized = $"Query lenta detectada ({durationMs:F1}ms): {sanitizedSql.Substring(0, Math.Min(sanitizedSql.Length, 150))}...",
                        StackTraceHash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Environment.StackTrace))),
                        CreatedAt = DateTimeOffset.UtcNow,
                        CorrelationId = Guid.NewGuid().ToString(),
                        TraceId = Guid.NewGuid().ToString(),
                        IsResolved = false
                    };

                    dbContext.SystemErrorEvents.Add(errorEvent);
                    await dbContext.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    // Evita loops infinitos de logging
                    Console.WriteLine($"[SlowQuery] Erro ao gravar evento de query lenta: {ex.Message}");
                }
            });
        }
    }

    private string MaskSensitiveData(string sql)
    {
        if (string.IsNullOrEmpty(sql)) return sql;

        // Mask emails
        sql = Regex.Replace(sql, @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}", "***@***.***");
        
        // Mask passwords/hashes
        sql = Regex.Replace(sql, @"password_hash\s*=\s*'[^']+'", "password_hash = '***'", RegexOptions.IgnoreCase);
        sql = Regex.Replace(sql, @"pin_hash\s*=\s*'[^']+'", "pin_hash = '***'", RegexOptions.IgnoreCase);
        sql = Regex.Replace(sql, @"supervisor_code_hash\s*=\s*'[^']+'", "supervisor_code_hash = '***'", RegexOptions.IgnoreCase);

        // Mask CPFs
        sql = Regex.Replace(sql, @"\b\d{3}\.\d{3}\.\d{3}-\d{2}\b", "***.***.***-**");
        sql = Regex.Replace(sql, @"\b\d{11}\b", "***********");

        // Mask CNPJs
        sql = Regex.Replace(sql, @"\b\d{2}\.\d{3}\.\d{3}/\d{4}-\d{2}\b", "**.***.***/****-**");

        return sql;
    }
}
