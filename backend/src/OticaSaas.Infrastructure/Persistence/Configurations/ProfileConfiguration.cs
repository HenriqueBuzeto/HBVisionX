using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("profiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name).IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("active");

        builder.Property(x => x.Type)
            .IsRequired()
            .HasDefaultValue("mixed");

        builder.Property(x => x.HierarchyLevel)
            .HasDefaultValue(0);

        builder.Property(x => x.IsSystem)
            .HasDefaultValue(false);

        builder.Property(x => x.RequiresApprovalForSensitiveActions)
            .HasDefaultValue(false);

        builder.Property(x => x.GroupRevision)
            .HasDefaultValue(1);

        builder.Property(x => x.Version)
            .HasDefaultValue(1)
            .IsConcurrencyToken();

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName("ux_profiles_tenant_name")
            .IsUnique();

        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_profiles_tenant_status");
    }
}

