using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Design;

internal abstract class ListPage<T> : ShellPage where T : class
{
    private readonly TextBox _search = new();
    private readonly Label _count = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Colors.TextSecondary,
    };
    private readonly EmptyState _empty = new();
    private readonly LoadingOverlay _overlay = new();
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private readonly ToolTip _tips = new();
    private readonly ContextMenuStrip _menu = new() { RightToLeft = RightToLeft.Yes };
    private readonly CancellationTokenSource _lifetime = new();
    private readonly string _firstUse;
    private readonly Button[] _actions;
    private int _sequence;
    private bool _loading;

    protected void AddHeaderRow(Control row)
    {
        row.TabIndex = 1;
        Controls.Add(row);
        Controls.SetChildIndex(row, Controls.Count - 2); // directly below the header
    }

    protected readonly DataGridView Grid = Grids.Create();
    protected readonly Button CreateButton;
    protected T? Selected => Grid.CurrentRow?.Tag as T;

    protected ListPage(string title, string hint, string create, string firstUse, params Button[] actions)
        : this(title, hint, create, firstUse, null, actions) { }

    protected ListPage(string title, string hint, string create, string firstUse, Control? filter, Button[] actions,
        (DataGridViewLinkColumn Column, Action<T> Open)? rowAction = null, string? subtitle = null, string? listTitle = null)
    {
        _firstUse = firstUse;
        _actions = actions;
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
        var header = ListControls.Row(Theme.Sizes.PageHeader, titleControl,
            rowAction == null ? _count : new Panel { Dock = DockStyle.Fill }, CreateButton);
        if (rowAction != null)
        {
            _count.Dock = DockStyle.None;
            _count.AutoSize = true;
            _count.Anchor = AnchorStyles.None;
        }
        Control[] toolbarControls = filter != null ? [search, filter, ..actions]
            : rowAction != null ? [search, _count, ..actions] : [search, ..actions];
        if (listTitle != null)
        {
            var listHeading = new Label
            {
                Text = listTitle, Font = Theme.Type.SectionTitle, AutoSize = true, Anchor = AnchorStyles.None,
            };
            search.Dock = DockStyle.None;
            search.Anchor = AnchorStyles.None;
            search.Size = new Size(280, Theme.Sizes.ControlHeight);
            toolbarControls = [listHeading, new Panel { Dock = DockStyle.Fill }, search, ..actions];
        }
        var toolbar = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Lg, toolbarControls);
        header.TabIndex = 0;
        toolbar.TabIndex = 2;
        var card = new Card { TabIndex = 3 };
        card.Controls.AddRange([Grid, _empty, _overlay]);
        if (rowAction != null)
        {
            card.Controls.Add(toolbar);
            Controls.AddRange([card, header]);
        }
        else Controls.AddRange([card, toolbar, header]);
        Resize += (_, _) =>
        {
            Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
                ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));
        };

        _tips.SetToolTip(Grid, "F5");
        foreach (var action in actions)
        {
            var item = _menu.Items.Add(action.Text, null, (_, _) => action.PerformClick());
            action.EnabledChanged += (_, _) => item.Enabled = action.Enabled;
        }
        Grid.ContextMenuStrip = _menu;
        _menu.Opening += (_, e) => e.Cancel = _loading || Selected == null;
        Grid.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && e.ColumnIndex >= 0)
                Grid.CurrentCell = Grid[e.ColumnIndex, e.RowIndex];
        };
        Grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && (rowAction is not { } link || e.ColumnIndex != link.Column.Index))
                OpenSelected();
        };
        if (rowAction is { } inline)
        {
            BindListShortcuts(_search, Grid, CreateButton, OpenSelected);
            _menu.Items.Add(inline.Column.Text, null, (_, _) => OpenSelected());
            Grid.CellContentClick += (_, e) =>
            {
                if (!_loading && e.RowIndex >= 0 && e.ColumnIndex == inline.Column.Index && Grid.Rows[e.RowIndex].Tag is T item)
                    inline.Open(item);
            };
        }
        else BindListShortcuts(_search, Grid, CreateButton, actions[0]);

        void OpenSelected()
        {
            if (_loading || Selected is not { } item) return;
            if (rowAction is { } inline) inline.Open(item);
            else if (actions[0].Enabled) actions[0].PerformClick();
        }

        Grid.SelectionChanged += (_, _) => UpdateActions();
        _search.TextChanged += (_, _) =>
        {
            // Invalidate pending results immediately, including during the debounce interval.
            _sequence++;
            _loading = true;
            UpdateActions();
            _empty.Enabled = false;
            _debounce.Stop();
            if (_search.TextLength == 0) RefreshList();
            else _debounce.Start();
        };
        _debounce.Tick += (_, _) => RefreshList();
        UpdateActions();
        Load += (_, _) => RefreshList();
    }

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

    private void UpdateActions()
    {
        foreach (var button in _actions) button.Enabled = !_loading && Selected != null;
    }

    protected virtual void ShowLoadFailure(string error)
    {
        Grid.Rows.Clear();
        Grid.Hide();
        _count.Text = "";
        _empty.Display(error, Strings.StartupRetry, RefreshList);
        UpdateActions();
    }

    protected async void RefreshList()
    {
        _debounce.Stop();
        var sequence = ++_sequence;
        var term = _search.Text;

        _loading = true;
        UpdateActions();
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
        UpdateActions();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _menu.Dispose();
            _tips.Dispose();
            _debounce.Dispose();
        }
        base.Dispose(disposing);
    }
}
