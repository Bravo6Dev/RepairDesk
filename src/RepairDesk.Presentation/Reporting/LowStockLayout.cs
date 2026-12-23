using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class LowStockLayout
{
    public static ReportDocument Create(IReadOnlyList<LowStockRow> rows, DateOnly printDate)
    {
        var details = rows.Select(row => new { row.Name, row.Quantity, row.MinStock, Status = StatusText(row) }).ToArray();
        return new ReportDocument(Strings.ReportLowStock, "LowStock",
            [new ReportDataSource("LowStock", details)],
        [
            new ReportParameter("AppName", Strings.AppName),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("Summary", $"{Strings.ReportStockReviewTotal}   {PartCount(rows)}"),
            new ReportParameter("HasRows", (details.Length > 0).ToString()),
        ]);
    }

    public static string StatusText(LowStockRow row) => row.Quantity == 0 ? Strings.InventoryOutBadge : Strings.InventoryLowStock;

    public static string PartCount(IReadOnlyList<LowStockRow> rows) => $"{rows.Count} أصناف";
}
