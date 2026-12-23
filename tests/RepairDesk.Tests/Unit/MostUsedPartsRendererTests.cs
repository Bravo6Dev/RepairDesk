using System.Text;
using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class MostUsedPartsRendererTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProducesA4PortraitTahomaPdfWithoutWarnings(bool hasRows)
    {
        var from = new DateOnly(2026, 12, 1);
        var to = new DateOnly(2026, 12, 31);
        MostUsedPartRow[] rows = hasRows ? [new(1, "قرص SSD", "SSD-1", 2, 300m)] : [];
        var document = MostUsedPartsLayout.Create(rows, from, to, to);

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(document);
        var contents = Encoding.ASCII.GetString(pdf);

        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        Assert.Contains("Tahoma", contents);
        Assert.Matches(@"/MediaBox\s*\[\s*0\s+0\s+595(?:\.\d+)?\s+841(?:\.\d+)?\s*\]", contents);
        Assert.Empty(warnings);
    }
}
