using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Billing;

public sealed class SubscriptionEnforcementMiddleware
{
    private readonly RequestDelegate _next;

    public SubscriptionEnforcementMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null)
        {
            await _next(context);
            return;
        }

        var authorize = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        if (authorize is null || authorize.Count == 0)
        {
            await _next(context);
            return;
        }

        if (context.User?.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        Guid tenantId;
        try
        {
            tenantId = TenantUserResolver.GetTenantId(context.User, context.Request.Headers);
        }
        catch
        {
            await _next(context);
            return;
        }

        var subscription = await dbContext.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (subscription is null)
        {
            await _next(context);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var graceActive = subscription.GraceUntil.HasValue && subscription.GraceUntil.Value > now;
        var status = (subscription.Status ?? string.Empty).Trim().ToLowerInvariant();

        if (status == "suspended" && !graceActive)
        {
            context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            context.Response.ContentType = "application/json";

            var payload = new
            {
                code = "subscription_suspended",
                message = "Assinatura suspensa por inadimplência.",
                billingUrl = "/financeiro/mensalidades"
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
            return;
        }

        await _next(context);
    }
}
