using System.Text;
using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class LowStockRendererTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProducesA4PortraitTahomaPdfWithoutWarnings(bool hasRows)
    {
        var date = new DateOnly(2026, 12, 23);
        LowStockRow[] rows = hasRows ? [new(1, "كابل USB", "CBL-1", "ملحقات", 0, 2), new(2, "بطارية", "BAT-1", "طاقة", 5, 5)] : [];
        var document = LowStockLayout.Create(rows, date);

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(document);
        var contents = Encoding.ASCII.GetString(pdf);

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Contains("Tahoma", contents);
        Assert.Matches(@"/MediaBox\s*\[\s*0\s+0\s+595(?:\.\d+)?\s+841(?:\.\d+)?\s*\]", contents);
        Assert.Empty(warnings);
    }
}
