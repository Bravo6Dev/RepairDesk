using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class MostUsedPartsLayout
{
    public static ReportDocument Create(IReadOnlyList<MostUsedPartRow> rows, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        var details = rows.Select(row => new { row.Name, row.NetQuantity, NetValue = Format.Money(row.NetValue) }).ToArray();
        return new ReportDocument(Strings.ReportMostUsedParts, "MostUsedParts",
            [new ReportDataSource("MostUsedParts", details)],
        [
            new ReportParameter("AppName", Strings.AppName),
            new ReportParameter("FromDate", from is { } first ? Format.Date(first) : Strings.ReportUnspecifiedDate),
            new ReportParameter("ToDate", to is { } last ? Format.Date(last) : Strings.ReportUnspecifiedDate),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("Summary", $"{Strings.ReportUsedPartsTotal}   {TotalQuantity(rows)}"),
            new ReportParameter("HasRows", (details.Length > 0).ToString()),
        ]);
    }

    public static string TotalQuantity(IReadOnlyList<MostUsedPartRow> rows) => string.Format(Strings.ReportUsedPartCount, rows.Sum(r => (long)r.NetQuantity));
}
