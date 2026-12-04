using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Api.Exceptions;

namespace OticaSaas.Api.Middleware;

public sealed class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IWebHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        _logger.LogError(exception, "Erro não tratado: {Message}. TraceId: {TraceId}", exception.Message, traceId);

        var problemDetails = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7807",
            Instance = context.Request.Path,
            TraceId = traceId
        };

        switch (exception)
        {
            case OticaSaas.Application.Services.FinancialPeriod.FinancialPeriodLockedException lockedEx:
                problemDetails.Title = "Competência Financeira Encerrada (Trava de Período)";
                problemDetails.Status = 423; // HTTP 423 Locked
                problemDetails.Detail = lockedEx.Message;
                problemDetails.Extensions = new Dictionary<string, object?>
                {
                    ["tenantId"] = lockedEx.TenantId,
                    ["branchId"] = lockedEx.BranchId,
                    ["competency"] = $"{lockedEx.Month:D2}/{lockedEx.Year}",
                    ["operation"] = lockedEx.Operation
                };
                break;

            case ValidationException validationEx:
                problemDetails.Title = "Erro de validação";
                problemDetails.Status = (int)HttpStatusCode.BadRequest;
                problemDetails.Detail = _env.IsDevelopment() ? validationEx.Message : "Um ou mais campos estão inválidos.";
                problemDetails.Extensions = new Dictionary<string, object?>
                {
                    ["errors"] = validationEx.Errors
                };
                break;

            case NotFoundException notFoundEx:
                problemDetails.Title = "Recurso não encontrado";
                problemDetails.Status = (int)HttpStatusCode.NotFound;
                problemDetails.Detail = _env.IsDevelopment() ? notFoundEx.Message : "O recurso solicitado não foi encontrado.";
                break;

            case ConflictException conflictEx:
                problemDetails.Title = "Conflito";
                problemDetails.Status = (int)HttpStatusCode.Conflict;
                problemDetails.Detail = _env.IsDevelopment() ? conflictEx.Message : "Conflito de dados. O recurso já existe.";
                break;

            case UnauthorizedAccessException:
                problemDetails.Title = "Não autorizado";
                problemDetails.Status = (int)HttpStatusCode.Unauthorized;
                problemDetails.Detail = "Você não tem permissão para acessar este recurso.";
                break;

            case DbUpdateException dbEx when dbEx.InnerException is PostgresException pgEx:
                problemDetails.Title = "Erro de banco de dados";
                problemDetails.Status = (int)HttpStatusCode.BadRequest;
                problemDetails.Detail = GetPostgresErrorDetails(pgEx);
                break;

            case DbUpdateException dbEx:
                problemDetails.Title = "Erro de banco de dados";
                problemDetails.Status = (int)HttpStatusCode.BadRequest;
                problemDetails.Detail = _env.IsDevelopment() ? dbEx.Message : "Erro ao salvar dados no banco.";
                break;

            default:
                problemDetails.Title = "Erro interno do servidor";
                problemDetails.Status = (int)HttpStatusCode.InternalServerError;
                problemDetails.Detail = _env.IsDevelopment() ? exception.Message : "Ocorreu um erro inesperado. Tente novamente mais tarde.";
                break;
        }

        context.Response.StatusCode = problemDetails.Status;
        context.Response.ContentType = "application/problem+json";

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, options));
    }

    private static string GetPostgresErrorDetails(PostgresException pgEx)
    {
        return pgEx.SqlState switch
        {
            "23505" => $"Violação de restrição única ({pgEx.ConstraintName}). Já existe um registro com este valor.",
            "23503" => $"Violação de chave estrangeira ({pgEx.ConstraintName}). Registro referenciado não existe.",
            "23502" => $"Violação de restrição não nula na coluna {pgEx.ColumnName}. Campo obrigatório está vazio.",
            "23514" => $"Violação de restrição de verificação ({pgEx.ConstraintName}). Valor inválido para o campo.",
            _ => $"Erro de banco de dados ({pgEx.SqlState}): {pgEx.MessageText}"
        };
    }
}

public sealed class ProblemDetails
{
    public string Type { get; set; } = "https://tools.ietf.org/html/rfc7807";
    public string Title { get; set; } = string.Empty;
    public int Status { get; set; }
    public string Detail { get; set; } = string.Empty;
    public string Instance { get; set; } = string.Empty;
    public string TraceId { get; set; } = string.Empty;
    public Dictionary<string, object?>? Extensions { get; set; }
}
