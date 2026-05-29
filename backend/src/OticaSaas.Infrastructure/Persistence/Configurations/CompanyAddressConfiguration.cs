using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CompanyAddressConfiguration : IEntityTypeConfiguration<CompanyAddress>
{
    public void Configure(EntityTypeBuilder<CompanyAddress> builder)
    {
        builder.ToTable("company_addresses");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.CompanyProfileId)
            .IsRequired();

        builder.Property(x => x.Cep)
            .HasMaxLength(10);

        builder.Property(x => x.Rua)
            .HasMaxLength(150);

        builder.Property(x => x.Numero)
            .HasMaxLength(20);

        builder.Property(x => x.Complemento)
            .HasMaxLength(80);

        builder.Property(x => x.Bairro)
            .HasMaxLength(80);

        builder.Property(x => x.Cidade)
            .HasMaxLength(80);

        builder.Property(x => x.Estado)
            .HasMaxLength(2);

        builder.Property(x => x.Pais)
            .HasMaxLength(2);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.CompanyProfileId)
            .HasDatabaseName("ux_company_addresses_company_profile_id")
            .IsUnique();
    }
}
