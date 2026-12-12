using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(Customer.MaxFullNameLength).IsRequired();
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(Customer.MaxPhoneLength).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(Customer.MaxEmailLength);
        builder.Property(x => x.Address).HasColumnName("address").HasMaxLength(Customer.MaxAddressLength);
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(Customer.MaxNotesLength);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Phone).HasDatabaseName("ix_customers_phone");
        builder.HasIndex(x => x.FullName).HasDatabaseName("ix_customers_full_name");

        builder.Navigation(x => x.Devices).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
