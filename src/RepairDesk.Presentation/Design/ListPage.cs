using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Design;

internal abstract class ListPage<T> : ShellPage where T : class
{
    private readonly TextBox _search = new();
    private readonly Label _count = new()
    {
        AutoSize = true, Anchor = AnchorStyles.None, ForeColor = Theme.Colors.TextSecondary,
    };
    private readonly EmptyState _empty = new();
    private readonly LoadingOverlay _overlay = new();
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private readonly ToolTip _tips = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly string _firstUse;
    private int _sequence;
    private bool _loading;

    protected void AddHeaderRow(Control row)
    {
        row.TabIndex = 1;
        Controls.Add(row);
        Controls.SetChildIndex(row, Controls.Count - 2);
    }

    protected readonly DataGridView Grid = Grids.Create();
    protected readonly Button CreateButton;
    protected T? Selected => Grid.CurrentRow?.Tag as T;

    protected ListPage(string title, string hint, string create, string firstUse, Action<T> open,
        Control? filter = null, string? subtitle = null, string? listTitle = null)
    {
        _firstUse = firstUse;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        CreateButton = Buttons.Primary(create, OutlineIcons.Add);
        var heading = new Label { Text = title, Font = Theme.Type.PageTitle, AutoSize = true, Anchor = AnchorStyles.Left };
        CreateButton.Anchor = AnchorStyles.None;
        _search.PlaceholderText = hint;
        var search = ListControls.SearchBox(_search, RefreshList);
        Control titleControl = heading;
        if (subtitle != null)
        {
            var titles = new TableLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Left, Margin = Padding.Empty };
            titles.Controls.Add(heading, 0, 0);
            titles.Controls.Add(new Label
            {
                Text = subtitle, Font = Theme.Type.Caption, AutoSize = true, ForeColor = Theme.Colors.TextSecondary,
            }, 0, 1);
            titleControl = titles;
        }
        var header = ListControls.Row(Theme.Sizes.PageHeader, titleControl, new Panel { Dock = DockStyle.Fill }, CreateButton);
        Control[] toolbarControls = filter != null ? [search, filter] : [search, _count];
        if (listTitle != null)
        {
            var listHeading = new Label
            {
                Text = listTitle, Font = Theme.Type.SectionTitle, AutoSize = true, Anchor = AnchorStyles.None,
            };
            search.Dock = DockStyle.None;
            search.Anchor = AnchorStyles.None;
            search.Size = new Size(280, Theme.Sizes.ControlHeight);
            toolbarControls = [listHeading, new Panel { Dock = DockStyle.Fill }, search];
        }
        var toolbar = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Lg, toolbarControls);
        header.TabIndex = 0;
        toolbar.TabIndex = 2;
        var card = new Card { TabIndex = 3 };
        card.Controls.AddRange([Grid, _empty, _overlay, toolbar]);
        Controls.AddRange([card, header]);
        Resize += (_, _) =>
        {
            Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
                ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));
        };

        _tips.SetToolTip(Grid, "F5");
        Grids.BindRowOpen(Grid, open, enabled: () => !_loading);
        BindListShortcuts(_search, Grid, CreateButton, () =>
        {
            if (!_loading && Selected is { } item) open(item);
        });

        _search.TextChanged += (_, _) =>
        {
            _sequence++;
            _loading = true;
            _empty.Enabled = false;
            _debounce.Stop();
            if (_search.TextLength == 0) RefreshList();
            else _debounce.Start();
        };
        _debounce.Tick += (_, _) => RefreshList();
        Load += (_, _) => RefreshList();
    }

    protected void AddRowActions(Action<T> edit, Action<T> delete) =>
        Grids.AddRowActions(Grid, edit, delete, () => !_loading);

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        RefreshList();
        return true;
    }

    public override void OnReturned() => RefreshList();

    protected sealed record ListResult(IReadOnlyList<T> Items, Action? ApplySummary = null);

    protected abstract Task<ListResult> LoadItemsAsync(string term, CancellationToken token);
    protected abstract int Id(T item);
    protected abstract object[] Cells(T item);
    protected virtual bool ShowFilteredEmpty(EmptyState empty) => false;

    protected virtual void ShowLoadFailure(string error)
    {
        Grid.Rows.Clear();
        Grid.Hide();
        _count.Text = "";
        _empty.Display(error, Strings.StartupRetry, RefreshList);
    }

    protected async void RefreshList()
    {
        _debounce.Stop();
        var sequence = ++_sequence;
        var term = _search.Text;

        _loading = true;
        _empty.Enabled = false;
        _overlay.Begin();
        string error = Strings.DatabaseError;
        ListResult? result = null;
        await Dialogs.RunAsync(this, async () => result = await LoadItemsAsync(term, _lifetime.Token), message => error = message);
        if (IsDisposed || sequence != _sequence) return;

        _overlay.End();
        _empty.Enabled = true;
        _loading = false;
        if (result == null)
        {
            ShowLoadFailure(error);
            return;
        }
        result.ApplySummary?.Invoke();
        DisplayItems(result.Items);
    }

    protected virtual void DisplayItems(IReadOnlyList<T> items)
    {
        if (_loading) return;
        var term = _search.Text;
        var selectedId = Selected is { } current ? Id(current) : (int?)null;
        var selectedColumn = Grid.CurrentCell?.ColumnIndex ?? -1;
        var firstRow = Grid.FirstDisplayedScrollingRowIndex;
        var firstId = firstRow >= 0 && Grid.Rows[firstRow].Tag is T first ? Id(first) : (int?)null;
        var horizontalOffset = Grid.HorizontalScrollingOffset;
        DataGridViewRow? selection = null;
        var restoredFirstRow = -1;
        Grid.Rows.Clear();
        _count.Text = $"({items.Count})";
        if (items.Count == 0 && string.IsNullOrWhiteSpace(term))
        {
            if (!ShowFilteredEmpty(_empty))
                _empty.Display(_firstUse, CreateButton.Text!, CreateButton.PerformClick);
        }
        else if (items.Count == 0)
            _empty.Display(Strings.NoMatchingResults(term), Strings.ClearSearch, _search.Clear);
        else
        {
            _empty.Hide();
            foreach (var item in items)
            {
                var row = Grid.Rows[Grid.Rows.Add(Cells(item))];
                row.Tag = item;
                var id = Id(item);
                if (id == selectedId) selection = row;
                if (id == firstId) restoredFirstRow = row.Index;
            }
        }
        Grid.Visible = items.Count > 0;
        if (selection != null)
        {
            var column = selectedColumn >= 0 && Grid.Columns[selectedColumn].Visible
                ? Grid.Columns[selectedColumn] : Grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible);
            if (column != null) Grid.CurrentCell = selection.Cells[column.Index];
        }
        if (restoredFirstRow >= 0) Grid.FirstDisplayedScrollingRowIndex = restoredFirstRow;
        if (horizontalOffset > 0 && items.Count > 0) Grid.HorizontalScrollingOffset = horizontalOffset;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _tips.Dispose();
            _debounce.Dispose();
        }
        base.Dispose(disposing);
    }
}
