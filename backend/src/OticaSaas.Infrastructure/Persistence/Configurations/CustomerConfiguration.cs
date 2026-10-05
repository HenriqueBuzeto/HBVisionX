using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers", t =>
        {
            t.HasCheckConstraint("ck_customers_cpf_cnpj_digits", "\"cpf\" IS NULL OR \"cpf\" ~ '^[0-9]{11}$' OR \"cpf\" ~ '^[0-9]{14}$' OR \"cpf\" LIKE 'v1:%'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name).IsRequired();

        builder.Property(x => x.Cpf)
            .HasMaxLength(250);

        builder.Property(x => x.Address)
            .HasColumnType("jsonb");

        builder.Property(x => x.Tags)
            .HasColumnType("text[]");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_customers_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.OriginBranchId, x.CreatedAt })
            .HasDatabaseName("ix_customers_tenant_origin_branch_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_customers_tenant_created_at_desc");

        builder.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName("idx_customers_tenant_name_not_deleted")
            .HasFilter("\"deleted_at\" IS NULL");

        // IMPORTANT:
        // Partial unique index must be applied via migration manually:
        // CREATE UNIQUE INDEX ux_customers_tenant_cpf ON customers (tenant_id, cpf) WHERE cpf IS NOT NULL;

        builder.HasOne(x => x.Insurance)
            .WithMany()
            .HasForeignKey(x => x.InsuranceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.ChangeRequests)
            .WithOne(x => x.Customer)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
