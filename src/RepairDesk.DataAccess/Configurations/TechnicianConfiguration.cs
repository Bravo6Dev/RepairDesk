using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class TechnicianConfiguration : IEntityTypeConfiguration<Technician>
{
    public void Configure(EntityTypeBuilder<Technician> builder)
    {
        builder.ToTable("technicians");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(Technician.MaxFullNameLength).IsRequired();
        builder.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(Technician.MaxPhoneLength).IsRequired();
        builder.Property(x => x.Specialization).HasColumnName("specialization")
            .HasMaxLength(Technician.MaxSpecializationLength).IsRequired();

        builder.HasIndex(x => x.FullName).HasDatabaseName("ix_technicians_full_name");

        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
