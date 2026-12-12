using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("stock_movements", table =>
            table.HasCheckConstraint(ConstraintNames.StockMovementDeltaNonZero, "quantity_delta <> 0"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.SparePartId).HasColumnName("spare_part_id");
        builder.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.QuantityDelta).HasColumnName("quantity_delta");
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(StockMovement.MaxReasonLength);
        builder.Property(x => x.StaffAccountId).HasColumnName("staff_account_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");

        builder.HasOne<StaffAccount>()
            .WithMany()
            .HasForeignKey(x => x.StaffAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.RepairOrderId).HasColumnName("repair_order_id");
        builder.Property(x => x.RepairPartId).HasColumnName("repair_part_id");
        builder.HasOne<RepairOrder>()
            .WithMany()
            .HasForeignKey(x => x.RepairOrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RepairPart)
            .WithMany()
            .HasForeignKey(x => x.RepairPartId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.RepairOrderId).HasDatabaseName("ix_stock_movements_repair_order_id");
        builder.HasIndex(x => x.RepairPartId).HasDatabaseName("ix_stock_movements_repair_part_id");

        builder.HasIndex(x => new { x.SparePartId, x.CreatedAt }).HasDatabaseName("ix_stock_movements_spare_part_created_at");
    }
}
