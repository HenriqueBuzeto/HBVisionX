using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Persistence.Repositories;

public class CustomerRepository
{
    private readonly AppDbContext _dbContext;
    private readonly IEncryptionService _encryptionService;

    public CustomerRepository(AppDbContext dbContext, IEncryptionService encryptionService)
    {
        _dbContext = dbContext;
        _encryptionService = encryptionService;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
    }

    public async Task<List<Customer>> ListAsync(Guid tenantId, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLower();
            var searchHash = _encryptionService.HashNormalized(search);

            query = query.Where(c =>
                c.Name.ToLower().Contains(searchTerm) ||
                c.CpfHash == searchHash ||
                c.PhoneNormalizedHash == searchHash ||
                c.EmailNormalizedHash == searchHash);
        }

        return await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(Guid tenantId, string? search, CancellationToken cancellationToken)
    {
        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLower();
            var searchHash = _encryptionService.HashNormalized(search);

            query = query.Where(c =>
                c.Name.ToLower().Contains(searchTerm) ||
                c.CpfHash == searchHash ||
                c.PhoneNormalizedHash == searchHash ||
                c.EmailNormalizedHash == searchHash);
        }

        return await query.CountAsync(cancellationToken);
    }

    public async Task<bool> ExistsByCpfAsync(Guid tenantId, string cpf, CancellationToken cancellationToken)
    {
        var hash = _encryptionService.HashNormalized(cpf);
        return await _dbContext.Customers
            .AnyAsync(x => x.TenantId == tenantId && x.CpfHash == hash && x.DeletedAt == null, cancellationToken);
    }

    public async Task<bool> ExistsByCpfAsync(Guid tenantId, string cpf, Guid excludeId, CancellationToken cancellationToken)
    {
        var hash = _encryptionService.HashNormalized(cpf);
        return await _dbContext.Customers
            .AnyAsync(x => x.TenantId == tenantId && x.CpfHash == hash && x.Id != excludeId && x.DeletedAt == null, cancellationToken);
    }

    public void Add(Customer customer)
    {
        _dbContext.Customers.Add(customer);
    }

    public void Update(Customer customer)
    {
        _dbContext.Customers.Update(customer);
    }

    public void Delete(Customer customer)
    {
        _dbContext.Customers.Remove(customer);
    }
}
