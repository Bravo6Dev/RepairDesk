using Microsoft.Reporting.WinForms;

namespace RepairDesk.Presentation.Reporting;

/// <summary>Named embedded layout and its data, shared by preview, printing and PDF export.</summary>
internal sealed record ReportDocument(
    string Title, string Layout, IReadOnlyList<ReportDataSource> DataSources, IReadOnlyList<ReportParameter> Parameters);

internal static class ReportRenderer
{
    public static Task<(byte[] Pdf, IReadOnlyList<Warning> Warnings)> RenderPdfAsync(ReportDocument document) =>
        Task.Run<(byte[] Pdf, IReadOnlyList<Warning> Warnings)>(() =>
        {
            using var report = new LocalReport();
            Bind(report, document);
            var pdf = report.Render("PDF", null, out _, out _, out _, out _, out var warnings);
            return (pdf, warnings ?? []);
        });

    public static void Bind(LocalReport report, ReportDocument document)
    {
        // RDLC expressions execute unsandboxed. Resolve layouts exclusively from Presentation's resources.
        var resource = $"{typeof(ReportRenderer).Namespace}.{document.Layout}.rdlc";
        using var definition = typeof(ReportRenderer).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing embedded report definition: {resource}");
        report.LoadReportDefinition(definition);
        foreach (var source in document.DataSources)
            report.DataSources.Add(new ReportDataSource(source.Name, source.Value));
        report.SetParameters(document.Parameters);
    }
}
