using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;


namespace OticaSaas.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string CorrelationIdHeaderKey = "X-Correlation-ID";
    private const string CorrelationIdContextKey = "CorrelationId";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId;

        if (context.Request.Headers.TryGetValue(CorrelationIdHeaderKey, out var headerValue) &&
            !string.IsNullOrWhiteSpace(headerValue))
        {
            var rawId = headerValue.ToString();
            
            // Validation rules:
            // 1. Max 100 characters
            // 2. No line breaks (\r, \n)
            // 3. No control characters
            if (rawId.Length <= 100 &&
                !rawId.Contains('\n') &&
                !rawId.Contains('\r') &&
                !Regex.IsMatch(rawId, @"[\x00-\x1F\x7F]"))
            {
                correlationId = rawId;
            }
            else
            {
                correlationId = Guid.NewGuid().ToString();
            }
        }
        else
        {
            correlationId = Guid.NewGuid().ToString();
        }

        context.Items[CorrelationIdContextKey] = correlationId;
        context.Response.Headers[CorrelationIdHeaderKey] = correlationId;
        context.Response.Headers["X-Request-Id"] = context.TraceIdentifier;

        await _next(context);
    }
}
