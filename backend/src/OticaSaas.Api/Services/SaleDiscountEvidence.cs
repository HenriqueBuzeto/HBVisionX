using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;
internal static class SaleDiscountEvidence
{
    public static async Task<bool> CheckAsync(AppDbContext db,Sale sale,Product product,DiscountResolverEffectiveDiscount effective,Guid? approver,decimal gross,decimal discount,CancellationToken ct)
    {
        var rule=await db.DiscountTableRules.AsNoTracking().SingleOrDefaultAsync(r=>r.TenantId==sale.TenantId && r.Id==effective.DiscountRuleId && r.DiscountTableId==effective.DiscountTableId && r.DeletedAt==null && r.Active,ct);
        if(rule==null || (rule.ProductId.HasValue && rule.ProductId!=product.Id) || (rule.ProductBrandId.HasValue && rule.ProductBrandId!=product.BrandId) || (rule.ProductCategoryId.HasValue && rule.ProductCategoryId!=product.CategoryId))return false;
        var rate=effective.DiscountValue??0;
        if(rate<0 || (effective.DiscountType=="percentage"&&rate>100))return false;
        decimal expected=effective.DiscountType switch{"percentage"=>decimal.Round(gross*rate/100m,2,MidpointRounding.AwayFromZero),"fixed_value"=>Math.Min(gross,rate),_=>-1m};
        if(expected!=discount)return false;
        if(!effective.RequiresApproval && !approver.HasValue)return true;
        var log=await db.DiscountApprovalLogs.AsNoTracking().Where(l=>l.TenantId==sale.TenantId && l.SaleId==sale.Id && l.BranchId==sale.BranchId &&
            l.RequestedByUserId==sale.SellerUserId && l.DiscountTableRuleId==effective.DiscountRuleId && l.DiscountTableId==effective.DiscountTableId && l.DeletedAt==null)
            .OrderByDescending(l=>l.ApprovedAt).ThenByDescending(l=>l.Id).FirstOrDefaultAsync(ct);
        return log!=null && log.Approved && log.ApprovedAt>DateTimeOffset.UtcNow.AddMinutes(-15) && log.ApprovedByUserId==approver &&
            approver.HasValue && approver!=sale.SellerUserId && log.DiscountAmount==effective.DiscountValue && log.DiscountType==effective.DiscountType &&
            await db.Users.AnyAsync(u=>u.TenantId==sale.TenantId && u.Id==approver && u.DeletedAt==null && !u.IsLocked && u.Status=="active",ct);
    }
}
