namespace RepairDesk.Presentation.Design;

internal static class MetricCard
{
    public static Label Value() => new()
    {
        Dock = DockStyle.Fill, Font = Theme.Type.Kpi, TextAlign = ContentAlignment.MiddleLeft,
    };

    public static Card Create(string heading, string caption, Label value, string iconPath, Color ink, Color tint,
        Action? activate = null)
    {
        var card = new Card
        {
            Margin = new Padding(Theme.Space.Xs, 0, Theme.Space.Xs, Theme.Space.Md),
            Padding = new Padding(Theme.Space.Md),
        };
        var icon = new PictureBox
        {
            Anchor = AnchorStyles.None, Size = new Size(36, 36), SizeMode = PictureBoxSizeMode.CenterImage, BackColor = tint,
        };
        void RenderIcon()
        {
            icon.Image?.Dispose();
            icon.Image = OutlineIcons.Render(iconPath, Theme.Scale(icon, 18), ink);
        }
        icon.HandleCreated += (_, _) => RenderIcon();
        icon.DpiChangedAfterParent += (_, _) => RenderIcon();
        icon.Disposed += (_, _) => icon.Image?.Dispose();
        Label title = activate is null ? new Label() : new LinkLabel
        {
            LinkColor = Theme.Colors.TextPrimary, ActiveLinkColor = Theme.Colors.Primary,
            LinkBehavior = LinkBehavior.HoverUnderline,
        };
        title.Text = heading;
        title.Font = Theme.Type.Emphasis;
        title.Dock = DockStyle.Fill;
        title.TextAlign = ContentAlignment.MiddleLeft;
        title.AutoEllipsis = true;
        var footer = new Label
        {
            Text = caption, Font = Theme.Type.Caption, ForeColor = Theme.Colors.TextSecondary,
            Dock = DockStyle.Bottom, Height = Theme.Space.Xl, TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
        };
        var header = ListControls.Row(36, title, icon);
        card.Controls.AddRange([value, footer, header]);
        if (title is LinkLabel link && activate is not null)
        {
            link.LinkClicked += (_, _) => activate();
            foreach (var control in new Control[] { card, value, footer, header, icon })
            {
                control.Cursor = Cursors.Hand;
                control.Click += (_, _) => activate();
            }
        }
        return card;
    }
}
