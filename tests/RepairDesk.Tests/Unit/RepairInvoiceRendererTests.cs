using System.Text;
using System.Text.RegularExpressions;
using RepairDesk.Business;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Tests.Unit;

public class RepairInvoiceRendererTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task ShortInvoiceRendersOnOneA4PageWithoutWarnings(int partCount)
    {
        var (pdf, warnings) = await RenderAsync(partCount);

        Assert.Empty(warnings);
        Assert.Contains("Tahoma", pdf);
        Assert.Equal(1, PageCount(pdf));
        Assert.Matches(@"/MediaBox\s*\[\s*0\s+0\s+595(?:\.\d+)?\s+841(?:\.\d+)?\s*\]", pdf);
    }

    [Fact]
    public async Task LongInvoiceSpansSeveralPagesWithoutWarnings()
    {
        var (pdf, warnings) = await RenderAsync(100);

        Assert.Empty(warnings);
        Assert.InRange(PageCount(pdf), 3, 5);
    }

    [Fact]
    public async Task EachShortInvoiceStartsOnItsOwnPageInTheCombinedPdf()
    {
        var invoices = new[]
        {
            Invoice(0) with { InvoiceId = 3, InvoiceNumber = "INV-000003" },
            Invoice(2),
            Invoice(1) with { InvoiceId = 2, InvoiceNumber = "INV-000002" },
        };

        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(RepairInvoiceLayout.Create(invoices));

        Assert.Empty(warnings);
        Assert.Equal(3, PageCount(Encoding.ASCII.GetString(pdf)));
    }

    private static int PageCount(string pdf) => Regex.Count(pdf, @"/Type\s*/Page\b");

    private static async Task<(string Pdf, IReadOnlyList<Microsoft.Reporting.WinForms.Warning> Warnings)> RenderAsync(int partCount)
    {
        var (pdf, warnings) = await ReportRenderer.RenderPdfAsync(RepairInvoiceLayout.Create(Invoice(partCount)));
        Assert.True(pdf.AsSpan().StartsWith("%PDF-"u8));
        return (Encoding.ASCII.GetString(pdf), warnings);
    }

    private static RepairInvoiceReport Invoice(int partCount)
    {
        var lines = Enumerable.Range(1, partCount)
            .Select(n => new InvoiceLineItem($"قطعة SSD-{n:D3}", $"SSD-{n:D3}", 2, 15.250m, 30.500m)).ToArray();
        const decimal labor = 40m;
        var subtotal = labor + partCount * 30.500m;
        return new RepairInvoiceReport(1, "INV-000001", 5, "R-000005", "أحمد سالم", "0910000000",
            "Dell XPS لابتوب", "خالد Ali", new DateTime(2026, 12, 1, 23, 30, 0, DateTimeKind.Utc),
            labor, subtotal, 5m, subtotal - 5m, 20m, lines, []);
    }
}
