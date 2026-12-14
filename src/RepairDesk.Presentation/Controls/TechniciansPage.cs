using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Technician list with search, add, edit, delete and the live workload of the selected technician.</summary>
internal sealed class TechniciansPage : ShellPage
{
    private readonly TechnicianService _technicians;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _search = new() { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, PlaceholderText = Strings.TechnicianSearchHint, Margin = new Padding(3, 8, 3, 3) };
    private readonly AntdUI.Button _searchButton = FormBuilder.ActionButton(Strings.Search, AntdUI.TTypeMini.Primary, 90);
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly Label _workload = new() { Dock = DockStyle.Bottom, Height = 110, ForeColor = Theme.Colors.TextSecondary, RightToLeft = RightToLeft.Yes, Padding = new Padding(0, 6, 0, 0) };
    private readonly AntdUI.Button _add = FormBuilder.ActionButton(Strings.Add, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _edit = FormBuilder.ActionButton(Strings.Edit);
    private readonly AntdUI.Button _delete = FormBuilder.ActionButton(Strings.Delete);
    private int _loadSequence;
    private bool _busy;
    public override bool IsWriting => _busy;

    public TechniciansPage(TechnicianService technicians)
    {
        BindListShortcuts(_search, _grid, _searchButton, _add, _edit, _delete);
        _technicians = technicians;

        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Md);

        var title = new Label { Text = Strings.TechniciansTitle, Font = Theme.Type.PageTitle, Dock = DockStyle.Top, Height = 40 };

        var searchRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            ColumnCount = 2,
            RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 110) },
        };
        searchRow.Controls.Add(_search, 0, 0);
        searchRow.Controls.Add(_searchButton, 1, 0);

        _grid.Columns.AddRange(
            FormBuilder.Column("name", Strings.FullName, 2f),
            FormBuilder.Column("phone", Strings.Phone),
            FormBuilder.Column("specialization", Strings.Specialization, 1.5f),
            FormBuilder.Column("assigned", Strings.AssignedRepairs, 0.8f));

        var gridHost = new Panel { Dock = DockStyle.Fill };
        gridHost.Controls.Add(_grid);
        gridHost.Controls.Add(_empty);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.AddRange([_add, _edit, _delete]);

        Controls.Add(gridHost);
        Controls.Add(_workload);
        Controls.Add(bar);
        Controls.Add(searchRow);
        Controls.Add(title);

        _searchButton.Click += async (_, _) => await ReloadAsync();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await ReloadAsync();
            }
        };
        _add.Click += async (_, _) => await AddAsync();
        _edit.Click += async (_, _) => await EditAsync();
        _delete.Click += async (_, _) => await DeleteAsync();
        _grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await EditAsync();
            }
        };
        _grid.SelectionChanged += (_, _) =>
        {
            UpdateButtons();
            UpdateWorkload();
        };
        UpdateWorkload();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            await ReloadAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Cancel();
            _cts.Dispose();
        }

        base.Dispose(disposing);
    }

    private TechnicianListItem? Selected => _grid.CurrentRow?.Tag as TechnicianListItem;

    private async Task ReloadAsync()
    {
        var sequence = ++_loadSequence; // a slower, older search must not overwrite a newer one
        var term = _search.Text;
        var selectedId = Selected?.Id;

        IReadOnlyList<TechnicianListItem>? items = null;
        _empty.Text = Strings.Loading;
        _empty.Visible = true;
        _empty.BringToFront();
        var outcome = await Dialogs.RunAsync(this, async () => items = await _technicians.ListAsync(term, _cts.Token));
        if (IsDisposed || sequence != _loadSequence)
        {
            return;
        }

        _grid.Rows.Clear();
        if (outcome != ActionOutcome.Succeeded || items is null)
        {
            _empty.Text = Strings.DatabaseError;
            UpdateButtons();
            UpdateWorkload();
            return;
        }

        foreach (var item in items)
        {
            var index = _grid.Rows.Add(item.FullName, item.Phone, item.Specialization, item.AssignedCount);
            _grid.Rows[index].Tag = item;
            if (item.Id == selectedId)
            {
                _grid.CurrentCell = _grid.Rows[index].Cells[0];
            }
        }

        _empty.Text = string.IsNullOrWhiteSpace(term) ? Strings.NoTechnicians : Strings.NoSearchResults;
        _empty.Visible = items.Count == 0;
        if (items.Count > 0)
        {
            _grid.BringToFront();
        }

        UpdateButtons();
        UpdateWorkload();
    }

    private void UpdateButtons()
    {
        var hasSelection = Selected is not null;
        _edit.Enabled = !_busy && hasSelection;
        _delete.Enabled = !_busy && hasSelection;
        _add.Enabled = !_busy;
    }

        private void UpdateWorkload()
    {
        if (Selected is not { } item)
        {
            _workload.Text = $"{Strings.WorkloadTitle}{Environment.NewLine}{Strings.WorkloadSelectHint}";
            return;
        }

        _workload.Text = string.Join(
            Environment.NewLine,
            Strings.WorkloadTitle,
            Strings.WorkloadAssigned + item.AssignedCount,
            Strings.WorkloadActive + item.ActiveCount,
            Strings.WorkloadCompleted + item.CompletedCount,
            Strings.WorkloadAverage + Strings.AverageDurationText(item.AverageDuration));
    }

    private async Task AddAsync()
    {
        using var form = new TechnicianEditForm(_technicians);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task EditAsync()
    {
        if (_busy || Selected is not { } item)
        {
            return;
        }

        // Edit what the user sees in the dialog: the version sent back is the one from this fresh read.
        TechnicianDetail? detail = null;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _technicians.GetAsync(item.Id, _cts.Token));
        if (outcome != ActionOutcome.Succeeded || detail is null)
        {
            await ReloadAsync();
            return;
        }

        using var form = new TechnicianEditForm(_technicians, detail);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (_busy || Selected is not { } item)
        {
            return;
        }

        if (!Dialogs.Confirm(this, string.Format(Strings.TechnicianDeleteConfirm, item.FullName)))
        {
            return;
        }

        _busy = true;
        UpdateButtons();
        await Dialogs.RunAsync(this, () => _technicians.DeleteAsync(item.Id, item.Version, _cts.Token));
        _busy = false;
        if (!IsDisposed)
        {
            await ReloadAsync(); // refresh after success, refusal or conflict alike
        }
    }
}
