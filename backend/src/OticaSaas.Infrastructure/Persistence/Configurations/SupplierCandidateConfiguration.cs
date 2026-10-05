using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SupplierCandidateConfiguration : IEntityTypeConfiguration<SupplierCandidate>
{
    public void Configure(EntityTypeBuilder<SupplierCandidate> builder)
    {
        builder.ToTable("supplier_candidates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Cnpj)
            .IsRequired()
            .HasMaxLength(14);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.StateRegistration)
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(50);

        // Unique CNPJ per Tenant
        builder.HasIndex(x => new { x.TenantId, x.Cnpj })
            .IsUnique()
            .HasDatabaseName("ux_supplier_candidates_cnpj");
    }
}
