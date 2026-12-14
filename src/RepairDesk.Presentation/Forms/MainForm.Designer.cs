namespace RepairDesk.Presentation.Forms;

partial class MainForm
{
    private readonly Panel navPanel = new();
    private readonly Panel contentPanel = new();
    private readonly ToolTip tips = new() { ShowAlways = true };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            tips.Dispose();
            _hideSuccess.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        navPanel.Dock = DockStyle.Left; // Mirrored form: physical right.
        navPanel.Width = Theme.Sizes.Sidebar;
        navPanel.BackColor = Theme.Colors.Sidebar;
        contentPanel.Dock = DockStyle.Fill;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1100, 700);
        Controls.Add(contentPanel);
        Controls.Add(navPanel);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        ResumeLayout(false);
    }
}
