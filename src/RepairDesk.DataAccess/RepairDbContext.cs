using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.DataAccess;

public class RepairDbContext(DbContextOptions<RepairDbContext> options) : DbContext(options)
{
    public const string RepairNumberSequence = "repair_number_seq";
    public const string InvoiceNumberSequence = "invoice_number_seq";

    public DbSet<StaffAccount> StaffAccounts => Set<StaffAccount>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<RepairStatusHistory> RepairStatusHistory => Set<RepairStatusHistory>();
    public DbSet<RepairApproval> RepairApprovals => Set<RepairApproval>();
    public DbSet<RepairPart> RepairParts => Set<RepairPart>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<int>(RepairNumberSequence).StartsAt(1).IncrementsBy(1);
        modelBuilder.HasSequence<int>(InvoiceNumberSequence).StartsAt(1).IncrementsBy(1);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RepairDbContext).Assembly);
    }
}
