using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Shown while the database is prepared; turns into an error state with retry/exit when startup fails.</summary>
internal sealed partial class StartupForm : AppForm
{
    private TaskCompletionSource<bool>? _decision;

    public StartupForm()
    {
        InitializeComponent();
        errorTitleLabel.Font = Theme.Type.SectionTitle;
        errorTitleLabel.ForeColor = Theme.Colors.Error;
        retryButton.Font = exitButton.Font = Theme.Type.Button;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            Text = Strings.AppTitle;
            retryButton.Text = Strings.StartupRetry;
            exitButton.Text = Strings.StartupExit;
            errorTitleLabel.Text = Strings.StartupErrorTitle;
            ShowLoading();
        }
    }

    public void ShowLoading()
    {
        EnsureVisible();
        statusLabel.Text = Strings.StartupLoading;
        statusLabel.Visible = true;
        progressBar.Visible = true;
        errorPanel.Visible = false;
    }

    /// <summary>Shows the error state and completes with true (retry) or false (exit).</summary>
    public Task<bool> ShowErrorAsync(string detail)
    {
        EnsureVisible();
        statusLabel.Visible = false;
        progressBar.Visible = false;
        errorDetailLabel.Text = detail;
        errorPanel.Visible = true;
        retryButton.Focus();
        _decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _decision.Task;
    }

    private void EnsureVisible()
    {
        if (!Visible)
        {
            Show();
        }
    }

    private void retryButton_Click(object? sender, EventArgs e) => _decision?.TrySetResult(true);

    private void exitButton_Click(object? sender, EventArgs e) => _decision?.TrySetResult(false);

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _decision?.TrySetResult(false);
        base.OnFormClosing(e);
    }
}
