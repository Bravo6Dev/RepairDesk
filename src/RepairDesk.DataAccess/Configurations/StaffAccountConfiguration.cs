using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess.Configurations;

public class StaffAccountConfiguration : IEntityTypeConfiguration<StaffAccount>
{
    public void Configure(EntityTypeBuilder<StaffAccount> builder)
    {
        builder.ToTable("staff_accounts");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();

        builder.Property(x => x.Username).HasColumnName("username")
            .HasMaxLength(StaffAccount.MaxUsernameLength).IsRequired();
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(x => x.PasswordSalt).HasColumnName("password_salt").IsRequired();
        builder.Property(x => x.Iterations).HasColumnName("iterations");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone");

        builder.HasIndex(x => x.Username).IsUnique().HasDatabaseName(ConstraintNames.StaffAccountUsernameUnique);

        // PostgreSQL system column xmin as optimistic concurrency token (design doc section 2).
        builder.Property<uint>("xmin").HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
