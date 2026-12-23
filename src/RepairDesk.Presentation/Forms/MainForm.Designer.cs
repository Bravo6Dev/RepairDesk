using RepairDesk.Presentation.Controls;

namespace RepairDesk.Presentation.Forms;

partial class MainForm
{
    private readonly ShellSidebar sidebar = new();
    private readonly Panel contentPanel = new() { Dock = DockStyle.Fill };
    private readonly Panel pagePanel = new() { Dock = DockStyle.Fill };
    private readonly TableLayoutPanel header = new()
    {
        Dock = DockStyle.Top, BackColor = Theme.Colors.Surface, ColumnCount = 3, RowCount = 1,
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideSuccess.Dispose();
            _refreshDate.Dispose();
            _calendar.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();
        var mainPanel = new Panel { Dock = DockStyle.Fill, TabIndex = 1 };
        sidebar.TabIndex = 0;
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.Space.Xl));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Colors.Border, header.Padding.Bottom);
            var y = header.Height - header.Padding.Bottom;
            e.Graphics.DrawLine(pen, 0, y, header.Width, y);
        };
        contentPanel.Controls.Add(pagePanel);
        mainPanel.Controls.AddRange([contentPanel, header]);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1100, 700);
        Controls.AddRange([mainPanel, sidebar]);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        ResumeLayout(false);
    }
}
