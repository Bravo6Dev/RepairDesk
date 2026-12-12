using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("invoices", table =>
        {
            table.HasCheckConstraint(ConstraintNames.InvoiceAmountsNonNegative, "labor_amount >= 0 AND subtotal >= 0 AND discount >= 0");
            table.HasCheckConstraint(ConstraintNames.InvoiceDiscountWithinSubtotal, "discount <= subtotal");
            table.HasCheckConstraint(ConstraintNames.InvoiceTotalConsistent, "total = subtotal - discount");
            table.HasCheckConstraint(ConstraintNames.InvoicePaidWithinTotal, "paid_amount >= 0 AND paid_amount <= total");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.InvoiceNumber).HasColumnName("invoice_number").HasMaxLength(20)
            .HasDefaultValueSql($"'INV-' || lpad(nextval('{RepairDbContext.InvoiceNumberSequence}')::text, 6, '0')")
            .ValueGeneratedOnAdd();
        builder.HasIndex(x => x.InvoiceNumber).IsUnique().HasDatabaseName(ConstraintNames.InvoiceNumberUnique);

        builder.Property(x => x.RepairOrderId).HasColumnName("repair_order_id");
        builder.HasOne(x => x.RepairOrder)
            .WithOne()
            .HasForeignKey<Invoice>(x => x.RepairOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.RepairOrderId).IsUnique().HasDatabaseName(ConstraintNames.InvoiceOnePerRepair);

        builder.Property(x => x.LaborAmount).HasColumnName("labor_amount").HasColumnType("numeric(12,3)");
        builder.Property(x => x.Subtotal).HasColumnName("subtotal").HasColumnType("numeric(12,3)");
        builder.Property(x => x.Discount).HasColumnName("discount").HasColumnType("numeric(12,3)");
        builder.Property(x => x.Total).HasColumnName("total").HasColumnType("numeric(12,3)");
        builder.Property(x => x.PaidAmount).HasColumnName("paid_amount").HasColumnType("numeric(12,3)").HasDefaultValue(0m);
        builder.Property(x => x.IssuedAt).HasColumnName("issued_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.Ignore(x => x.Outstanding);
        builder.Ignore(x => x.PaymentStatus);

        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Payments).WithOne().HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);

        // PostgreSQL system column xmin as the optimistic concurrency token for the stored paid amount (ADR 0002).
        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
