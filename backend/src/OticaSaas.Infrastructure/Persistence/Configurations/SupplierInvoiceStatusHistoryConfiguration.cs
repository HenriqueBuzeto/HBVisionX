using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class SupplierInvoiceStatusHistoryConfiguration : IEntityTypeConfiguration<SupplierInvoiceStatusHistory>
    {
        public void Configure(EntityTypeBuilder<SupplierInvoiceStatusHistory> builder)
        {
            builder.ToTable("supplier_invoice_status_histories");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Id)
                .HasDefaultValueSql("gen_random_uuid()");

            builder.Property(x => x.PreviousStatus)
                .HasMaxLength(50);

            builder.Property(x => x.NextStatus)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(x => x.Reason)
                .HasMaxLength(500);

            builder.HasOne(x => x.SupplierInvoice)
                .WithMany()
                .HasForeignKey(x => x.SupplierInvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
