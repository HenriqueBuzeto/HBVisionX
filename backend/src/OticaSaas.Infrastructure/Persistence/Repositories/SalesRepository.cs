using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class SalesRepository
{
    private readonly AppDbContext _dbContext;

    public SalesRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Sale?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
    }

    public async Task<List<Sale>> ListAsync(Guid tenantId, Guid? branchId, Guid? customerId, string? status, DateTimeOffset? startDate, DateTimeOffset? endDate, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Branch)
            .Include(s => s.Customer)
            .Include(s => s.Items)
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(s => s.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(s => s.Status == status);
        }

        if (startDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt <= endDate.Value);
        }

        return await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Guid tenantId, Guid? branchId, Guid? customerId, string? status, DateTimeOffset? startDate, DateTimeOffset? endDate, CancellationToken cancellationToken)
    {
        var query = _dbContext.Sales
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(s => s.BranchId == branchId.Value);
        }

        if (customerId.HasValue)
        {
            query = query.Where(s => s.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(s => s.Status == status);
        }

        if (startDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.CreatedAt <= endDate.Value);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<Sale?> GetByIdForUpdateAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Sales
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
    }

    public async Task<List<SaleItem>> ListItemsAsync(Guid saleId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SaleItems
            .AsNoTracking()
            .Include(si => si.Product)
            .Where(si => si.SaleId == saleId && si.TenantId == tenantId && si.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<SaleItem>> ListItemsForSaleAsync(Guid saleId, CancellationToken cancellationToken)
    {
        return await _dbContext.SaleItems
            .Where(si => si.SaleId == saleId && si.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<SalePayment>> ListPaymentsAsync(Guid saleId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SalePayments
            .AsNoTracking()
            .Where(sp => sp.SaleId == saleId && sp.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<decimal> SumPaymentsAsync(Guid saleId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SalePayments
            .AsNoTracking()
            .Where(sp => sp.SaleId == saleId && sp.TenantId == tenantId)
            .SumAsync(sp => sp.Amount, cancellationToken);
    }

    public void Add(Sale sale)
    {
        _dbContext.Sales.Add(sale);
    }

    public void Update(Sale sale)
    {
        _dbContext.Sales.Update(sale);
    }

    public void AddItem(SaleItem saleItem)
    {
        _dbContext.SaleItems.Add(saleItem);
    }

    public void AddPayment(SalePayment salePayment)
    {
        _dbContext.SalePayments.Add(salePayment);
    }

    public void AddStatusHistory(SaleStatusHistory saleStatusHistory)
    {
        _dbContext.SaleStatusHistories.Add(saleStatusHistory);
    }

    public async Task<SaleItem?> GetItemByIdAsync(Guid itemId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.SaleItems
            .AsNoTracking()
            .FirstOrDefaultAsync(si => si.Id == itemId && si.TenantId == tenantId && si.DeletedAt == null, cancellationToken);
    }

    public void UpdateItem(SaleItem saleItem)
    {
        _dbContext.SaleItems.Update(saleItem);
    }

    public void RemoveItem(SaleItem saleItem)
    {
        _dbContext.SaleItems.Remove(saleItem);
    }

    public async Task<CashSession?> GetCashSessionByIdAsync(Guid cashSessionId, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.CashSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(cs => cs.Id == cashSessionId && cs.TenantId == tenantId, cancellationToken);
    }
}
