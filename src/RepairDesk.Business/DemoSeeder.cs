using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>What the demo seed created.</summary>
public sealed record DemoSeedResult(int Customers, int Devices, int Technicians, int Parts, int Repairs);

/// <summary>
/// Explicit demo seed. It goes through the real services, so every rule (lifecycle, stock, invoice, payment, delivery) is
/// applied exactly as in the app. It creates no staff account and no credentials: the first account made in the app is the
/// actor. It runs only against a database with no customers, technicians, parts or repairs, and it is all-or-nothing in
/// intent: the emptiness check happens first, and a mid-way failure leaves the partial data for the operator to clear.
/// All names, phones and serials are invented.
/// </summary>
public class DemoSeeder(
    IDbContextFactory<RepairDbContext> contextFactory,
    CustomerService customers,
    DeviceService devices,
    TechnicianService technicians,
    InventoryService inventory,
    RepairService repairs,
    BillingService billing)
{
    public async Task<DemoSeedResult> SeedAsync(CancellationToken cancellationToken = default)
    {
        int staff;
        await using (var context = await contextFactory.CreateDbContextAsync(cancellationToken))
        {
            staff = await context.StaffAccounts.OrderBy(s => s.Id).Select(s => s.Id).FirstOrDefaultAsync(cancellationToken);
            if (staff == 0)
            {
                throw new BusinessRuleException(Messages.SeedNeedsStaffAccount, BusinessRuleCode.NoStaffAccount);
            }

            if (await context.Customers.AnyAsync(cancellationToken) || await context.Technicians.AnyAsync(cancellationToken)
                || await context.SpareParts.AnyAsync(cancellationToken) || await context.RepairOrders.AnyAsync(cancellationToken))
            {
                throw new BusinessRuleException(Messages.DemoDataAlreadyExists, BusinessRuleCode.DemoDataAlreadyExists);
            }
        }

        var khaled = await technicians.CreateAsync(new TechnicianInput("خالد سالم", "0911000001", "أجهزة محمولة"), cancellationToken);
        var yasser = await technicians.CreateAsync(new TechnicianInput("ياسر عمر", "0911000002", "طابعات وشاشات"), cancellationToken);

        var ssd = await inventory.CreateAsync(new SparePartInput("قرص SSD سعة 512", "SSD-512", "تخزين", 150m, 220m, 3), 10, staff, cancellationToken);
        var ram = await inventory.CreateAsync(new SparePartInput("ذاكرة DDR4 سعة 8", "RAM-8", "ذاكرة", 60m, 95m, 3), 8, staff, cancellationToken);
        var screen = await inventory.CreateAsync(new SparePartInput("شاشة لابتوب 15.6", "SCR-156", "شاشات", 280m, 380m, 2), 3, staff, cancellationToken);
        var toner = await inventory.CreateAsync(new SparePartInput("حبر طابعة أسود", "INK-BLK", "مستهلكات", 25m, 40m, 4), 8, staff, cancellationToken);

        var c1 = await customers.CreateAsync(new CustomerInput("أحمد علي", "0921000001", null, "طرابلس", null), cancellationToken);
        var c2 = await customers.CreateAsync(new CustomerInput("سارة محمد", "0921000002", null, "بنغازي", null), cancellationToken);
        var c3 = await customers.CreateAsync(new CustomerInput("عمر حسن", "0921000003", null, "مصراتة", null), cancellationToken);

        var d1 = await devices.AddAsync(c1, new DeviceInput(DeviceType.Laptop, "Dell", "Latitude 5420", "DEMO-SN-0001", null), cancellationToken);
        var d2 = await devices.AddAsync(c1, new DeviceInput(DeviceType.Printer, "HP", "LaserJet 1020", "DEMO-SN-0002", null), cancellationToken);
        var d3 = await devices.AddAsync(c2, new DeviceInput(DeviceType.Laptop, "Lenovo", "ThinkPad T14", "DEMO-SN-0003", null), cancellationToken);
        var d4 = await devices.AddAsync(c2, new DeviceInput(DeviceType.Desktop, "Acer", "Aspire TC", "DEMO-SN-0004", null), cancellationToken);
        var d5 = await devices.AddAsync(c3, new DeviceInput(DeviceType.Monitor, "Samsung", "S24", "DEMO-SN-0005", null), cancellationToken);
        var d6 = await devices.AddAsync(c3, new DeviceInput(DeviceType.Laptop, "HP", "ProBook 450", "DEMO-SN-0006", null), cancellationToken);

        // 1. Delivered: SSD, labor, fully paid, then delivered.
        var delivered = await ApprovedAsync(d1, "بطء شديد في التشغيل", khaled, "القرص بحاجة لاستبدال", 400m, staff, cancellationToken);
        await repairs.ConsumePartAsync(delivered, ssd, 1, staff, await VersionAsync(delivered, cancellationToken), cancellationToken);
        await repairs.SetLaborCostAsync(delivered, 100m, await VersionAsync(delivered, cancellationToken), cancellationToken);
        await repairs.CompleteAsync(delivered, staff, await VersionAsync(delivered, cancellationToken), cancellationToken);
        var invoice1 = await billing.CreateInvoiceAsync(delivered, 0m, await VersionAsync(delivered, cancellationToken), cancellationToken);
        var detail1 = (await billing.GetByRepairAsync(delivered, cancellationToken))!;
        await billing.RecordPaymentAsync(invoice1, detail1.Total, staff, detail1.Version, cancellationToken);
        await billing.DeliverAsync(delivered, staff, await VersionAsync(delivered, cancellationToken), cancellationToken);

        // 2. Completed and invoiced, partly paid: shows up as outstanding.
        var partial = await ApprovedAsync(d3, "الشاشة مكسورة", khaled, "استبدال الشاشة", 500m, staff, cancellationToken);
        await repairs.ConsumePartAsync(partial, screen, 2, staff, await VersionAsync(partial, cancellationToken), cancellationToken);
        await repairs.SetLaborCostAsync(partial, 120m, await VersionAsync(partial, cancellationToken), cancellationToken);
        await repairs.ReapproveAsync(partial, 880m, "التكلفة الفعلية أعلى من التقدير", staff, await VersionAsync(partial, cancellationToken), cancellationToken);
        await repairs.CompleteAsync(partial, staff, await VersionAsync(partial, cancellationToken), cancellationToken);
        var invoice2 = await billing.CreateInvoiceAsync(partial, 0m, await VersionAsync(partial, cancellationToken), cancellationToken);
        var detail2 = (await billing.GetByRepairAsync(partial, cancellationToken))!;
        await billing.RecordPaymentAsync(invoice2, 300m, staff, detail2.Version, cancellationToken);

        // 3. Completed, not yet invoiced.
        var completed = await ApprovedAsync(d4, "لا يعمل الجهاز", yasser, "تنظيف وصيانة عامة", 150m, staff, cancellationToken);
        await repairs.SetLaborCostAsync(completed, 150m, await VersionAsync(completed, cancellationToken), cancellationToken);
        await repairs.CompleteAsync(completed, staff, await VersionAsync(completed, cancellationToken), cancellationToken);

        // 4. In progress with a part consumed.
        var inProgress = await ApprovedAsync(d2, "الطابعة لا تسحب الورق", yasser, "استبدال الحبر وتنظيف الطابعة", 120m, staff, cancellationToken);
        await repairs.ConsumePartAsync(inProgress, toner, 1, staff, await VersionAsync(inProgress, cancellationToken), cancellationToken);

        // 5. Awaiting customer approval.
        var awaiting = await repairs.ReceiveAsync(d5, "الشاشة لا تعرض صورة", staff, cancellationToken);
        await repairs.AssignTechnicianAsync(awaiting, yasser, await VersionAsync(awaiting, cancellationToken), cancellationToken);
        await repairs.StartDiagnosisAsync(awaiting, staff, await VersionAsync(awaiting, cancellationToken), cancellationToken);
        await repairs.RecordDiagnosisAsync(awaiting, "عطل في لوحة التغذية", 200m, await VersionAsync(awaiting, cancellationToken), cancellationToken);
        await repairs.SendForApprovalAsync(awaiting, staff, await VersionAsync(awaiting, cancellationToken), cancellationToken);

        // 6. Cancelled after a part was consumed: the part goes back to stock.
        var cancelled = await ApprovedAsync(d6, "لا يقلع النظام", khaled, "استبدال الذاكرة", 180m, staff, cancellationToken);
        await repairs.ConsumePartAsync(cancelled, ram, 5, staff, await VersionAsync(cancelled, cancellationToken), cancellationToken);
        await repairs.CancelAsync(
            cancelled, "رفض العميل التكلفة", [new PartReturnInput(ram, 5)], staff, await VersionAsync(cancelled, cancellationToken), cancellationToken);

        // 7. Freshly received, nothing done yet.
        var c4 = await customers.CreateAsync(new CustomerInput("ليلى إبراهيم", "0921000004", null, null, null), cancellationToken);
        var d7 = await devices.AddAsync(c4, new DeviceInput(DeviceType.Laptop, "Asus", "VivoBook 15", "DEMO-SN-0007", null), cancellationToken);
        var received = await repairs.ReceiveAsync(d7, "الجهاز يسخن ويتوقف", staff, cancellationToken);

        // 8. Diagnosing: technician assigned and diagnosis started, estimate not recorded yet.
        var d8 = await devices.AddAsync(c4, new DeviceInput(DeviceType.Desktop, "Dell", "OptiPlex 3080", "DEMO-SN-0008", null), cancellationToken);
        var diagnosing = await repairs.ReceiveAsync(d8, "الجهاز لا يعمل بعد انقطاع الكهرباء", staff, cancellationToken);
        await repairs.AssignTechnicianAsync(diagnosing, yasser, await VersionAsync(diagnosing, cancellationToken), cancellationToken);
        await repairs.StartDiagnosisAsync(diagnosing, staff, await VersionAsync(diagnosing, cancellationToken), cancellationToken);

        // Counts come from the ids the services actually returned, not from constants.
        return new DemoSeedResult(
            Customers: new[] { c1, c2, c3, c4 }.Distinct().Count(),
            Devices: new[] { d1, d2, d3, d4, d5, d6, d7, d8 }.Distinct().Count(),
            Technicians: new[] { khaled, yasser }.Distinct().Count(),
            Parts: new[] { ssd, ram, screen, toner }.Distinct().Count(),
            Repairs: new[] { delivered, partial, completed, inProgress, awaiting, cancelled, received, diagnosing }.Distinct().Count());
    }

    private async Task<uint> VersionAsync(int repairId, CancellationToken cancellationToken) =>
        (await repairs.GetAsync(repairId, cancellationToken)).Version;

    /// <summary>Receives a repair and takes it to InProgress with an approved estimate.</summary>
    private async Task<int> ApprovedAsync(
        int deviceId, string issue, int technician, string diagnosis, decimal estimate, int staff, CancellationToken cancellationToken)
    {
        var id = await repairs.ReceiveAsync(deviceId, issue, staff, cancellationToken);
        await repairs.AssignTechnicianAsync(id, technician, await VersionAsync(id, cancellationToken), cancellationToken);
        await repairs.StartDiagnosisAsync(id, staff, await VersionAsync(id, cancellationToken), cancellationToken);
        await repairs.RecordDiagnosisAsync(id, diagnosis, estimate, await VersionAsync(id, cancellationToken), cancellationToken);
        await repairs.SendForApprovalAsync(id, staff, await VersionAsync(id, cancellationToken), cancellationToken);
        await repairs.ApproveAsync(id, estimate, null, staff, await VersionAsync(id, cancellationToken), cancellationToken);
        return id;
    }
}
