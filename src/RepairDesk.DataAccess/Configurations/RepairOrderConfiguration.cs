using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class RepairOrderConfiguration : IEntityTypeConfiguration<RepairOrder>
{
    public void Configure(EntityTypeBuilder<RepairOrder> builder)
    {
        builder.ToTable("repair_orders", table =>
        {
            table.HasCheckConstraint(ConstraintNames.RepairCostsNonNegative, "estimated_cost IS NULL OR estimated_cost >= 0");
            table.HasCheckConstraint(ConstraintNames.RepairLaborNonNegative, "labor_cost >= 0");
            table.HasCheckConstraint(ConstraintNames.RepairCompletedHasDate, "status <> 'Completed' OR completed_at IS NOT NULL");
            table.HasCheckConstraint(ConstraintNames.RepairInvoicedState, "invoiced_at IS NULL OR status IN ('Completed', 'Delivered')");
            table.HasCheckConstraint(
                ConstraintNames.RepairDeliveredState,
                "status <> 'Delivered' OR (delivered_at IS NOT NULL AND invoiced_at IS NOT NULL)");
            table.HasCheckConstraint(
                ConstraintNames.RepairCancelledHasReason,
                "status <> 'Cancelled' OR (cancellation_reason IS NOT NULL AND cancelled_at IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.RepairNumber).HasColumnName("repair_number").HasMaxLength(20)
            .HasDefaultValueSql($"'R-' || lpad(nextval('{RepairDbContext.RepairNumberSequence}')::text, 6, '0')")
            .ValueGeneratedOnAdd();
        builder.HasIndex(x => x.RepairNumber).IsUnique().HasDatabaseName("ux_repair_orders_repair_number");

        builder.Property(x => x.DeviceId).HasColumnName("device_id");
        builder.Property(x => x.ReportedIssue).HasColumnName("reported_issue")
            .HasMaxLength(RepairOrder.MaxReportedIssueLength).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReceivedAt).HasColumnName("received_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.HasOne(x => x.Device)
            .WithMany()
            .HasForeignKey(x => x.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.DeviceId).HasDatabaseName("ix_repair_orders_device_id");

        // A device has at most one active repair (not Delivered, not Cancelled): the database is the guard.
        builder.HasIndex(x => x.DeviceId).IsUnique().HasDatabaseName(ConstraintNames.RepairOneActivePerDevice)
            .HasFilter("status NOT IN ('Delivered', 'Cancelled')");

        builder.Property(x => x.Diagnosis).HasColumnName("diagnosis").HasMaxLength(RepairOrder.MaxDiagnosisLength);
        builder.Property(x => x.EstimatedCost).HasColumnName("estimated_cost").HasColumnType("numeric(12,3)");
        builder.Property(x => x.LaborCost).HasColumnName("labor_cost").HasColumnType("numeric(12,3)").HasDefaultValue(0m);
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.InvoicedAt).HasColumnName("invoiced_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.DeliveredAt).HasColumnName("delivered_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CancelledAt).HasColumnName("cancelled_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CancellationReason).HasColumnName("cancellation_reason").HasMaxLength(RepairOrder.MaxReasonLength);

        builder.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(h => h.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Approvals).WithOne().HasForeignKey(a => a.RepairOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Approvals).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(x => x.PartsTotal);
        builder.Ignore(x => x.ActualCostBeforeDiscount);
        builder.Ignore(x => x.LatestApprovedAmount);
        builder.Ignore(x => x.RequiresReapproval);

        builder.HasMany(x => x.Parts).WithOne().HasForeignKey(p => p.RepairOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Parts).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(x => x.TechnicianId).HasColumnName("technician_id");
        builder.HasOne<Technician>()
            .WithMany()
            .HasForeignKey(x => x.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.TechnicianId).HasDatabaseName("ix_repair_orders_technician_id");

        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
