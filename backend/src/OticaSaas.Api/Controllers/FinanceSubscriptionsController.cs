using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("finance/subscriptions")]
public sealed class FinanceSubscriptionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FinanceSubscriptionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<Subscription>> Get(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var subscription = await _dbContext.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (subscription == null)
        {
            return NotFound(new { message = "Assinatura não encontrada." });
        }

        return Ok(subscription);
    }

    [HttpPut]
    public async Task<ActionResult<Subscription>> Update([FromBody] UpdateSubscriptionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var subscription = await _dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (subscription == null)
        {
            return NotFound(new { message = "Assinatura não encontrada." });
        }

        subscription.PlanCode = request.PlanCode;
        subscription.MonthlyAmount = request.MonthlyAmount;
        subscription.Currency = request.Currency;
        subscription.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(subscription);
    }

    [HttpPost("{subscriptionId:guid}/cancel")]
    public async Task<ActionResult> Cancel(Guid subscriptionId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var subscription = await _dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (subscription == null)
        {
            return NotFound(new { message = "Assinatura não encontrada." });
        }

        subscription.Status = "cancelled";
        subscription.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Assinatura cancelada com sucesso." });
    }
}

public record UpdateSubscriptionRequest(string PlanCode, decimal MonthlyAmount, string Currency = "BRL");
