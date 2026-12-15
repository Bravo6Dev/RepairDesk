using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

partial class StartupForm
{
    private AntdUI.Button loading;
    private AntdUI.Button retry;
    private AntdUI.Button exit;

    private void InitializeComponent()
    {
        loading = Buttons.Default(Strings.StartupLoading);
        retry = Buttons.Primary(Strings.StartupRetry);
        exit = Buttons.Default(Strings.StartupExit);
        loading.Dock = DockStyle.Top;
        loading.Ghost = true;
        loading.BorderWidth = 0;
        loading.TabStop = false;
        exit.Dock = DockStyle.Top;
        AddContent(loading);
        AddContent(exit);
        SetPrimary(retry);
        retry.Click += (_, _) => _decision?.TrySetResult(true);
        exit.Click += (_, _) => _decision?.TrySetResult(false);
    }
}
