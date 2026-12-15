using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Design;

internal enum AlertKind { Error, Warning, Info, Success }

/// <summary>Tinted inline message strip. Hidden until <see cref="Display"/> is called.</summary>
internal sealed class InlineAlert : Label
{
    public InlineAlert(AlertKind kind = AlertKind.Error)
    {
        (ForeColor, BackColor) = kind switch
        {
            AlertKind.Warning => (Theme.Colors.Warning, Theme.Colors.WarningTint),
            AlertKind.Info => (Theme.Colors.Info, Theme.Colors.InfoTint),
            AlertKind.Success => (Theme.Colors.Success, Theme.Colors.SuccessTint),
            _ => (Theme.Colors.Error, Theme.Colors.ErrorTint),
        };
        AutoSize = true;
        Dock = DockStyle.Fill;
        UseMnemonic = false;
        Padding = new Padding(Theme.Space.Md);
        Margin = new Padding(0, 0, 0, Theme.Space.Lg);
        Visible = false;
    }

    public void Display(string message)
    {
        Text = message;
        Show();
    }
}

/// <summary>Centered "loading" label that appears only if the work outlasts 300 ms.</summary>
internal sealed class LoadingOverlay : Label
{
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = Theme.Sizes.LoadingDelay };

    public LoadingOverlay(Action? onShown = null)
    {
        Dock = DockStyle.Fill;
        Text = Strings.Loading;
        TextAlign = ContentAlignment.MiddleCenter;
        UseMnemonic = false;
        Visible = false;
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            onShown?.Invoke();
            Show();
            BringToFront();
        };
    }

    public void Begin() => _delay.Start();

    public void End()
    {
        _delay.Stop();
        Hide();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _delay.Dispose();
        base.Dispose(disposing);
    }
}
