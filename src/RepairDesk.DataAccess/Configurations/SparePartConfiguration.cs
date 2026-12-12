using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class SparePartConfiguration : IEntityTypeConfiguration<SparePart>
{
    public void Configure(EntityTypeBuilder<SparePart> builder)
    {
        builder.ToTable("spare_parts", table =>
        {
            table.HasCheckConstraint(ConstraintNames.SparePartQuantityNonNegative, "quantity >= 0");
            table.HasCheckConstraint(ConstraintNames.SparePartPricesNonNegative, "purchase_price >= 0 AND selling_price >= 0");
            table.HasCheckConstraint(ConstraintNames.SparePartMinStockNonNegative, "min_stock >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(SparePart.MaxNameLength).IsRequired();
        builder.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(SparePart.MaxSkuLength).IsRequired();
        builder.Property(x => x.Category).HasColumnName("category").HasMaxLength(SparePart.MaxCategoryLength).IsRequired();
        builder.Property(x => x.PurchasePrice).HasColumnName("purchase_price").HasColumnType("numeric(12,3)");
        builder.Property(x => x.SellingPrice).HasColumnName("selling_price").HasColumnType("numeric(12,3)");
        builder.Property(x => x.Quantity).HasColumnName("quantity");
        builder.Property(x => x.MinStock).HasColumnName("min_stock");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone");

        builder.Ignore(x => x.IsLowStock);

        builder.HasIndex(x => x.Sku).IsUnique().HasDatabaseName(ConstraintNames.SparePartSkuUnique);
        builder.HasIndex(x => x.Category).HasDatabaseName("ix_spare_parts_category");

        builder.HasMany(x => x.Movements)
            .WithOne()
            .HasForeignKey(x => x.SparePartId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);

        // PostgreSQL system column xmin as the optimistic concurrency token for the stored quantity (ADR 0002).
        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
