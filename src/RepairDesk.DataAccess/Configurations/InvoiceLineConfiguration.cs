using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("invoice_lines", table =>
        {
            table.HasCheckConstraint(ConstraintNames.InvoiceLineValues, "quantity > 0 AND unit_price >= 0 AND line_total = quantity * unit_price");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.InvoiceId).HasColumnName("invoice_id");
        builder.Property(x => x.PartName).HasColumnName("part_name").HasMaxLength(SparePart.MaxNameLength).IsRequired();
        builder.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(SparePart.MaxSkuLength).IsRequired();
        builder.Property(x => x.Quantity).HasColumnName("quantity");
        builder.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric(12,3)");
        builder.Property(x => x.LineTotal).HasColumnName("line_total").HasColumnType("numeric(12,3)");

        builder.HasIndex(x => x.InvoiceId).HasDatabaseName("ix_invoice_lines_invoice_id");
    }
}
