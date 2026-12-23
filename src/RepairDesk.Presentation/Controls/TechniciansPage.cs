using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class TechniciansPage : ListPage<TechnicianListItem>
{
    private readonly TechnicianService _technicians;
    private readonly Label _technicianCount = MetricValue();
    private readonly Label _activeCount = MetricValue();
    private readonly Label _completedCount = MetricValue();

    public TechniciansPage(TechnicianService technicians)
        : this(technicians, Buttons.Default(Strings.Edit), Buttons.Danger(Strings.Delete), DetailsColumn()) { }

    private TechniciansPage(TechnicianService technicians, Button edit, Button delete, DataGridViewLinkColumn details)
        : base(Strings.TechniciansTitle, Strings.TechnicianSearchHint, Strings.TechnicianNew, Strings.NoTechnicians,
            filter: null, actions: [edit, delete], rowAction: (details, item => OpenDetails(details.DataGridView?.FindForm(), item)),
            subtitle: Strings.TechniciansSubtitle, listTitle: Strings.TechnicianTeam)
    {
        _technicians = technicians;
        var name = Grids.Column("name", Strings.TechnicianName, 1.65f);
        name.DefaultCellStyle.Font = Theme.Type.Emphasis;
        var active = Grids.Number("active", Strings.TechnicianActiveColumn);
        active.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        var completed = Grids.Number("completed", Strings.TechnicianMonthlyCompletions, 1.45f);
        completed.DefaultCellStyle.Font = Theme.Type.Emphasis;
        completed.DefaultCellStyle.Alignment = completed.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
        Grid.Columns.AddRange(name, Grids.Column("phone", Strings.Phone, 1.35f),
            Grids.Column("specialization", Strings.Specialization, 1.8f), active, completed, details);

        var cards = ListControls.Row(148,
            Metric(Strings.TechnicianCount, Strings.RegisteredTechnicians, _technicianCount,
                OutlineIcons.Customers, Theme.Colors.Brown, Theme.Colors.BrownTint),
            Metric(Strings.ActiveRepairsCard, Strings.AssignedToTechnicians, _activeCount,
                OutlineIcons.Repair, Theme.Colors.Info, Theme.Colors.InfoTint),
            Metric(Strings.TechnicianCompletions, Strings.TechnicianCompletionPeriod, _completedCount,
                "M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20m-4-10 3 3 5-6",
                Theme.Colors.Success, Theme.Colors.SuccessTint));
        AddHeaderRow(cards);
        ShowCounts(null);
        Bind(Keys.Delete, delete);
        CreateButton.Click += (_, _) => Edit(null);
        edit.Click += (_, _) => Edit(Selected);
        delete.Click += (_, _) => Delete();
    }

    protected override async Task<ListResult> LoadItemsAsync(string term, CancellationToken token)
    {
        var workload = await _technicians.GetWorkloadAsync(term, token);
        return new(workload.Items, () => ShowCounts(workload));
    }

    protected override void ShowLoadFailure(string error)
    {
        ShowCounts(null);
        base.ShowLoadFailure(error);
    }

    private void ShowCounts(TechnicianWorkload? workload)
    {
        _technicianCount.Text = workload?.TechnicianCount.ToString() ?? "—";
        _activeCount.Text = workload?.ActiveCount.ToString() ?? "—";
        _completedCount.Text = workload?.CompletedThisMonth.ToString() ?? "—";
    }

    protected override int Id(TechnicianListItem item) => item.Id;

    protected override object[] Cells(TechnicianListItem item) =>
        [item.FullName, item.Phone, item.Specialization,
            new StatusBadge($"{item.ActiveCount} {Strings.TechnicianActiveOrders}", Theme.Colors.Info, Theme.Colors.InfoTint),
            item.CompletedThisMonth];

    private static DataGridViewLinkColumn DetailsColumn() => new()
    {
        Name = "details", HeaderText = " ", Text = Strings.Details, UseColumnTextForLinkValue = true,
        LinkColor = Theme.Colors.Primary, ActiveLinkColor = Theme.Colors.PrimaryHover,
        TrackVisitedState = false, FillWeight = 80,
        DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter },
    };

    private static Label MetricValue() => new()
    {
        Dock = DockStyle.Fill, Font = Theme.Type.Kpi, TextAlign = ContentAlignment.MiddleLeft,
    };

    private static Card Metric(string heading, string caption, Label value, string iconPath, Color ink, Color tint)
    {
        var card = new Card { Margin = new Padding(Theme.Space.Xs, 0, Theme.Space.Xs, Theme.Space.Md) };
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
        var title = new Label
        {
            Text = heading, Font = Theme.Type.Emphasis, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
        };
        var footer = new Label
        {
            Text = caption, Font = Theme.Type.Caption, ForeColor = Theme.Colors.TextSecondary,
            Dock = DockStyle.Bottom, Height = Theme.Space.Xxl, TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
        };
        card.Controls.AddRange([value, footer, ListControls.Row(36, title, icon)]);
        return card;
    }

    private static void OpenDetails(Form? owner, TechnicianListItem item)
    {
        using var dialog = new TechnicianDetailsDialog(item);
        dialog.ShowDialog(owner);
    }

    private void Edit(TechnicianListItem? item)
    {
        using var form = new TechnicianEditForm(_technicians, item);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
    }

    private void Delete()
    {
        if (Selected is not { } item) return;
        using var dialog = new ConfirmDialog(Strings.DeleteTechnicianTitle, string.Format(Strings.TechnicianDeleteConfirm, item.FullName),
            Strings.Delete, () => _technicians.DeleteAsync(item.Id, item.Version), danger: true);
        if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
    }
}
