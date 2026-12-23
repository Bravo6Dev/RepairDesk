namespace RepairDesk.Presentation.Design;

internal sealed class SelectField<T> : FieldLayout
{
    private readonly FieldEntry _input = new()
    {
        AutoSize = false, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
        Font = Theme.Type.Input, ForeColor = Theme.Colors.TextPrimary, RightToLeft = RightToLeft.Yes,
        BackColor = Theme.Colors.Surface,
    };
    private readonly Panel _arrow = new() { Dock = DockStyle.Left, Width = Theme.Space.Xl, TabStop = false };
    private readonly ListBox _list = new()
    {
        Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, IntegralHeight = false,
        DrawMode = DrawMode.OwnerDrawFixed, Font = Theme.Type.Input, RightToLeft = RightToLeft.Yes,
    };
    private readonly FieldPopup _popup;
    private readonly Func<T, string> _display;
    private readonly bool _editable;
    private readonly List<T> _items = [];
    private int _selectedIndex = -1;
    private bool _settingText;
    private bool _wantsPopup;

    public SelectField(string label, Func<T, string> display, bool required = false, string? searchHint = null)
        : base(label, required)
    {
        _display = display;
        _editable = searchHint != null;
        _input.AccessibleName = _list.AccessibleName = label;
        _input.AccessibleRole = _editable ? AccessibleRole.Text : AccessibleRole.ComboBox;
        _input.ReadOnly = !_editable;
        _input.PlaceholderText = searchHint ?? "";
        _input.Cursor = _editable ? Cursors.IBeam : Cursors.Hand;
        _arrow.Cursor = Cursors.Hand;
        _arrow.Paint += (_, e) => DrawArrow(e.Graphics);
        Frame.Controls.AddRange([_input, _arrow]);
        _popup = new FieldPopup(_list);
        _list.DrawItem += DrawItem;
        _list.MouseDown += (_, e) =>
        {
            var index = _list.IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0) Commit(index);
        };
        _arrow.Click += (_, _) => TogglePopup();
        _input.Click += (_, _) =>
        {
            if (!_editable) TogglePopup();
        };
        _input.Command = HandleKey;
        _input.KeyPress += (_, e) =>
        {
            if (_editable || char.IsControl(e.KeyChar)) return;
            var start = (_popup.Visible ? _list.SelectedIndex : _selectedIndex) + 1;
            var prefix = e.KeyChar.ToString();
            var match = _items.FindIndex(start, item => _display(item).StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase));
            if (match < 0)
                match = _items.FindIndex(item => _display(item).StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase));
            if (match >= 0)
            {
                if (_popup.Visible) _list.SelectedIndex = match;
                else Commit(match);
            }
            e.Handled = true;
        };
        _input.TextChanged += (_, _) =>
        {
            if (_settingText || !_editable) return;
            ChangeSelection(-1, updateText: false);
            _wantsPopup = true;
            SearchTextChanged?.Invoke(this, EventArgs.Empty);
        };
        _input.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (!_input.Focused && !_popup.ContainsFocus) ClosePopup();
        });
        Frame.EnabledChanged += (_, _) =>
        {
            if (!Frame.Enabled) ClosePopup();
            Frame.BackColor = _input.BackColor = Frame.Enabled ? Theme.Colors.Surface : Theme.Colors.NeutralTint;
            _arrow.Invalidate();
        };
        Frame.VisibleChanged += (_, _) =>
        {
            if (!Frame.Visible) ClosePopup();
        };
    }

    public event EventHandler? SelectedIndexChanged;
    public event EventHandler? SelectionChangeCommitted;
    public event EventHandler? SearchTextChanged;
    public event EventHandler? Opening;
    public string SearchText => _input.Text;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal int SelectedIndex
    {
        get => _selectedIndex;
        set => ChangeSelection(value, updateText: true);
    }

    public T? SelectedItem => _selectedIndex >= 0 ? _items[_selectedIndex] : default;

    public void SetItems(IEnumerable<T> items)
    {
        ChangeSelection(-1, updateText: !_editable);
        _items.Clear();
        _items.AddRange(items);
        _list.BeginUpdate();
        _list.Items.Clear();
        _list.Items.AddRange(_items.Select(item => (object)_display(item)).ToArray());
        _list.EndUpdate();
        if (_items.Count == 0) _popup.Hide();
        else if (_wantsPopup) ShowPopup();
    }

    public void SelectItem(T item) => SelectedIndex = _items.IndexOf(item);

    public void ResetSearch()
    {
        ClosePopup();
        SelectedIndex = -1;
        _input.Focus();
    }

    private void ChangeSelection(int index, bool updateText)
    {
        if (index < -1 || index >= _items.Count) throw new ArgumentOutOfRangeException(nameof(index));
        var changed = _selectedIndex != index;
        _selectedIndex = index;
        if (updateText)
        {
            _settingText = true;
            _input.Text = index < 0 ? "" : _display(_items[index]);
            _input.SelectionStart = _input.TextLength;
            _settingText = false;
        }
        if (changed) SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Commit(int index)
    {
        ClosePopup();
        _input.Focus();
        SelectedIndex = index;
        SelectionChangeCommitted?.Invoke(this, EventArgs.Empty);
    }

    private bool HandleKey(Keys key)
    {
        if (key is Keys.F4 or (Keys.Alt | Keys.Down) || (!_editable && key == Keys.Space))
        {
            TogglePopup();
            return true;
        }

        if (key == Keys.Escape && _wantsPopup)
        {
            ClosePopup();
            return true;
        }
        if (key == Keys.Enter && _popup.Visible && _list.SelectedIndex >= 0)
        {
            Commit(_list.SelectedIndex);
            return true;
        }
        if (!_editable && _items.Count > 0 && key is Keys.Home or Keys.End)
        {
            var index = key == Keys.Home ? 0 : _items.Count - 1;
            if (_popup.Visible) _list.SelectedIndex = index;
            else Commit(index);
            return true;
        }
        if (key is not (Keys.Up or Keys.Down)) return false;
        var direction = key == Keys.Up ? -1 : 1;
        if (_popup.Visible)
        {
            var index = Math.Clamp(_list.SelectedIndex + direction, 0, _items.Count - 1);
            _list.SelectedIndex = index;
        }
        else if (!_editable && _items.Count > 0)
        {
            Commit(Math.Clamp(_selectedIndex + direction, 0, _items.Count - 1));
        }
        else
        {
            OpenPopup();
        }
        return true;
    }

    private void TogglePopup()
    {
        _input.Focus();
        if (_wantsPopup) ClosePopup();
        else OpenPopup();
    }

    private void OpenPopup()
    {
        _wantsPopup = true;
        Opening?.Invoke(this, EventArgs.Empty);
        if (_items.Count > 0) ShowPopup();
    }

    private void ShowPopup()
    {
        if (!_input.Focused || !Frame.Visible || !Frame.Enabled) return;
        _list.ItemHeight = Theme.Scale(this, Theme.Sizes.CompactButtonHeight);
        var height = Math.Min(_items.Count, 7) * _list.ItemHeight + Theme.Sizes.Border * 2;
        _list.SelectedIndex = Math.Max(0, _selectedIndex);
        _popup.ShowAt(Frame, Frame.Width, height);
    }

    private void ClosePopup()
    {
        _wantsPopup = false;
        if (!_popup.IsDisposed) _popup.Hide();
    }

    private void DrawArrow(Graphics graphics)
    {
        var x = _arrow.Width / 2;
        var y = _arrow.Height / 2;
        var size = Theme.Scale(this, Theme.Space.Xs);
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Colors.Neutral, 1.5f);
        graphics.DrawLines(pen, [new(x - size, y - size / 2), new(x, y + size / 2), new(x + size, y - size / 2)]);
    }

    private void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var brush = new SolidBrush(selected ? Theme.Colors.Selected : Theme.Colors.Surface);
        e.Graphics.FillRectangle(brush, e.Bounds);
        var textBounds = Rectangle.Inflate(e.Bounds, -Theme.Scale(this, Theme.Space.Sm), 0);
        TextRenderer.DrawText(e.Graphics, (string)_list.Items[e.Index], Theme.Type.Input, textBounds,
            Theme.Colors.TextPrimary, TextFormatFlags.RightToLeft | TextFormatFlags.Right |
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _popup.Dispose();
        base.Dispose(disposing);
    }

}
