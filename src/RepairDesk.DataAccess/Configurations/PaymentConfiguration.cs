using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", table => table.HasCheckConstraint(ConstraintNames.PaymentAmountPositive, "amount > 0"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.InvoiceId).HasColumnName("invoice_id");
        builder.Property(x => x.Amount).HasColumnName("amount").HasColumnType("numeric(12,3)");
        builder.Property(x => x.PaidAt).HasColumnName("paid_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.StaffAccountId).HasColumnName("staff_account_id");

        builder.HasOne<StaffAccount>()
            .WithMany()
            .HasForeignKey(x => x.StaffAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.InvoiceId).HasDatabaseName("ix_payments_invoice_id");
        builder.HasIndex(x => x.PaidAt).HasDatabaseName("ix_payments_paid_at");
        builder.HasIndex(x => x.StaffAccountId).HasDatabaseName("ix_payments_staff_account_id");
    }
}
