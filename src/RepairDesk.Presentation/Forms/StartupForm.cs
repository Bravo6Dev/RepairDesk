using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed partial class StartupForm : AuthForm
{
    private TaskCompletionSource<bool>? _decision;

    public StartupForm()
    {
        InitializeComponent();
        retry.Visible = exit.Visible = false;
    }

    public void ShowLoading()
    {
        retry.Visible = exit.Visible = false;
        loading.Visible = loading.Loading = true;
        SetTitle(Strings.StartupTitle);
        if (!Visible) Show();
        ShowAlert(null);
    }

    public Task<bool> ShowErrorAsync(string detail)
    {
        _decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        loading.Visible = loading.Loading = false;
        retry.Visible = exit.Visible = true;
        SetTitle(Strings.StartupErrorTitle);
        if (!Visible) Show();
        ShowAlert(detail);
        retry.Focus();
        return _decision.Task;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _decision?.TrySetResult(false);
        base.OnFormClosing(e);
    }
}
