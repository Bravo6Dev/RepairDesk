using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class RepairPartConfiguration : IEntityTypeConfiguration<RepairPart>
{
    public void Configure(EntityTypeBuilder<RepairPart> builder)
    {
        builder.ToTable("repair_parts", table =>
        {
            table.HasCheckConstraint(
                ConstraintNames.RepairPartQuantities, "quantity_consumed > 0 AND quantity_returned >= 0 AND quantity_returned <= quantity_consumed");
            table.HasCheckConstraint(ConstraintNames.RepairPartPricesNonNegative, "unit_selling_price >= 0 AND unit_purchase_price >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.RepairOrderId).HasColumnName("repair_order_id");
        builder.Property(x => x.SparePartId).HasColumnName("spare_part_id");
        builder.Property(x => x.QuantityConsumed).HasColumnName("quantity_consumed");
        builder.Property(x => x.QuantityReturned).HasColumnName("quantity_returned");
        builder.Property(x => x.UnitSellingPrice).HasColumnName("unit_selling_price").HasColumnType("numeric(12,3)");
        builder.Property(x => x.UnitPurchasePrice).HasColumnName("unit_purchase_price").HasColumnType("numeric(12,3)");

        builder.Ignore(x => x.NetQuantity);
        builder.Ignore(x => x.Returnable);
        builder.Ignore(x => x.LineTotal);

        builder.HasOne(x => x.SparePart)
            .WithMany()
            .HasForeignKey(x => x.SparePartId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RepairOrderId, x.SparePartId }).IsUnique().HasDatabaseName(ConstraintNames.RepairPartUnique);
        builder.HasIndex(x => x.SparePartId).HasDatabaseName("ix_repair_parts_spare_part_id");
    }
}
