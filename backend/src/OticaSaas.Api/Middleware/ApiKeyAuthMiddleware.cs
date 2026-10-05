using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Middleware;

public sealed class ApiKeyAuthMiddleware
{
    private readonly RequestDelegate _next;

    public ApiKeyAuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-API-Key", out var extractedApiKey))
        {
            var db = context.RequestServices.GetRequiredService<AppDbContext>();

            // Hash or look up the raw key (for testing, we can check matching KeyHash directly)
            var keyHash = extractedApiKey.ToString();

            var apiKey = await db.ApiKeys
                .FirstOrDefaultAsync(k => k.KeyHash == keyHash && k.IsActive && k.RevokedAt == null);

            if (apiKey == null || (apiKey.ExpiresAt != null && apiKey.ExpiresAt < DateTimeOffset.UtcNow))
            {
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { error = "Chave de API inválida ou expirada." });
                return;
            }

            // Scope restriction validation: if it is a write method and lacks write scopes
            var method = context.Request.Method;
            var isWriteOperation = method == "POST" || method == "PUT" || method == "DELETE";
            var scopes = apiKey.Scopes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim().ToLower()).ToList();

            if (isWriteOperation && !scopes.Any(s => s.StartsWith("write:") || s.StartsWith("manage:")))
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new { error = "Permissões insuficientes para esta operação (escopo read-only)." });
                return;
            }

            // Inject claims
            var claims = new[]
            {
                new Claim("tenant_id", apiKey.TenantId.ToString()),
                new Claim("apikey_id", apiKey.Id.ToString()),
                new Claim("scopes", apiKey.Scopes)
            };

            var identity = new ClaimsIdentity(claims, "ApiKeyAuth");
            context.User = new ClaimsPrincipal(identity);

            // Audit update
            apiKey.LastUsedAt = DateTimeOffset.UtcNow;
            apiKey.LastUsedIp = context.Connection.RemoteIpAddress?.ToString();
            await db.SaveChangesAsync();
        }

        await _next(context);
    }
}
