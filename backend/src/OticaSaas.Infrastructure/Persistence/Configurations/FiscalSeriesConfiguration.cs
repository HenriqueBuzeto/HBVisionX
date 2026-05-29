using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalSeriesConfiguration : IEntityTypeConfiguration<FiscalSeries>
{
    public void Configure(EntityTypeBuilder<FiscalSeries> builder)
    {
        builder.ToTable("fiscal_series");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Model).IsRequired().HasMaxLength(8).HasDefaultValue("65");
        builder.Property(x => x.Environment).IsRequired().HasMaxLength(32).HasDefaultValue("homologation");
        builder.Property(x => x.Status).IsRequired().HasMaxLength(32).HasDefaultValue("active");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Model, x.Series, x.Environment })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_series_tenant_branch_model_series_env");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_fiscal_series_tenant_branch_status");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
