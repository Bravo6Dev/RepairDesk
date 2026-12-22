using Microsoft.Reporting.WinForms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Forms;

internal sealed class OutstandingInvoicesPreview : AppForm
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
    private readonly OutstandingInvoicesReportInput _input;
    private bool _exporting;

    public OutstandingInvoicesPreview(OutstandingInvoicesReportInput input)
    {
        _input = input;

        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Strings.ReportOutstanding;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 720);

        var actions = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        actions.Items.AddRange([_print, _export, _loading]);
        Controls.AddRange([_viewer, actions]);

        _viewer.LocalReport.DisplayName = Strings.ReportOutstanding;
        _viewer.ReportError += (_, e) =>
        {
            e.Handled = true;
            FailureLog.Write("report preview", e.Exception);
            if (Disposing || IsDisposed || !IsHandleCreated) return;

            try
            {
                BeginInvoke(() => DialogResult = DialogResult.Abort);
            }
            catch (InvalidOperationException) when (Disposing || IsDisposed || !IsHandleCreated)
            {
                // The preview closed after the handle check.
            }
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
        return Task.Run(() => OutstandingInvoicesRenderer.Bind(report, _input));
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (_exporting) e.Cancel = true;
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
            Filter = Strings.PdfFileFilter,
            DefaultExt = "pdf",
            FileName = Strings.ReportOutstanding,
        };

        try
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            _exporting = true;
            UpdateActions();
            var (pdf, _) = await OutstandingInvoicesRenderer.RenderPdfAsync(_input);
            await File.WriteAllBytesAsync(dialog.FileName, pdf);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("report PDF export", ex);
            Dialogs.Error(this, Strings.ReportExportFailed);
        }
        finally
        {
            _exporting = false;
            if (!IsDisposed) UpdateActions();
        }
    }
}
