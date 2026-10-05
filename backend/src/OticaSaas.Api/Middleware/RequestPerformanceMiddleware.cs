using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;

namespace OticaSaas.Api.Middleware;

public sealed class RequestPerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestPerformanceMiddleware> _logger;

    public RequestPerformanceMiddleware(RequestDelegate next, ILogger<RequestPerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var timer = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            timer.Stop();
            var elapsedMs = timer.ElapsedMilliseconds;

            if (elapsedMs > 1500)
            {
                Guid? userId = null;
                Guid? tenantId = null;

                if (context.User?.Identity?.IsAuthenticated == true)
                {
                    try
                    {
                        userId = TenantUserResolver.GetUserId(context.User);
                    }
                    catch { }

                    try
                    {
                        tenantId = TenantUserResolver.GetTenantId(context.User, context.Request.Headers);
                    }
                    catch { }
                }

                if (tenantId == null && context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader))
                {
                    if (Guid.TryParse(tenantHeader.FirstOrDefault(), out var tId))
                    {
                        tenantId = tId;
                    }
                }

                var correlationId = context.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();

                _logger.LogWarning(
                    "Slow request detected. Duration: {DurationMs}ms. Path: {Path}. Method: {Method}. CorrelationId: {CorrelationId}. TenantId: {TenantId}. UserId: {UserId}. StatusCode: {StatusCode}",
                    elapsedMs,
                    context.Request.Path.Value ?? "",
                    context.Request.Method,
                    correlationId,
                    tenantId,
                    userId,
                    context.Response.StatusCode);
            }
        }
    }
}
