using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OticaSaas.Api.Middleware;

public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly ConcurrentDictionary<string, List<DateTimeOffset>> _requestTimes = new();

    public RateLimitingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

        bool isSensitive = path.Contains("/auth/login") || 
                            path.Contains("/auth/mfa") || 
                            path.Contains("/auth/forgot-password") || 
                            path.Contains("/auth/reset-password") || 
                            path.Contains("/auth/refresh") ||
                            path.Contains("/api/auth/login") || 
                            path.Contains("/api/auth/mfa") || 
                            path.Contains("/api/auth/forgot-password") || 
                            path.Contains("/api/auth/reset-password") || 
                            path.Contains("/api/auth/refresh");

        if (isSensitive)
        {
            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
            var key = $"{ip}:{path}";

            // Try to extract email if it's a login request
            if (path.Contains("/login") && context.Request.ContentLength > 0)
            {
                try
                {
                    context.Request.EnableBuffering();
                    using (var reader = new StreamReader(context.Request.Body, leaveOpen: true))
                    {
                        var body = await reader.ReadToEndAsync();
                        context.Request.Body.Position = 0;
                        
                        using (var doc = JsonDocument.Parse(body))
                        {
                            if (doc.RootElement.TryGetProperty("email", out var emailProp) ||
                                doc.RootElement.TryGetProperty("Email", out emailProp))
                            {
                                var email = emailProp.GetString()?.Trim().ToLowerInvariant() ?? string.Empty;
                                if (!string.IsNullOrEmpty(email))
                                {
                                    key = $"{ip}:{path}:{email}";
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Ignore parsing errors, fallback to IP+path
                }
            }

            var now = DateTimeOffset.UtcNow;
            var timestamps = _requestTimes.GetOrAdd(key, _ => new List<DateTimeOffset>());

            lock (timestamps)
            {
                timestamps.RemoveAll(t => t < now.AddMinutes(-1));

                if (timestamps.Count >= 10)
                {
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.ContentType = "application/json";
                    context.Response.WriteAsync("{\"message\": \"Muitas requisicoes. Por favor, tente novamente em um minuto.\"}").Wait();
                    return;
                }

                timestamps.Add(now);
            }
        }

        await _next(context);
    }
}
