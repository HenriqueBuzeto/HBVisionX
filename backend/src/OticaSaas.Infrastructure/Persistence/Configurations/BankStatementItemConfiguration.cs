using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class BankStatementItemConfiguration : IEntityTypeConfiguration<BankStatementItem>
{
    public void Configure(EntityTypeBuilder<BankStatementItem> builder)
    {
        builder.ToTable("bank_statement_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.FitId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Memo)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.BankAccountId, x.FitId })
            .IsUnique()
            .HasDatabaseName("ux_bank_statement_items_tenant_branch_account_fitid");

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status })
            .HasDatabaseName("ix_bank_statement_items_tenant_branch_status");

        builder.HasIndex(x => new { x.TenantId, x.BankAccountId, x.TxDate })
            .HasDatabaseName("ix_bank_statement_items_tenant_account_date");

        builder.HasOne(x => x.Import)
            .WithMany()
            .HasForeignKey(x => x.ImportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
