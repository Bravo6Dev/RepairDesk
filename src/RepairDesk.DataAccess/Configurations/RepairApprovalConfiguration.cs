using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class RepairApprovalConfiguration : IEntityTypeConfiguration<RepairApproval>
{
    public void Configure(EntityTypeBuilder<RepairApproval> builder)
    {
        builder.ToTable("repair_approvals", table =>
            table.HasCheckConstraint(ConstraintNames.RepairApprovalAmountNonNegative, "amount >= 0"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.RepairOrderId).HasColumnName("repair_order_id");
        builder.Property(x => x.Amount).HasColumnName("amount").HasColumnType("numeric(12,3)");
        builder.Property(x => x.ApprovedAt).HasColumnName("approved_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(RepairApproval.MaxNoteLength);
        builder.Property(x => x.StaffAccountId).HasColumnName("staff_account_id");

        builder.HasOne<StaffAccount>()
            .WithMany()
            .HasForeignKey(x => x.StaffAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RepairOrderId, x.ApprovedAt }).HasDatabaseName("ix_repair_approvals_repair_approved_at");
        builder.HasIndex(x => x.StaffAccountId).HasDatabaseName("ix_repair_approvals_staff_account_id");
    }
}
