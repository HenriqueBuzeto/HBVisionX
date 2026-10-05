using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireActiveCashSessionAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;
        var user = httpContext.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var dbContext = httpContext.RequestServices.GetRequiredService<AppDbContext>();

        var tenantId = TenantUserResolver.GetTenantId(user, httpContext.Request.Headers);
        var userId = TenantUserResolver.GetUserId(user);

        Guid? branchId = null;
        if (httpContext.Request.Headers.TryGetValue("X-Branch-Id", out var branchHeaderValue) &&
            Guid.TryParse(branchHeaderValue.FirstOrDefault(), out var parsedBranchId))
        {
            branchId = parsedBranchId;
        }

        var query = dbContext.CashSessions
            .Where(cs => cs.TenantId == tenantId && cs.Status == "open");

        if (branchId.HasValue)
        {
            query = query.Where(cs => cs.BranchId == branchId.Value);
        }
        else
        {
            var userIdStr = userId.ToString();
            query = query.Where(cs => cs.OperatorUserId == userIdStr);
        }

        var hasActiveSession = await query.AnyAsync(context.HttpContext.RequestAborted);

        if (!hasActiveSession)
        {
            context.Result = new BadRequestObjectResult(new 
            { 
                message = "Não há caixa aberto para este operador/terminal nesta filial. Abra o caixa antes de realizar esta operação." 
            });
            return;
        }

        await next();
    }
}
