using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Design;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class OutstandingInvoicesLayout
{
    public static ReportDocument Create(OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        var rows = data.Rows.Select(row => new
        {
            row.InvoiceNumber,
            row.RepairNumber,
            row.CustomerName,
            IssueDate = Format.Date(ReportingCalendar.LocalDate(row.IssuedAtUtc)),
            Total = Format.Money(row.Total),
            PaidAmount = Format.Money(row.PaidAmount),
            Remaining = Format.Money(row.Remaining),
        }).ToArray();
        return new ReportDocument(Strings.ReportOutstanding, "OutstandingInvoices",
            [new ReportDataSource("OutstandingInvoices", rows)],
        [
            new ReportParameter("AppName", Strings.AppName),
            new ReportParameter("FromDate", from is { } first ? Format.Date(first) : ""),
            new ReportParameter("ToDate", to is { } last ? Format.Date(last) : ""),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("InvoiceTotal", Format.Money(data.Total)),
            new ReportParameter("PaidTotal", Format.Money(data.PaidAmount)),
            new ReportParameter("OutstandingTotal", Format.Money(data.TotalRemaining)),
            new ReportParameter("HasInvoices", (rows.Length > 0).ToString()),
        ]);
    }
}
