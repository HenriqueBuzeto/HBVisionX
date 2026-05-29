using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.Cnpj)
            .HasMaxLength(14);

        builder.Property(x => x.Address)
            .HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_branches_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .HasDatabaseName("ux_branches_tenant_code")
            .IsUnique()
            .HasFilter("\"code\" IS NOT NULL");

        builder.HasIndex(x => new { x.TenantId, x.Cnpj })
            .HasDatabaseName("ux_branches_tenant_cnpj")
            .IsUnique()
            .HasFilter("\"cnpj\" IS NOT NULL");

        builder.HasOne(x => x.Tenant)
            .WithMany(x => x.Branches)
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
