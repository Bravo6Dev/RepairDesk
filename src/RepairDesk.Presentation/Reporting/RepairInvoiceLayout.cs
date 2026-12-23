using System.Globalization;
using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Design;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class RepairInvoiceLayout
{
    public static ReportDocument Create(RepairInvoiceReport invoice)
    {
        var rows = invoice.Lines
            .Append(new InvoiceLineItem(Strings.LaborLine, "", 1, invoice.LaborAmount, invoice.LaborAmount))
            .Select(line => new
            {
                Name = line.PartName,
                Quantity = line.Quantity.ToString(CultureInfo.InvariantCulture),
                UnitPrice = Format.Money(line.UnitPrice),
                LineTotal = Format.Money(line.LineTotal),
            }).ToArray();

        return new ReportDocument($"{Strings.ReportRepairInvoice} {invoice.InvoiceNumber}", "RepairInvoice",
            [new ReportDataSource("InvoiceLines", rows)],
        [
            new ReportParameter("Number", invoice.InvoiceNumber),
            new ReportParameter("IssueDate", Format.Date(ReportingCalendar.LocalDate(invoice.IssuedAtUtc))),
            new ReportParameter("Customer", invoice.CustomerName),
            new ReportParameter("Phone", invoice.CustomerPhone),
            new ReportParameter("Device", invoice.DeviceName),
            new ReportParameter("Technician", invoice.TechnicianName ?? Strings.NoTechnicianAssigned),
            new ReportParameter("Status", Strings.PaymentStatusName(invoice.PaymentStatus)),
            new ReportParameter("Parts", Format.Total(invoice.PartsTotal)),
            new ReportParameter("Labor", Format.Total(invoice.LaborAmount)),
            new ReportParameter("Discount", Format.Total(invoice.Discount)),
            new ReportParameter("Total", Format.Total(invoice.Total)),
            new ReportParameter("Paid", Format.Total(invoice.PaidAmount)),
            new ReportParameter("Outstanding", Format.Total(invoice.Outstanding)),
        ]);
    }
}
