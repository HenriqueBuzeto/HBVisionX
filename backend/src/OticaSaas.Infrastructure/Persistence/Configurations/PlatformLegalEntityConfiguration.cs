using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class PlatformLegalEntityConfiguration : IEntityTypeConfiguration<PlatformLegalEntity>
{
    public void Configure(EntityTypeBuilder<PlatformLegalEntity> builder)
    {
        builder.ToTable("platform_legal_entities");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        // CNPJ alfanumérico ou numérico: 14 caracteres normalizados
        builder.Property(x => x.Cnpj).IsRequired().HasMaxLength(14);
        builder.Property(x => x.RazaoSocial).IsRequired().HasMaxLength(200);
        builder.Property(x => x.NomeFantasia).HasMaxLength(150);
        builder.Property(x => x.EstablishmentType).IsRequired().HasMaxLength(20).HasDefaultValue("matriz");

        builder.Property(x => x.InscricaoEstadual).HasMaxLength(30);
        builder.Property(x => x.InscricaoMunicipal).HasMaxLength(30);
        builder.Property(x => x.EmailFiscal).HasMaxLength(120);
        builder.Property(x => x.EmailFinanceiro).HasMaxLength(120);
        builder.Property(x => x.Telefone).HasMaxLength(30);

        builder.Property(x => x.Logradouro).HasMaxLength(150);
        builder.Property(x => x.Numero).HasMaxLength(20);
        builder.Property(x => x.Complemento).HasMaxLength(50);
        builder.Property(x => x.Bairro).HasMaxLength(80);
        builder.Property(x => x.Cidade).HasMaxLength(100);
        builder.Property(x => x.Estado).HasMaxLength(2);
        builder.Property(x => x.Cep).HasMaxLength(10);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_platform_legal_entities_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.Cnpj }).HasDatabaseName("ux_platform_legal_entities_cnpj").IsUnique();

        builder.HasOne(x => x.CustomerGroup)
            .WithMany(g => g.LegalEntities)
            .HasForeignKey(x => x.CustomerGroupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
