using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Api.Middleware;

public sealed class TenantAccessValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;

    public TenantAccessValidationMiddleware(RequestDelegate next, IMemoryCache cache)
    {
        _next = next;
        _cache = cache;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // 1. Bypass check for administrative, documentation, and webhook paths
        if (context.Request.Path.StartsWithSegments("/admin-saas", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments("/api/admin-saas", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // 2. Bypass check for essential routes (Auth, Payment Webhooks, Block Info)
        if (IsBypassedRoute(path, context.Request.Method))
        {
            await _next(context);
            return;
        }

        // 3. Resolve Tenant ID da requisição autenticada
        Guid? tenantId = null;
        try
        {
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                tenantId = Security.TenantUserResolver.GetTenantId(context.User, context.Request.Headers);

                // AUDITORIA E SEGURANÇA MULTI-TENANT: Detectar incompatibilidade entre X-Tenant-Id header e o JWT
                const string tenantHeaderName = "X-Tenant-Id";
                if (context.Request.Headers.TryGetValue(tenantHeaderName, out var headerVals))
                {
                    if (headerVals.Count != 1 || !Guid.TryParse(headerVals.FirstOrDefault(), out var headerTenantId) || headerTenantId != tenantId)
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";
                        var mismatchPayload = new
                        {
                            code = "TENANT_CONTEXT_MISMATCH",
                            message = "VIOLAÇÃO DE SEGURANÇA: O cabeçalho X-Tenant-Id informado não corresponde ao Tenant autenticado no token JWT."
                        };
                        await context.Response.WriteAsync(JsonSerializer.Serialize(mismatchPayload));
                        return;
                    }
                }
            }
        }
        catch
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (tenantId == null || tenantId == Guid.Empty)
        {
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            await _next(context);
            return;
        }

        // 4. Retrieve Tenant status with caching (5 minutes lifespan)
        var cacheKey = $"tenant-access-{tenantId}";
        if (!_cache.TryGetValue(cacheKey, out TenantAccessInfo? accessInfo))
        {
            using (var scope = context.RequestServices.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var tenant = await dbContext.Tenants
                    .AsNoTracking()
                    .Where(t => t.Id == tenantId)
                    .Select(t => new TenantAccessInfo 
                    { 
                        Status = t.Status, 
                        SubscriptionStatus = t.SubscriptionStatus,
                        AccessRestrictionMode = t.AccessRestrictionMode
                    })
                    .FirstOrDefaultAsync();

                if (tenant != null)
                {
                    accessInfo = tenant;
                }
                else
                {
                    accessInfo = new TenantAccessInfo { Status = "not_found", SubscriptionStatus = "not_found", AccessRestrictionMode = "blocked" };
                }

                _cache.Set(cacheKey, accessInfo, TimeSpan.FromMinutes(5));
            }
        }

        // 5. Enforce Access Rules based on Tenant status and restriction mode
        if (accessInfo != null)
        {
            var status = accessInfo.Status?.ToLowerInvariant();
            var subStatus = accessInfo.SubscriptionStatus?.ToLowerInvariant();
            var restrictionMode = accessInfo.AccessRestrictionMode?.ToLowerInvariant();

            // Blocked or Suspended tenants/subscriptions are blocked completely
            if (status == "blocked" || status == "suspended" || subStatus == "suspended" || subStatus == "canceled" || restrictionMode == "blocked")
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";

                var responsePayload = new
                {
                    code = "TENANT_ACCESS_BLOCKED",
                    status = status ?? subStatus,
                    message = "O acesso à sua conta da ótica está bloqueado por motivos administrativos ou pendências financeiras. Regularize seus pagamentos ou entre em contato com o suporte."
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(responsePayload));
                return;
            }

            // ReadOnly Mode: Block write requests (POST, PUT, DELETE, PATCH)
            if (restrictionMode == "readonly" || subStatus == "graceperiod")
            {
                var method = context.Request.Method.ToUpperInvariant();
                if (method == "POST" || method == "PUT" || method == "DELETE" || method == "PATCH")
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";

                    var responsePayload = new
                    {
                        code = "TENANT_READ_ONLY",
                        status = "readonly",
                        message = "Sua conta da ótica está em modo de carência (Somente Leitura) devido a pendências de faturamento. Regularize suas cobranças para voltar a salvar ou editar dados."
                    };

                    await context.Response.WriteAsync(JsonSerializer.Serialize(responsePayload));
                    return;
                }

                context.Response.Headers["X-Tenant-Billing-Warning"] = "grace_period";
            }

            // Overdue warning injection (Access is still active, but alert is shown)
            if (status == "overdue" || subStatus == "past_due" || subStatus == "overdue")
            {
                context.Response.Headers["X-Tenant-Billing-Warning"] = "delinquent";
            }

            // Trust Release header injection
            if (subStatus == "trustrelease")
            {
                context.Response.Headers["X-Tenant-Trust-Release"] = "true";
            }
        }

        await _next(context);
    }

    private static bool IsBypassedRoute(string path, string method)
    {
        var normalized = path.TrimEnd('/').ToLowerInvariant();
        // Identity and payment recovery endpoints keep their own authorization.
        if (HttpMethods.IsGet(method))
            return normalized is "/auth/me" or "/auth/me/effective-access"
                or "/api/tenants/block-info" or "/finance/subscriptions"
                or "/finance/subscription-invoices"
                || normalized.StartsWith("/finance/subscription-invoices/", StringComparison.Ordinal);
        if (HttpMethods.IsPost(method))
            return normalized is "/auth/login" or "/auth/logout" or "/auth/refresh"
                or "/auth/signup-v2" or "/payments/webhook" or "/payments/callback";
        return false;
    }

}

public sealed class TenantAccessInfo
{
    public string Status { get; set; } = "active";
    public string SubscriptionStatus { get; set; } = "active";
    public string AccessRestrictionMode { get; set; } = "FullAccess";
}
