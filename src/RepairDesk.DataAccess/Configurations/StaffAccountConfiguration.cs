using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class StaffAccountConfiguration : IEntityTypeConfiguration<StaffAccount>
{
    public void Configure(EntityTypeBuilder<StaffAccount> builder)
    {
        builder.ToTable("staff_accounts", table => table.HasCheckConstraint(
            "ck_staff_accounts_phone_number", "phone_number ~ '^09[1-4][0-9]{7}$'"));

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.DisplayName).HasColumnName("display_name")
            .HasMaxLength(StaffAccount.MaxDisplayNameLength).IsRequired();
        builder.Property(x => x.PhoneNumber).HasColumnName("phone_number")
            .HasMaxLength(StaffAccount.PhoneNumberLength).IsRequired();
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(x => x.PasswordSalt).HasColumnName("password_salt").IsRequired();
        builder.Property(x => x.Iterations).HasColumnName("iterations");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.ProfilePhoto).HasColumnName("profile_photo").HasColumnType("bytea");

        builder.HasIndex(x => x.PhoneNumber).IsUnique().HasDatabaseName(ConstraintNames.StaffAccountPhoneNumberUnique);

        // PostgreSQL system column xmin as optimistic concurrency token (design doc section 2).
        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
