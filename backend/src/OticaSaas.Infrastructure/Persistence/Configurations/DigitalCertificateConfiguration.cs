using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class DigitalCertificateConfiguration : IEntityTypeConfiguration<DigitalCertificate>
{
    public void Configure(EntityTypeBuilder<DigitalCertificate> builder)
    {
        builder.ToTable("digital_certificates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Type).IsRequired().HasMaxLength(16).HasDefaultValue("A1");
        builder.Property(x => x.FileStorageKey).IsRequired().HasMaxLength(512);
        builder.Property(x => x.PasswordEncrypted).HasMaxLength(1024);
        builder.Property(x => x.Thumbprint).HasMaxLength(128);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("active");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_digital_certificates_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_digital_certificates_tenant_branch_status");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
