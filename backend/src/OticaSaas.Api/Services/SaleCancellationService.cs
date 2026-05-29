using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SaleCancellationService
{
    private readonly AppDbContext _dbContext;
    private readonly CommissionService _commissionService;
    private readonly AuditLogService _auditLogService;

    public SaleCancellationService(AppDbContext dbContext, CommissionService commissionService, AuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _commissionService = commissionService;
        _auditLogService = auditLogService;
    }

    public async Task<Sale> CancelAsync(Guid tenantId, Guid userId, Guid saleId, CancellationToken cancellationToken)
    {
        var sale = await _dbContext.Sales
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == saleId && x.DeletedAt == null, cancellationToken);

        if (sale is null) throw new InvalidOperationException("Venda não encontrada.");

        if (string.Equals(sale.Status, SaleStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            return sale;

        if (string.Equals(sale.Status, SaleStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Venda já finalizada não pode ser cancelada aqui.");

        var fromStatus = sale.Status;
        sale.Status = SaleStatus.Cancelled.ToString();
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        _dbContext.SaleStatusHistories.Add(new SaleStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            FromStatus = fromStatus,
            ToStatus = SaleStatus.Cancelled.ToString(),
            Reason = "cancelled",
            ChangedAt = DateTimeOffset.UtcNow,
            ChangedBy = userId,
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Refund commissions for this sale
        await _commissionService.RefundForSaleAsync(
            tenantId,
            sale.Id,
            "Venda cancelada",
            cancellationToken);

        // Audit log
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.cancelled",
            entityType: "Sale",
            entityId: sale.Id,
            actorUserId: userId,
            branchId: sale.BranchId,
            before: new { Status = fromStatus },
            after: new { sale.Id, sale.SaleNumber, sale.Status },
            metadata: new Dictionary<string, object?>
            {
                ["source"] = "pdv"
            },
            cancellationToken: cancellationToken);

        return sale;
    }
}
