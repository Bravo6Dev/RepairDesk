using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal partial class AuthForm : AppForm
{
    public AuthForm()
    {
        InitializeComponent();
        Text = Strings.AppTitle;
        Padding = new Padding(Theme.Space.Xl);
        brand.Margin = nameLabel.Margin = Padding.Empty;
        icon.Margin = new Padding(Theme.Space.Sm, 0, 0, 0);
        icon.Size = new Size(Theme.Space.Xxl, Theme.Space.Xxl);
        ListControls.SetIcon(icon, OutlineIcons.Repair, Theme.Space.Xl);
        nameLabel.Text = Strings.AppName;
        nameLabel.Font = Theme.Type.BrandMark;
        nameLabel.ForeColor = Theme.Colors.Primary;
        subtitle.Text = Strings.AppSubtitle;
        subtitle.Font = Theme.Type.Caption;
        subtitle.ForeColor = Theme.Colors.TextSecondary;
        subtitle.Margin = new Padding(0, Theme.Space.Xs, 0, Theme.Space.Lg);
        title.Font = Theme.Type.SectionTitle;
        title.Margin = alert.Margin = new Padding(0, 0, 0, Theme.Space.Lg);
        alert.ForeColor = Theme.Colors.Error;
        alert.BackColor = Theme.Colors.ErrorTint;
        alert.Padding = new Padding(Theme.Space.Md);
        DpiChanged += (_, _) => BeginInvoke(FitCard);
    }

    protected void SetTitle(string text) => title.Text = text;

    protected void AddContent(Control control) => body.Controls.Add(control);

    protected void SetPrimary(AntdUI.Button button)
    {
        button.Dock = DockStyle.Bottom;
        card.Controls.Add(button);
        scroll.Padding = new Padding(0, 0, 0, Theme.Space.Sm);
        AcceptButton = button;
    }

    protected void ShowAlert(string? message)
    {
        alert.Text = message;
        alert.Visible = !string.IsNullOrEmpty(message);
        FitCard();
        if (alert.Visible) scroll.ScrollControlIntoView(alert);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FitCard();
    }

    protected void FitCard()
    {
        var area = Screen.FromControl(this).WorkingArea;
        var frame = Size - ClientSize;
        var width = Math.Min(Theme.Scale(this, Theme.Sizes.DialogSmall) + Padding.Horizontal, area.Width - frame.Width);
        var innerWidth = width - Padding.Horizontal - card.Padding.Horizontal;
        var height = body.GetPreferredSize(new Size(innerWidth, 0)).Height
            + Padding.Vertical + card.Padding.Vertical + scroll.Padding.Vertical;
        if (AcceptButton is Control { Visible: true } button) height += button.Height;
        ClientSize = new Size(width, Math.Min(height, area.Height - frame.Height));
        CenterToScreen();
    }
}
