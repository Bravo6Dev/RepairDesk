using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class TechnicianPerformanceLayout
{
    public static ReportDocument Create(IReadOnlyList<TechnicianPerformanceRow> rows, DateOnly? from, DateOnly? to, DateOnly printDate) =>
        new(Strings.ReportTechnicians, "TechnicianPerformance",
            [new ReportDataSource("TechnicianPerformance", rows)],
        [
            new ReportParameter("AppName", Strings.AppName),
            new ReportParameter("FromDate", from is { } first ? Format.Date(first) : Strings.ReportUnspecifiedDate),
            new ReportParameter("ToDate", to is { } last ? Format.Date(last) : Strings.ReportUnspecifiedDate),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("Summary", Summary(rows)),
            new ReportParameter("HasRows", (rows.Count > 0).ToString()),
        ]);

    public static string Summary(IReadOnlyList<TechnicianPerformanceRow> rows) =>
        $"{Strings.ReportActiveOrders} {rows.Sum(r => r.Active)}    {Strings.CompletedCount} {rows.Sum(r => r.Completed)}    {Strings.DeliveredCount} {rows.Sum(r => r.Delivered)}";
}
