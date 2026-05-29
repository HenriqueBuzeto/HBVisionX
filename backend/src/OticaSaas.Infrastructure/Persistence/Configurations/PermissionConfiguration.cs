using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions", t =>
        {
            t.HasCheckConstraint("ck_permissions_code_format", "\"code\" ~ '^[a-z]+(\\.[a-z]+)+$'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Code).IsRequired();

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0);

        builder.HasIndex(x => x.Code)
            .HasDatabaseName("ux_permissions_code")
            .IsUnique();

        builder.HasIndex(x => new { x.Module, x.Resource })
            .HasDatabaseName("ix_permissions_module_resource");
    }
}
