using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SaasContractConfiguration : IEntityTypeConfiguration<SaasContract>
{
    public void Configure(EntityTypeBuilder<SaasContract> builder)
    {
        builder.ToTable("saas_contracts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.ContractNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30).HasDefaultValue("draft");
        builder.Property(x => x.TermsContent).IsRequired();
        builder.Property(x => x.TermsHashSha256).HasMaxLength(64);

        builder.Property(x => x.AcceptedByIp).HasMaxLength(50);
        builder.Property(x => x.AcceptedByName).HasMaxLength(150);
        builder.Property(x => x.AcceptedByCpf).HasMaxLength(14);

        // Governança e aprovação operacional interna
        builder.Property(x => x.ApprovalStatus).IsRequired().HasMaxLength(30).HasDefaultValue("pending");
        builder.Property(x => x.ReviewedByName).HasMaxLength(150);
        builder.Property(x => x.ReviewedByRole).HasMaxLength(50);
        builder.Property(x => x.ReviewNotes).HasMaxLength(1000);

        builder.HasIndex(x => x.ApprovalStatus).HasDatabaseName("ix_saas_contracts_approval_status");

        // OCC Concurrency Token
        builder.Property(x => x.ConcurrencyToken).IsConcurrencyToken().HasDefaultValue(1);

        builder.HasIndex(x => x.TenantId).HasDatabaseName("ix_saas_contracts_tenant_id");
        builder.HasIndex(x => new { x.TenantId, x.ContractNumber }).HasDatabaseName("ux_saas_contracts_contract_number").IsUnique();

        builder.HasOne(x => x.LegalEntity)
            .WithMany(le => le.ContractsAsContractor)
            .HasForeignKey(x => x.LegalEntityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CustomerGroup)
            .WithMany(g => g.Contracts)
            .HasForeignKey(x => x.CustomerGroupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
