using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    public void Configure(EntityTypeBuilder<CompanyProfile> builder)
    {
        builder.ToTable("company_profiles", t =>
        {
            t.HasCheckConstraint("ck_company_profiles_cnpj_digits", "\"cnpj\" ~ '^[0-9]{14}$'");
            t.HasCheckConstraint("ck_company_profiles_cnpj_root_digits", "\"cnpj_root\" ~ '^[0-9]{8}$'");
            t.HasCheckConstraint("ck_company_profiles_cnpj_root_matches", "\"cnpj_root\" = substring(\"cnpj\" from 1 for 8)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.Cnpj)
            .HasMaxLength(14)
            .IsRequired();

        builder.Property(x => x.CnpjRoot)
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(x => x.RazaoSocial)
            .HasMaxLength(200);

        builder.Property(x => x.NomeFantasia)
            .HasMaxLength(200);

        builder.Property(x => x.InscricaoEstadual)
            .HasMaxLength(30);

        builder.Property(x => x.InscricaoMunicipal)
            .HasMaxLength(30);

        builder.Property(x => x.RegimeTributario)
            .HasMaxLength(30);

        builder.Property(x => x.CnaePrincipal)
            .HasMaxLength(20);

        builder.Property(x => x.EmailFiscal)
            .HasMaxLength(250);

        builder.Property(x => x.EmailFinanceiro)
            .HasMaxLength(250);

        builder.Property(x => x.Telefone)
            .HasMaxLength(30);

        builder.Property(x => x.Whatsapp)
            .HasMaxLength(30);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ux_company_profiles_tenant_id")
            .IsUnique();

        builder.HasIndex(x => x.CnpjRoot)
            .HasDatabaseName("ux_company_profiles_cnpj_root")
            .IsUnique();

        builder.HasIndex(x => x.Cnpj)
            .HasDatabaseName("ux_company_profiles_cnpj")
            .IsUnique();

        builder.HasOne(x => x.Tenant)
            .WithOne()
            .HasForeignKey<CompanyProfile>(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Address)
            .WithOne(x => x.CompanyProfile)
            .HasForeignKey<CompanyAddress>(x => x.CompanyProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.LegalResponsible)
            .WithOne(x => x.CompanyProfile)
            .HasForeignKey<CompanyLegalResponsible>(x => x.CompanyProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
