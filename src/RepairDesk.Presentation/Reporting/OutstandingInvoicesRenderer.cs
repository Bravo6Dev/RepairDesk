using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Design;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal sealed record OutstandingInvoicesReportInput(
    OutstandingInvoicesReport Data, DateOnly? From, DateOnly? To, DateOnly PrintDate);

internal static class OutstandingInvoicesRenderer
{
    private const string Definition = "RepairDesk.Presentation.Reporting.OutstandingInvoices.rdlc";

    public static Task<(byte[] Pdf, IReadOnlyList<Warning> Warnings)> RenderPdfAsync(
        OutstandingInvoicesReportInput input) =>
        Task.Run(() => Render(input));

    private static (byte[] Pdf, IReadOnlyList<Warning> Warnings) Render(OutstandingInvoicesReportInput input)
    {
        using var report = new LocalReport();
        Bind(report, input);
        var pdf = report.Render("PDF", null, out _, out _, out _, out _, out var warnings);
        return (pdf, warnings ?? []);
    }

    public static void Bind(LocalReport report, OutstandingInvoicesReportInput input)
    {
        var (data, from, to, printDate) = input;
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
