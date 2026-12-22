using System.Drawing.Drawing2D;
using System.Globalization;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class ShellSidebar : Panel
{
    private readonly Panel _brand = new() { Dock = DockStyle.Top, TabIndex = 0 };
    private readonly Panel _entries = new() { Dock = DockStyle.Fill, TabIndex = 1, AutoScroll = true };
    private readonly Panel _profile = new() { Dock = DockStyle.Bottom, TabIndex = 2 };
    private readonly Label _brandName = new()
    {
        Text = Strings.AppName, Font = Theme.Type.PageTitle, ForeColor = Theme.Colors.Surface,
        AutoSize = true,
    };
    private readonly PictureBox _logo = new()
    {
        BackColor = Theme.Colors.SidebarLogo, SizeMode = PictureBoxSizeMode.CenterImage,
    };
    private readonly Label _name = new()
    {
        AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
        RightToLeft = RightToLeft.Yes, Font = Theme.Type.Emphasis,
    };
    private readonly Label _avatar = new()
    {
        BackColor = Theme.Colors.Avatar, ForeColor = Theme.Colors.Primary, Font = Theme.Type.Emphasis,
        TextAlign = ContentAlignment.MiddleCenter, AccessibleName = Strings.ProfilePhoto,
    };
    private readonly ToolTip _tips = new() { ShowAlways = true };
    private readonly SidebarButton _toggle = ActionButton(Strings.Collapse, OutlineIcons.Menu, 2);
    private readonly SidebarButton _settings = ActionButton(Strings.Settings, OutlineIcons.Settings, 0);
    private readonly SidebarButton _logout = ActionButton(Strings.Logout, OutlineIcons.Logout, 1);
    private Bitmap? _photo;
    private bool _collapsed;

    public ShellSidebar()
    {
        Dock = DockStyle.Left; // The mirrored form places this at the physical right.
        RightToLeft = RightToLeft.No;
        Width = Theme.Sizes.Sidebar;
        BackColor = Theme.Colors.Sidebar;
        ForeColor = Theme.Colors.SidebarText;
        Controls.AddRange([_entries, _profile, _brand]);
        _brand.Controls.AddRange([_logo, _brandName]);
        _profile.Controls.AddRange([_avatar, _name, _settings, _logout, _toggle]);
        _profile.Paint += (_, e) =>
        {
            var inset = Theme.Scale(this, Theme.Space.Sm);
            using var pen = new Pen(Theme.Colors.SidebarDivider);
            e.Graphics.DrawLine(pen, inset, 0, _profile.Width - inset, 0);
        };
        _avatar.Paint += (_, e) =>
        {
            if (_photo != null)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(_photo, _avatar.ClientRectangle);
            }
        };
        _logout.Click += (_, _) => LogoutRequested?.Invoke(this, EventArgs.Empty);
        _toggle.Click += (_, _) =>
        {
            _collapsed = !_collapsed;
            Arrange();
        };
        _settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        _tips.SetToolTip(_settings, Strings.Settings);
        _tips.SetToolTip(_logout, Strings.Logout);
        ClientSizeChanged += (_, _) => Arrange();
        DpiChangedAfterParent += (_, _) => Arrange();
    }

    public SidebarButton SettingsButton => _settings;
    public event EventHandler? SettingsRequested;
    public event EventHandler? LogoutRequested;

    public void AddCaption(string text) => AddEntry(new Label
    {
        Text = text, Dock = DockStyle.Top, Font = Theme.Type.Caption, ForeColor = Theme.Colors.SidebarCaption,
        RightToLeft = RightToLeft.Yes, TextAlign = ContentAlignment.MiddleLeft,
    });

    public SidebarButton AddModule(string text, string icon)
    {
        var button = new SidebarButton(text, icon) { Font = Theme.Type.Emphasis };
        AddEntry(button);
        return button;
    }

    private void AddEntry(Control control)
    {
        control.TabIndex = _entries.Controls.Count;
        _entries.Controls.Add(control);
        control.BringToFront();
    }

    public void ShowProfile(string name, byte[]? photo = null)
    {
        _name.Text = name;
        _tips.SetToolTip(_name, name);
        _tips.SetToolTip(_avatar, name);
        _avatar.Text = StringInfo.GetNextTextElement(name);
        Bitmap? image = null;
        if (photo is not null)
        {
            using var stream = new MemoryStream(photo);
            using var original = Image.FromStream(stream);
            image = new Bitmap(original);
        }
        _photo?.Dispose();
        _photo = image;
        _avatar.Invalidate();
    }

    public void Arrange()
    {
        int Dpi(int pixels) => Theme.Scale(this, pixels);
        Width = Dpi(_collapsed ? Theme.Sizes.Rail : Theme.Sizes.Sidebar);
        SuspendLayout();
        _entries.SuspendLayout();
        var shortWindow = ClientSize.Height < Dpi(600);
        _brand.Height = Dpi(shortWindow ? 56 : 89);
        _profile.Height = Dpi(_collapsed ? 154 : shortWindow ? 84 : 98);
        var captionHeight = _collapsed ? 0 : Dpi(shortWindow ? 23 : 32);
        var navHeight = Math.Clamp((ClientSize.Height - _brand.Height - _profile.Height - 2 * captionHeight) / 7,
            Dpi(Theme.Sizes.CompactButtonHeight), Dpi(Theme.Sizes.NavItem + 6));
        foreach (Control entry in _entries.Controls)
        {
            entry.Height = entry is Label ? captionHeight : navHeight;
            if (entry is SidebarButton button)
            {
                _tips.SetToolTip(button, _collapsed ? button.Text : null);
            }
            else
            {
                entry.Visible = !_collapsed;
                entry.Padding = new Padding(0, 0, Dpi(26), 0);
            }
        }

        var mark = Dpi(_collapsed ? 30 : 38);
        var brandY = Dpi(shortWindow ? 8 : 22);
        var brandWidth = _collapsed ? mark : mark + Dpi(8) + _brandName.PreferredWidth;
        _logo.SetBounds((Width - brandWidth) / 2, brandY, mark, mark);
        _brandName.Visible = !_collapsed;
        _brandName.Location = new Point(_logo.Right + Dpi(8), brandY + (mark - _brandName.PreferredHeight) / 2);
        _toggle.Text = _collapsed ? Strings.Expand : Strings.Collapse;
        _tips.SetToolTip(_toggle, _toggle.Text);
        if (_logo.Image?.Width != Dpi(_collapsed ? 20 : 25))
        {
            var previous = _logo.Image;
            _logo.Image = OutlineIcons.Render(OutlineIcons.Repair, Dpi(_collapsed ? 20 : 25), Theme.Colors.Surface);
            previous?.Dispose();
        }

        var avatarSize = Dpi(38);
        var inset = Dpi(Theme.Space.Lg);
        var avatarX = _collapsed ? (Width - avatarSize) / 2 : Width - inset - avatarSize;
        var avatarY = Dpi(shortWindow ? 8 : 13);
        _avatar.SetBounds(avatarX, avatarY, avatarSize, avatarSize);
        _name.Visible = !_collapsed;
        _name.SetBounds(inset, avatarY, Math.Max(0, avatarX - inset - Dpi(8)), avatarSize);
        var actionSize = Dpi(32);
        var actionX = _collapsed ? (Width - actionSize) / 2 : Width - inset - actionSize;
        _settings.SetBounds(actionX, _avatar.Bottom + Dpi(3), actionSize, actionSize);
        _logout.SetBounds(_collapsed ? actionX : actionX - actionSize - Dpi(4),
            _collapsed ? _settings.Bottom : _settings.Top, actionSize, actionSize);
        _toggle.SetBounds(_collapsed ? actionX : _logout.Left - actionSize - Dpi(4),
            _collapsed ? _logout.Bottom : _logout.Top, actionSize, actionSize);
        Round(_logo, Dpi(22));
        Round(_avatar, avatarSize);
        _entries.ResumeLayout();
        ResumeLayout();
    }

    private static SidebarButton ActionButton(string text, string icon, int tabIndex) =>
        new(text, icon) { Dock = DockStyle.None, TabIndex = tabIndex };

    private static void Round(Control control, int diameter)
    {
        using var path = new GraphicsPath();
        var size = new Size(diameter, diameter);
        path.AddRoundedRectangle(control.ClientRectangle, size);
        var previous = control.Region;
        control.Region = new Region(path);
        previous?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tips.Dispose();
            _photo?.Dispose();
            _logo.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
