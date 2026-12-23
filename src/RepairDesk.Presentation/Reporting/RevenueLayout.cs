using System.Globalization;
using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal static class RevenueLayout
{
    public static ReportDocument Create(RevenueReport data, DateOnly from, DateOnly to, RevenueGrouping grouping, DateOnly printDate)
    {
        var rows = data.Rows.Select(row => new
        {
            Period = PeriodText(row.PeriodStart, grouping),
            PaymentCount = row.PaymentCount.ToString(CultureInfo.InvariantCulture),
            Total = Format.Money(row.Total),
        }).ToArray();

        return new ReportDocument(Strings.ReportRevenue, "Revenue",
            [new ReportDataSource("Revenue", rows)],
        [
            new ReportParameter("AppName", Strings.AppName),
            new ReportParameter("FromDate", Format.Date(from)),
            new ReportParameter("ToDate", Format.Date(to)),
            new ReportParameter("Grouping", grouping == RevenueGrouping.Month ? Strings.GroupByMonth : Strings.GroupByDay),
            new ReportParameter("PrintDate", Format.Date(printDate)),
            new ReportParameter("RevenueTotal", Format.Total(data.Total)),
            new ReportParameter("HasPayments", (rows.Length > 0).ToString()),
        ]);
    }

    public static string PeriodText(DateOnly periodStart, RevenueGrouping grouping) =>
        grouping == RevenueGrouping.Month ? Format.Month(periodStart) : Format.Date(periodStart);
}
