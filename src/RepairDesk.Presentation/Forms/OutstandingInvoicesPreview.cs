using Microsoft.Reporting.WinForms;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Forms;

internal sealed class OutstandingInvoicesPreview : Form
{
    private readonly ReportViewer _viewer = new()
    {
        Dock = DockStyle.Fill,
        ProcessingMode = ProcessingMode.Local,
        RightToLeft = RightToLeft.Yes,
        ShowBackButton = false,
        ShowContextMenu = false,
        ShowDocumentMapButton = false,
        DocumentMapCollapsed = true,
        ShowExportButton = false,
        ShowFindControls = false,
        ShowPrintButton = false,
        ShowPromptAreaButton = false,
        PromptAreaCollapsed = true,
        ShowRefreshButton = false,
        ShowStopButton = false,
        WaitControlDisplayAfter = 0,
        Messages = new ArabicReportViewerMessages(),
    };
    private readonly ToolStripButton _print = new(Strings.ReportPrint) { Enabled = false };
    private readonly ToolStripButton _export = new(Strings.ReportExportPdf) { Enabled = false };
    private readonly ToolStripLabel _loading = new(Strings.Loading);
    private readonly OutstandingInvoicesReport _data;
    private readonly DateOnly? _from;
    private readonly DateOnly? _to;
    private readonly DateOnly _printDate;
    private bool _exporting;

    public OutstandingInvoicesPreview(OutstandingInvoicesReport data, DateOnly? from, DateOnly? to, DateOnly printDate)
    {
        _data = data;
        _from = from;
        _to = to;
        _printDate = printDate;

        Text = Strings.ReportOutstanding;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 720);
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;

        var actions = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        actions.Items.AddRange([_print, _export, _loading]);
        Controls.AddRange([_viewer, actions]);

        _viewer.LocalReport.DisplayName = Strings.ReportOutstanding;
        _viewer.ReportError += (_, e) =>
        {
            e.Handled = true;
            FailureLog.Write("report preview", e.Exception);
            BeginInvoke(() => DialogResult = DialogResult.Abort);
        };
        _viewer.StatusChanged += (_, _) => UpdateActions();
        _print.Click += (_, _) => PrintReport();
        _export.Click += async (_, _) => await ExportPdfAsync();

        // Setting print layout starts the viewer's background render.
        Shown += (_, _) => _viewer.SetDisplayMode(DisplayMode.PrintLayout);
    }

    public Task PrepareAsync()
    {
        // SetParameters compiles expressions. Only the local report is used on the
        // worker, before the form is shown and the viewer can access it.
        var report = _viewer.LocalReport;
        return Task.Run(() => OutstandingInvoicesRenderer.Bind(report, _data, _from, _to, _printDate));
    }

    private void UpdateActions()
    {
        var status = _viewer.CurrentStatus;
        _print.Enabled = status.CanPrint && !_exporting;
        _export.Enabled = status.CanExport && !_exporting;
        _loading.Visible = status.InCancelableOperation || _exporting;
    }

    private void PrintReport()
    {
        try
        {
            _viewer.PrintDialog();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("report print", ex);
            Dialogs.Error(this, Strings.ReportPrintFailed);
        }
    }

    private async Task ExportPdfAsync()
    {
        using var dialog = new SaveFileDialog
        {
            Title = Strings.ReportExportPdf,
            Filter = "مستند PDF (*.pdf)|*.pdf",
            DefaultExt = "pdf",
            FileName = Strings.ReportOutstanding,
        };

        _exporting = true;
        UpdateActions();
        try
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var (pdf, _) = await OutstandingInvoicesRenderer.RenderPdfAsync(_data, _from, _to, _printDate);
            if (!IsDisposed) await File.WriteAllBytesAsync(dialog.FileName, pdf);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("report PDF export", ex);
            if (!IsDisposed) Dialogs.Error(this, Strings.ReportExportFailed);
        }
        finally
        {
            _exporting = false;
            if (!IsDisposed) UpdateActions();
        }
    }
}
