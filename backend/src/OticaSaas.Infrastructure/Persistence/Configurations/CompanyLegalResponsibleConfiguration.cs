using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CompanyLegalResponsibleConfiguration : IEntityTypeConfiguration<CompanyLegalResponsible>
{
    public void Configure(EntityTypeBuilder<CompanyLegalResponsible> builder)
    {
        builder.ToTable("company_legal_responsibles", t =>
        {
            t.HasCheckConstraint("ck_company_legal_responsibles_cpf_digits", "\"cpf\" IS NULL OR \"cpf\" ~ '^[0-9]{11}$'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.CompanyProfileId)
            .IsRequired();

        builder.Property(x => x.Nome)
            .HasMaxLength(150);

        builder.Property(x => x.Cpf)
            .HasMaxLength(11);

        builder.Property(x => x.Email)
            .HasMaxLength(250);

        builder.Property(x => x.Telefone)
            .HasMaxLength(30);

        builder.Property(x => x.Cargo)
            .HasMaxLength(80);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.CompanyProfileId)
            .HasDatabaseName("ux_company_legal_responsibles_company_profile_id")
            .IsUnique();
    }
}
