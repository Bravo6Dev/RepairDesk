using System.Text;
using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class TechnicianPerformanceRendererTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProducesA4PortraitTahomaPdfWithoutWarnings(bool hasRows)
    {
        var first = new DateOnly(2026, 12, 1);
        var last = new DateOnly(2026, 12, 31);
        TechnicianPerformanceRow[] rows = hasRows
            ? [new(1, "خالد سالم", 3, 5, 2), new(2, "سارة أحمد", 0, 0, 0)]
            : [];
        var document = TechnicianPerformanceLayout.Create(rows, hasRows ? first : null, hasRows ? last : null, last);

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(document);
        var contents = Encoding.ASCII.GetString(pdf);

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Contains("Tahoma", contents);
        Assert.Matches(@"/MediaBox\s*\[\s*0\s+0\s+595(?:\.\d+)?\s+841(?:\.\d+)?\s*\]", contents);
        Assert.Empty(warnings);
    }
}
