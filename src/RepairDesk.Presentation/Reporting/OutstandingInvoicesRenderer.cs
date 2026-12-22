using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Design;

namespace RepairDesk.Presentation.Reporting;

internal static class OutstandingInvoicesRenderer
{
    private const string Definition = "RepairDesk.Presentation.Reporting.OutstandingInvoices.rdlc";

    public static Task<(byte[] Pdf, IReadOnlyList<Warning> Warnings)> RenderPdfAsync(
        OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate) =>
        Task.Run(() => Render(data, from, to, printDate));

    public static (byte[] Pdf, IReadOnlyList<Warning> Warnings) Render(
        OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        using var report = new LocalReport();
        Bind(report, data, from, to, printDate);
        var pdf = report.Render("PDF", null, out _, out _, out _, out _, out var warnings);
        return (pdf, warnings ?? []);
    }

    public static void Bind(LocalReport report, OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        // Report expressions run unsandboxed. The only definition is the embedded layout.
        using var definition = typeof(OutstandingInvoicesRenderer).Assembly.GetManifestResourceStream(Definition)
            ?? throw new InvalidOperationException($"Missing embedded report definition: {Definition}");
        report.LoadReportDefinition(definition);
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
        report.DataSources.Add(new ReportDataSource("OutstandingInvoices", rows));
        report.SetParameters(
        [
            new ReportParameter("FromDate", from is { } first ? Format.Date(first) : ""),
            new ReportParameter("ToDate", to is { } last ? Format.Date(last) : ""),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("InvoiceTotal", Format.Money(data.Rows.Sum(row => row.Total))),
            new ReportParameter("PaidTotal", Format.Money(data.Rows.Sum(row => row.PaidAmount))),
            new ReportParameter("OutstandingTotal", Format.Money(data.TotalRemaining)),
            new ReportParameter("HasInvoices", (rows.Length > 0).ToString()),
        ]);
    }
}
