using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence;

public interface IDiscountResolverDbContext
{
    DbSet<CustomerDiscountTableLink> CustomerDiscountTableLinks { get; }
    DbSet<AgreementDiscountTableLink> AgreementDiscountTableLinks { get; }
    DbSet<CustomerGroupMemberLink> CustomerGroupMemberLinks { get; }
    DbSet<CustomerGroupDiscountTableLink> CustomerGroupDiscountTableLinks { get; }
    DbSet<DiscountTable> DiscountTables { get; }
    DbSet<DiscountTableRule> DiscountTableRules { get; }
}
