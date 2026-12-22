using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Forms;

internal sealed class OutstandingInvoicesPreview : Form
{
    public OutstandingInvoicesPreview(OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        Text = Strings.ReportOutstanding;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 720);

        var viewer = new ReportViewer { Dock = DockStyle.Fill, ProcessingMode = ProcessingMode.Local };
        Controls.Add(viewer);
        OutstandingInvoicesRenderer.Bind(viewer.LocalReport, data, from, to, printDate);
        Load += (_, _) =>
        {
            viewer.SetDisplayMode(DisplayMode.PrintLayout);
            viewer.RefreshReport();
        };
    }
}
