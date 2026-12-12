using RepairDesk.Business;
using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Application shell: navigation on the right (the form is mirrored, so a Left-docked panel appears on the right)
/// and the selected module page in the content area. Closes with <see cref="DialogResult.Retry"/> on logout.
/// </summary>
internal sealed partial class MainForm : AppForm
{
    private readonly StaffSession? _session;

    public MainForm()
    {
        InitializeComponent();
    }

    public MainForm(StaffSession session) : this()
    {
        _session = session;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode)
        {
            return;
        }

        Text = Strings.AppTitle;
        appNameLabel.Text = Strings.AppName;
        logoutButton.Text = Strings.Logout;
        userLabel.Text = Strings.SignedInAs + _session?.Username;

        navList.Items.AddRange([.. Strings.Modules]);
        navList.SelectedIndex = 0;

#if DEBUG
        var spikeButton = new Button { Text = Strings.RtlSpike, Dock = DockStyle.Bottom, Height = 32 };
        spikeButton.Click += (_, _) => new RtlSpikeForm().Show(this);
        navPanel.Controls.Add(spikeButton);
#endif
    }

    private void navList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (navList.SelectedItem is not string title)
        {
            return;
        }

        var previous = contentPanel.Controls.Cast<Control>().ToList();
        var page = new ComingSoonPage(title) { Dock = DockStyle.Fill };
        contentPanel.Controls.Add(page);
        foreach (var control in previous)
        {
            contentPanel.Controls.Remove(control);
            control.Dispose();
        }
    }

    private void navList_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(selected ? Ui.NavSelected : Ui.NavBack);
        e.Graphics.FillRectangle(back, e.Bounds);

        var textBounds = Rectangle.Inflate(e.Bounds, -16, 0);
        TextRenderer.DrawText(
            e.Graphics,
            navList.Items[e.Index]?.ToString(),
            e.Font,
            textBounds,
            Color.White,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
    }

    private void logoutButton_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Retry;
    }
}
