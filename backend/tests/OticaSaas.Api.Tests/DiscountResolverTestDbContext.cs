using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Tests;

public sealed class DiscountResolverTestDbContext : DbContext, IDiscountResolverDbContext
{
    public DiscountResolverTestDbContext(DbContextOptions<DiscountResolverTestDbContext> options) : base(options)
    {
    }

    public DbSet<CustomerDiscountTableLink> CustomerDiscountTableLinks => Set<CustomerDiscountTableLink>();
    public DbSet<AgreementDiscountTableLink> AgreementDiscountTableLinks => Set<AgreementDiscountTableLink>();
    public DbSet<CustomerGroupMemberLink> CustomerGroupMemberLinks => Set<CustomerGroupMemberLink>();
    public DbSet<CustomerGroupDiscountTableLink> CustomerGroupDiscountTableLinks => Set<CustomerGroupDiscountTableLink>();
    public DbSet<DiscountTable> DiscountTables => Set<DiscountTable>();
    public DbSet<DiscountTableRule> DiscountTableRules => Set<DiscountTableRule>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerAgreement> CustomerAgreements => Set<CustomerAgreement>();
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>().HasKey(x => x.Id);
        modelBuilder.Entity<CustomerAgreement>().HasKey(x => x.Id);
        modelBuilder.Entity<CustomerGroup>().HasKey(x => x.Id);

        modelBuilder.Entity<DiscountTable>().HasKey(x => x.Id);
        modelBuilder.Entity<DiscountTableRule>().HasKey(x => x.Id);

        modelBuilder.Entity<CustomerDiscountTableLink>().HasKey(x => x.Id);
        modelBuilder.Entity<AgreementDiscountTableLink>().HasKey(x => x.Id);
        modelBuilder.Entity<CustomerGroupMemberLink>().HasKey(x => x.Id);
        modelBuilder.Entity<CustomerGroupDiscountTableLink>().HasKey(x => x.Id);
    }
}
