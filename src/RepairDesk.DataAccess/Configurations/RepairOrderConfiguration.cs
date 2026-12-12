using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class RepairOrderConfiguration : IEntityTypeConfiguration<RepairOrder>
{
    public void Configure(EntityTypeBuilder<RepairOrder> builder)
    {
        builder.ToTable("repair_orders");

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
