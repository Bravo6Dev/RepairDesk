using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.CustomerId).HasColumnName("customer_id");
        builder.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Brand).HasColumnName("brand").HasMaxLength(Device.MaxBrandLength).IsRequired();
        builder.Property(x => x.Model).HasColumnName("model").HasMaxLength(Device.MaxModelLength).IsRequired();
        builder.Property(x => x.SerialNumber).HasColumnName("serial_number").HasMaxLength(Device.MaxSerialNumberLength);
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(Device.MaxNotesLength);

        builder.HasOne(x => x.Customer)
            .WithMany(x => x.Devices)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CustomerId).HasDatabaseName("ix_devices_customer_id");
        builder.HasIndex(x => x.SerialNumber).HasDatabaseName("ix_devices_serial_number");

        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
