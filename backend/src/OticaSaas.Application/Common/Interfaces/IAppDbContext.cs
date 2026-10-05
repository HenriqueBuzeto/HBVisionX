using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OticaSaas.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<SalesOrder> SalesOrders { get; }
    DbSet<Quote> Quotes { get; }
    DbSet<Sale> Sales { get; }
    DbSet<SalesOrderSequence> SalesOrderSequences { get; }
    DbSet<Customer> Customers { get; }
    DbSet<SellerProfile> SellerProfiles { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<SecuritySettings> SecuritySettings { get; }
    DbSet<ObservabilitySettings> ObservabilitySettings { get; }
    DbSet<PilotFeatureFlag> PilotFeatureFlags { get; }
    
    DbSet<TEntity> Set<TEntity>() where TEntity : class;
    
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
