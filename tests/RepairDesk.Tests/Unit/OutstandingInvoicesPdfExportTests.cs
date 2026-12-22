using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class OutstandingInvoicesPdfExportTests
{
    [Fact]
    public async Task ExportProducesPdfWithoutWarnings()
    {
        var data = new OutstandingInvoicesReport(
        [
            new(1, "INV-2026-001", 10, "R-2026-010", "سارة Ali",
                new DateTime(2026, 12, 3, 8, 0, 0, DateTimeKind.Utc), 250m, 50m),
        ]);

        var (pdf, warnings) = await OutstandingInvoicesRenderer.RenderPdfAsync(
            data, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 23));

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Empty(warnings);
    }
}
