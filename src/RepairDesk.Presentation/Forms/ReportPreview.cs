using Microsoft.Reporting.WinForms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;

namespace RepairDesk.Presentation.Forms;

internal sealed class ReportPreview : AppForm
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
    private readonly AntdUI.Button _print = Buttons.Primary(Strings.ReportPrint);
    private readonly AntdUI.Button _export = Buttons.Default(Strings.ReportExportPdf, 144);
    private readonly Label _loading = new() { Text = Strings.Loading, AutoSize = true };
    private readonly ReportDocument _document;
    private bool _exporting;

    public ReportPreview(ReportDocument document, bool exportFirst = false)
    {
        _document = document;

        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = document.Title;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 720);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new(Theme.Space.Sm), BackColor = Theme.Colors.Surface, TabIndex = 0,
        };
        _viewer.TabIndex = 1;
        _print.Enabled = _export.Enabled = false;
        _loading.Anchor = AnchorStyles.None;
        actions.Controls.AddRange(exportFirst ? [_export, _print, _loading] : [_print, _export, _loading]);
        Controls.AddRange([_viewer, actions]);

        _viewer.LocalReport.DisplayName = document.Title;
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
        return Task.Run(() => ReportRenderer.Bind(report, _document));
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
        _exporting = true;
        UpdateActions();
        try
        {
            await SavePdfAsync(this, _document);
        }
        finally
        {
            _exporting = false;
            if (!IsDisposed) UpdateActions();
        }
    }

    internal static async Task SavePdfAsync(IWin32Window owner, ReportDocument document)
    {
        using var dialog = new SaveFileDialog
        {
            Title = Strings.ReportExportPdf,
            Filter = Strings.PdfFileFilter,
            DefaultExt = "pdf",
            FileName = document.Title,
        };

        try
        {
            if (dialog.ShowDialog(owner) != DialogResult.OK) return;

            var (pdf, _) = await ReportRenderer.RenderPdfAsync(document);
            await File.WriteAllBytesAsync(dialog.FileName, pdf);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("report PDF export", ex);
            Dialogs.Error(owner, Strings.ReportExportFailed);
        }
    }
}
