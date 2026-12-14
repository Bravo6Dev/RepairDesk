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
    private readonly Label _overlay = new()
    {
        Dock = DockStyle.Fill, Text = Strings.Loading, TextAlign = ContentAlignment.MiddleCenter, Visible = false,
    };
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private readonly ToolTip _tips = new();
    private readonly ContextMenuStrip _menu = new() { RightToLeft = RightToLeft.Yes };
    private readonly CancellationTokenSource _lifetime = new();
    private readonly string _firstUse;
    private readonly Button[] _actions;
    private int _sequence;
    private bool _loading;

    protected void AddFilterRow(Control row)
    {
        Controls.Add(row);
        Controls.SetChildIndex(row, 1); // below the toolbar, before the fill card
    }

    protected readonly DataGridView Grid = Grids.Create();
    protected readonly Button CreateButton;
    protected T? Selected => Grid.CurrentRow?.Tag as T;

    protected ListPage(string title, string hint, string create, string firstUse, params Button[] actions)
        : this(title, hint, create, firstUse, null, actions) { }

    protected ListPage(string title, string hint, string create, string firstUse, Control? filter, Button[] actions)
    {
        _firstUse = firstUse;
        _actions = actions;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        CreateButton = Buttons.Primary(create, "PlusOutlined");
        var heading = new Label { Text = title, Font = Theme.Type.PageTitle, AutoSize = true, Anchor = AnchorStyles.Left };
        CreateButton.Anchor = AnchorStyles.None;
        var header = ListControls.Row(Theme.Sizes.PageHeader, heading, _count, CreateButton);
        _search.PlaceholderText = hint;
        var search = ListControls.SearchBox(_search, RefreshList);
        var toolbar = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Lg,
            filter == null ? [search, ..actions] : [search, filter, ..actions]);
        header.TabIndex = 0;
        toolbar.TabIndex = 1;
        var card = new Card { TabIndex = 2 };
        card.Controls.AddRange([Grid, _empty, _overlay]);
        Controls.AddRange([card, toolbar, header]);
        Resize += (_, _) =>
        {
            Padding = new(Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
                ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding));
        };

        BindListShortcuts(_search, Grid, CreateButton, actions[0]);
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
            if (e.RowIndex >= 0 && actions[0].Enabled) actions[0].PerformClick();
        };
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
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _overlay.Show();
            _overlay.BringToFront();
        };
        UpdateActions();
        Load += (_, _) => RefreshList();
    }

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        RefreshList();
        return true;
    }

    protected abstract Task<IReadOnlyList<T>> LoadItemsAsync(string term, CancellationToken token);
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
        _delay.Start();
        string error = Strings.DatabaseError;
        IReadOnlyList<T>? items = null;
        await Dialogs.RunAsync(this, async () => items = await LoadItemsAsync(term, _lifetime.Token), message => error = message);
        if (IsDisposed || sequence != _sequence) return;

        _delay.Stop();
        _overlay.Hide();
        _empty.Enabled = true;
        _loading = false;
        if (items == null)
        {
            ShowLoadFailure(error);
            return;
        }
        DisplayItems(items);
    }

    protected virtual void DisplayItems(IReadOnlyList<T> items)
    {
        if (_loading) return;
        var term = _search.Text;
        var selectedId = Selected is { } current ? Id(current) : (int?)null;
        Grid.Rows.Clear();
        _count.Text = $"({items.Count})";
        if (items.Count == 0 && string.IsNullOrWhiteSpace(term))
        {
            if (!ShowFilteredEmpty(_empty))
                _empty.Display(_firstUse, CreateButton.Text!, CreateButton.PerformClick);
        }
        else if (items.Count == 0)
            _empty.Display($"لا نتائج مطابقة لـ «{term}»", "مسح البحث", _search.Clear);
        else
        {
            _empty.Hide();
            foreach (var item in items)
            {
                var row = Grid.Rows[Grid.Rows.Add(Cells(item))];
                row.Tag = item;
                if (Id(item) == selectedId) Grid.CurrentCell = row.Cells[0];
            }
        }
        Grid.Visible = items.Count > 0;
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
            _delay.Dispose();
            _debounce.Dispose();
        }
        base.Dispose(disposing);
    }
}
