using System.Globalization;
using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Design;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class RepairInvoiceLayout
{
    public static ReportDocument Create(RepairInvoiceReport invoice) => Create([invoice]);

    public static ReportDocument Create(IReadOnlyList<RepairInvoiceReport> invoices)
    {
        var rows = invoices.SelectMany(BuildRows).ToArray();
        var title = invoices.Count == 1
            ? $"{Strings.ReportRepairInvoice} {invoices[0].InvoiceNumber}"
            : Strings.ReportCustomerActivity;
        return new ReportDocument(title, "RepairInvoice", [new ReportDataSource("InvoiceLines", rows)], []);
    }

    private static IEnumerable<object> BuildRows(RepairInvoiceReport invoice, int position)
    {
        return invoice.Lines
            .Append(new InvoiceLineItem(Strings.LaborLine, "", 1, invoice.LaborAmount, invoice.LaborAmount))
            .Select(line => new
            {
                Position = position,
                Number = invoice.InvoiceNumber,
                IssueDate = Format.Date(ReportingCalendar.LocalDate(invoice.IssuedAtUtc)),
                Customer = invoice.CustomerName,
                Phone = invoice.CustomerPhone,
                Device = invoice.DeviceName,
                Technician = invoice.TechnicianName ?? Strings.NoTechnicianAssigned,
                Status = Strings.PaymentStatusName(invoice.PaymentStatus),
                Parts = Format.Total(invoice.PartsTotal),
                Labor = Format.Total(invoice.LaborAmount),
                Discount = Format.Total(invoice.Discount),
                Total = Format.Total(invoice.Total),
                Paid = Format.Total(invoice.PaidAmount),
                Outstanding = Format.Total(invoice.Outstanding),
                Name = line.PartName,
                Quantity = line.Quantity.ToString(CultureInfo.InvariantCulture),
                UnitPrice = Format.Money(line.UnitPrice),
                LineTotal = Format.Money(line.LineTotal),
            });
    }
}
