using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class OutstandingInvoicesRendererTests
{
    [Fact]
    public async Task NoMatchingInvoicesProducePdfWithoutWarnings()
    {
        var input = new OutstandingInvoicesReportInput(
            new OutstandingInvoicesReport([]),
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 23));

        var (pdf, warnings) = await OutstandingInvoicesRenderer.RenderPdfAsync(input);
        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Empty(warnings);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task OutstandingInvoicesProducePdfWithoutWarnings(bool hasStartDate, bool hasEndDate)
    {
        var data = new OutstandingInvoicesReport(
        [
            new(1, "INV-2026-001", 10, "R-2026-010", "أحمد سالم",
                new DateTime(2026, 12, 1, 23, 30, 0, DateTimeKind.Utc), 1200.500m, 200m),
            new(2, "INV-2026-002", 11, "R-2026-011", "سارة Ali",
                new DateTime(2026, 12, 3, 8, 0, 0, DateTimeKind.Utc), 250m, 0m),
        ]);

        var input = new OutstandingInvoicesReportInput(
            data,
            hasStartDate ? new DateOnly(2026, 12, 1) : null,
            hasEndDate ? new DateOnly(2026, 12, 31) : null,
            new DateOnly(2026, 12, 23));

        var (pdf, warnings) = await OutstandingInvoicesRenderer.RenderPdfAsync(input);
        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Empty(warnings);
    }
}
