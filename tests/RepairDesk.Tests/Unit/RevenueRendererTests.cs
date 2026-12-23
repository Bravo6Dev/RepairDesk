using System.Text;
using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class RevenueRendererTests
{
    [Theory]
    [InlineData(RevenueGrouping.Day)]
    [InlineData(RevenueGrouping.Month)]
    public async Task RevenueProducesTahomaPdfWithoutWarnings(RevenueGrouping grouping)
    {
        var first = new DateOnly(2026, 12, 1);
        var last = new DateOnly(2026, 12, 31);
        var data = new RevenueReport(grouping == RevenueGrouping.Day
            ? [new(first, 2, 1250.500m), new(first.AddDays(2), 1, 250m)]
            : [new(first, 3, 1500.500m)]);
        var document = RevenueLayout.Create(data, first, last, grouping, last);

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(document);

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Contains("Tahoma", Encoding.ASCII.GetString(pdf));
        Assert.Empty(warnings);
    }

    [Fact]
    public async Task NoMatchingPaymentsProducePdfWithoutWarnings()
    {
        var first = new DateOnly(2026, 12, 1);
        var last = new DateOnly(2026, 12, 31);
        var document = RevenueLayout.Create(new RevenueReport([]), first, last, RevenueGrouping.Day, last);

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(document);

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Empty(warnings);
    }
}
