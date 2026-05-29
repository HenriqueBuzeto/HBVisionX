using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FiscalCompanySettingsConfiguration : IEntityTypeConfiguration<FiscalCompanySettings>
{
    public void Configure(EntityTypeBuilder<FiscalCompanySettings> builder)
    {
        builder.ToTable("fiscal_company_settings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Cnpj).IsRequired().HasMaxLength(14);
        builder.Property(x => x.RazaoSocial).IsRequired().HasMaxLength(180);
        builder.Property(x => x.NomeFantasia).HasMaxLength(180);
        builder.Property(x => x.Ie).HasMaxLength(32);
        builder.Property(x => x.Im).HasMaxLength(32);

        builder.Property(x => x.Crt).HasMaxLength(32);
        builder.Property(x => x.RegimeTributario).HasMaxLength(64);

        builder.Property(x => x.Uf).IsRequired().HasMaxLength(2);
        builder.Property(x => x.CidadeCodigoIbge).IsRequired().HasMaxLength(16);

        builder.Property(x => x.AmbienteSefaz).IsRequired().HasMaxLength(32).HasDefaultValue("homologation");
        builder.Property(x => x.EmiteNfe).HasDefaultValue(false);
        builder.Property(x => x.EmiteNfce).HasDefaultValue(false);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .IsUnique()
            .HasDatabaseName("ux_fiscal_company_settings_tenant_branch");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_fiscal_company_settings_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.CreatedAt })
            .HasDatabaseName("ix_fiscal_company_settings_tenant_branch_created_at_desc");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
