using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Design;

internal static class Buttons
{
    public static Button Default(string text, int width = 100) => new()
    {
        Text = text, Font = Theme.Type.Button, Size = new(width, Theme.Sizes.ControlHeight),
        WaveSize = 0, Radius = Theme.Sizes.ButtonRadius, BorderWidth = Theme.Sizes.Border,
        Margin = new Padding(Theme.Space.Xs, 0, Theme.Space.Xs, 0),
    };

    public static Button Primary(string text, string? iconPath = null)
    {
        var button = Default(text, Theme.Sizes.ButtonAction);
        button.Type = AntdUI.TTypeMini.Primary;
        if (iconPath != null)
        {
            button.IconSvg = OutlineIcons.Svg(iconPath, Theme.Colors.Surface);
            button.IconPosition = AntdUI.TAlignMini.Right;
        }
        return button;
    }

    public static Button Filter(string text, int width = 100)
    {
        var button = Default(text, width);
        button.Height = Theme.Sizes.FilterButtonHeight;
        return button;
    }

    public static Button Danger(string text, int width = 100)
    {
        var button = Default(text, width);
        button.Type = AntdUI.TTypeMini.Error;
        button.BorderWidth = 0;
        return button;
    }
}

internal static class ListControls
{
    public static TableLayoutPanel Row(int height, params Control[] controls)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = height, ColumnCount = controls.Length,
            RowCount = 1, RightToLeft = RightToLeft.Yes,
        };
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        foreach (var control in controls)
        {
            row.ColumnStyles.Add(control.Dock == DockStyle.Fill
                ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            row.Controls.Add(control);
        }
        return row;
    }

    public static Panel SearchBox(TextBox input, Action submit)
    {
        var box = new Panel
        {
            BackColor = Theme.Colors.Surface, Margin = Padding.Empty,
            Padding = new Padding(Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Sm, Theme.Space.Xs),
        };
        var clear = new Button
        {
            Text = "×", AccessibleName = Strings.ClearSearch, Dock = DockStyle.Left,
            Ghost = true, Width = Theme.Sizes.CompactButtonHeight, Visible = false, WaveSize = 0,
        };
        var icon = new PictureBox { Dock = DockStyle.Right, Width = Theme.Space.Xl, SizeMode = PictureBoxSizeMode.CenterImage };
        SetIcon(icon, OutlineIcons.Search, Theme.Space.Lg);
        input.AutoSize = false;
        input.Dock = DockStyle.Fill;
        input.BorderStyle = BorderStyle.None;
        box.Controls.AddRange([input, icon, clear]);
        box.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, box.ClientRectangle,
            box.ContainsFocus ? Theme.Colors.Focus : Theme.Colors.Border, ButtonBorderStyle.Solid);
        box.Enter += (_, _) => box.Invalidate();
        box.Leave += (_, _) => box.Invalidate();
        clear.Click += (_, _) => { input.Clear(); input.Focus(); };
        input.TextChanged += (_, _) => clear.Visible = input.TextLength > 0;
        input.KeyDown += (_, e) =>
        {
            if (e.KeyData != Keys.Enter) return;
            e.SuppressKeyPress = true;
            submit();
        };
        var host = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        host.Controls.Add(box);
        void CenterBox()
        {
            var width = Math.Min(host.ClientSize.Width, Theme.Scale(host, 440));
            var height = Math.Min(host.ClientSize.Height, Theme.Scale(host, Theme.Sizes.ControlHeight));
            box.SetBounds(host.ClientSize.Width - width, (host.ClientSize.Height - height) / 2, width, height);
        }
        host.Resize += (_, _) => CenterBox();
        host.DpiChangedAfterParent += (_, _) => CenterBox();
        CenterBox();
        return host;
    }

    public static void SetIcon(PictureBox icon, string path, int size)
    {
        void Render()
        {
            var pixels = Theme.Scale(icon, size);
            icon.Image?.Dispose();
            icon.Image = OutlineIcons.Render(path, pixels, Theme.Colors.TextSecondary);
        }
        Render();
        icon.DpiChangedAfterParent += (_, _) => Render();
        icon.Disposed += (_, _) => icon.Image?.Dispose();
    }
}

internal sealed class EmptyState : TableLayoutPanel
{
    private readonly Label _message = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false,
        AutoEllipsis = true, ForeColor = Theme.Colors.TextSecondary,
    };
    private readonly Button _action = Buttons.Default("", Theme.Sizes.ButtonLong);
    private Action? _click;

    public EmptyState()
    {
        Dock = DockStyle.Fill;
        Visible = false;
        ColumnCount = 1;
        RowCount = 5;
        RowStyles.Add(new(SizeType.Percent, 50));
        RowStyles.Add(new(SizeType.AutoSize));
        RowStyles.Add(new(SizeType.Absolute, Theme.Space.Xxxl));
        RowStyles.Add(new(SizeType.AutoSize));
        RowStyles.Add(new(SizeType.Percent, 50));
        var icon = new PictureBox { Anchor = AnchorStyles.None, SizeMode = PictureBoxSizeMode.AutoSize };
        ListControls.SetIcon(icon, OutlineIcons.Stock, Theme.Space.Xxl);
        _action.Anchor = AnchorStyles.None;
        _action.Click += (_, _) => _click?.Invoke();
        Controls.Add(icon, 0, 1);
        Controls.Add(_message, 0, 2);
        Controls.Add(_action, 0, 3);
    }

    public void Display(string message, string caption, Action click)
    {
        _message.Text = message;
        _action.Text = caption;
        _click = click;
        Visible = true;
        BringToFront();
    }
}
