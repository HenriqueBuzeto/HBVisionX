using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CustomerTagConfiguration : IEntityTypeConfiguration<CustomerTag>
{
    public void Configure(EntityTypeBuilder<CustomerTag> builder)
    {
        builder.ToTable("customer_tags");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Color)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.Order)
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Name, x.IsDeleted })
            .HasDatabaseName("ix_customer_tags_tenant_name_deleted");

        builder.HasQueryFilter(x => !x.IsDeleted);

        builder.HasMany(x => x.Customers)
            .WithMany(x => x.CustomerTags)
            .UsingEntity(j => j.ToTable("customer_tag_links"));
    }
}
