using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class RepairStatusHistoryConfiguration : IEntityTypeConfiguration<RepairStatusHistory>
{
    public void Configure(EntityTypeBuilder<RepairStatusHistory> builder)
    {
        builder.ToTable("repair_status_history");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.RepairOrderId).HasColumnName("repair_order_id");
        builder.Property(x => x.FromStatus).HasColumnName("from_status").HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ToStatus).HasColumnName("to_status").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ChangedAt).HasColumnName("changed_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(RepairStatusHistory.MaxNoteLength);
        builder.Property(x => x.StaffAccountId).HasColumnName("staff_account_id");

        builder.HasOne<StaffAccount>()
            .WithMany()
            .HasForeignKey(x => x.StaffAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RepairOrderId, x.ChangedAt }).HasDatabaseName("ix_repair_status_history_repair_changed_at");
        builder.HasIndex(x => x.StaffAccountId).HasDatabaseName("ix_repair_status_history_staff_account_id");
    }
}
