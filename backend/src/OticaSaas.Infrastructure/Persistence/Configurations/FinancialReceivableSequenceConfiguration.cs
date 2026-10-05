using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class FinancialReceivableSequenceConfiguration : IEntityTypeConfiguration<FinancialReceivableSequence>
{
    public void Configure(EntityTypeBuilder<FinancialReceivableSequence> builder)
    {
        builder.ToTable("financial_receivable_sequences");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Prefix)
            .IsRequired()
            .HasMaxLength(10)
            .HasDefaultValue("REC");

        builder.Property(x => x.NextNumber)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(x => x.Year)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Year })
            .IsUnique()
            .HasDatabaseName("ux_financial_receivable_sequences_tenant_branch_year");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
