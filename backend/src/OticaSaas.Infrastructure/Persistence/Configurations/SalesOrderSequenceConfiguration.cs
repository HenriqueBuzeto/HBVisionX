using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SalesOrderSequenceConfiguration : IEntityTypeConfiguration<SalesOrderSequence>
{
    public void Configure(EntityTypeBuilder<SalesOrderSequence> builder)
    {
        builder.ToTable("SalesOrderSequences");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Prefix).HasMaxLength(10).IsRequired();

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.HasIndex(x => new { x.BranchId, x.Prefix }).IsUnique();
    }
}
