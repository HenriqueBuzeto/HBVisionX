using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Common;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("discount-approvals")]
public sealed class DiscountApprovalController(AppDbContext db,IPermissionEngine permissions,IBranchAccessService scope,DiscountResolverService resolver) : ControllerBase
{
    [HttpPost("approve")]
    [RequirePermission(Permissions.Sales.DiscountApply)]
    public Task<IActionResult> Approve([FromBody] DecisionRequest request,CancellationToken ct)=>Decide(request,true,ct);
    [HttpPost("reject")]
    [RequirePermission(Permissions.Sales.DiscountApply)]
    public Task<IActionResult> Reject([FromBody] DecisionRequest request,CancellationToken ct)=>Decide(request,false,ct);

    private async Task<IActionResult> Decide(DecisionRequest request,bool approved,CancellationToken ct)
    {
        var tenant=TenantUserResolver.GetTenantId(User,Request.Headers);
        var actor=TenantUserResolver.GetUserId(User);
        if(request.SaleId==Guid.Empty || request.DiscountTableRuleId==Guid.Empty || string.IsNullOrWhiteSpace(request.ManagerIdentifier) ||
           string.IsNullOrWhiteSpace(request.Password) || request.Password.Length>256 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length>500)
            return BadRequest(new {message="Venda, regra, credenciais e motivo são obrigatórios."});
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        // Serialize attempts per requesting operator across application replicas.
        await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE tenant_id={tenant} AND id={actor} FOR UPDATE").AsNoTracking().ToListAsync(ct);
        var now=DateTimeOffset.UtcNow;
        if(await db.SecurityAuditEvents.CountAsync(e=>e.TenantId==tenant && e.CorrelationId==actor && e.EventName=="DISCOUNT_APPROVAL_ATTEMPT" && e.CreatedAt>now.AddMinutes(-15),ct)>=5)
            return StatusCode(429,new{message="Limite de tentativas atingido. Aguarde antes de tentar novamente."});
        db.SecurityAuditEvents.Add(new SecurityAuditEvent{Id=Guid.NewGuid(),TenantId=tenant,CorrelationId=actor,EventName="DISCOUNT_APPROVAL_ATTEMPT",IpAddress=HttpContext.Connection.RemoteIpAddress?.ToString()??"unknown",UserAgent="",Severity="info",CreatedAt=now});
        await db.SaveChangesAsync(ct);
        var sale=(await db.Sales.FromSqlInterpolated($"SELECT * FROM sales WHERE tenant_id={tenant} AND id={request.SaleId} AND deleted_at IS NULL FOR UPDATE").ToListAsync(ct)).SingleOrDefault();
        if(sale==null || sale.Status!="draft" || sale.SellerUserId!=actor || !await scope.IsBranchAllowedAsync(tenant,actor,sale.BranchId,ct))
        {await tx.CommitAsync(ct);return NotFound();}
        var identifier=request.ManagerIdentifier.Trim().ToLowerInvariant();
        var managers=await db.Users.AsNoTracking().Where(u=>u.TenantId==tenant && u.DeletedAt==null && !u.IsLocked && u.Status=="active" && (u.Email.ToLower()==identifier || (u.InternalCode!=null && u.InternalCode.ToLower()==identifier))).ToListAsync(ct);
        var manager=managers.Count==1?managers[0]:null;
        if(manager==null || manager.Id==actor || manager.MfaEnabled || !PasswordHasher.Verify(request.Password,manager.PasswordHash))
        {await tx.CommitAsync(ct);return StatusCode(403,new{message="Aprovação gerencial não autorizada."});}
        var decision=await permissions.EvaluateAsync(tenant,manager.Id,Permissions.Sales.DiscountOverride,EnforcementMode.Enforced,ct);
        if(!decision.Allowed || decision.ShadowModeWouldDeny || !await scope.IsBranchAllowedAsync(tenant,manager.Id,sale.BranchId,ct))
        {await tx.CommitAsync(ct);return StatusCode(403,new{message="Aprovação gerencial não autorizada."});}
        var rule=(await resolver.ResolveAsync(tenant,new DiscountResolverRequest{CustomerId=sale.CustomerId},ct)).EffectiveDiscount;
        if(rule==null || rule.DiscountRuleId!=request.DiscountTableRuleId || rule.DiscountTableId!=request.DiscountTableId || rule.DiscountValue!=request.DiscountAmount || rule.DiscountType!=request.DiscountType)
        {await tx.CommitAsync(ct);return BadRequest(new{message="A regra comercial foi alterada ou não se aplica à venda."});}
        var log=new DiscountApprovalLog{Id=Guid.NewGuid(),TenantId=tenant,BranchId=sale.BranchId,SaleId=sale.Id,DiscountTableRuleId=rule.DiscountRuleId,
            DiscountTableId=rule.DiscountTableId,ApprovedByUserId=manager.Id,RequestedByUserId=actor,Approved=approved,ApprovedAt=now,CreatedAt=now,
            ApprovalReason=approved?request.Reason:null,RejectionReason=approved?null:request.Reason,DiscountAmount=rule.DiscountValue,DiscountType=rule.DiscountType,CreatedBy=actor};
        db.DiscountApprovalLogs.Add(log);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return Ok(new{approvalId=log.Id,approved,approvedByUserId=manager.Id,expiresAt=now.AddMinutes(15)});
    }
    public sealed record DecisionRequest(Guid SaleId,Guid DiscountTableRuleId,Guid DiscountTableId,decimal DiscountAmount,string DiscountType,string ManagerIdentifier,string Password,string Reason);
}
