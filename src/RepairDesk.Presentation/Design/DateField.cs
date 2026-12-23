using System.Globalization;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Design;

internal sealed class DateField : FieldLayout
{
    private static readonly DateOnly Minimum = new(1753, 1, 1);
    private static readonly DateOnly Maximum = new(9998, 12, 31);
    private static readonly CultureInfo CalendarCulture = new("ar-LY", useUserOverride: false);
    private readonly FieldEntry _input = new()
    {
        Dock = DockStyle.Fill, AutoSize = false, BorderStyle = BorderStyle.None,
        Font = Theme.Type.Input, ForeColor = Theme.Colors.TextPrimary,
        RightToLeft = RightToLeft.No, TextAlign = HorizontalAlignment.Right,
    };
    private readonly CheckBox _toggle;
    private readonly PictureBox _icon = new()
    {
        Dock = DockStyle.Left, Width = Theme.Space.Xl, SizeMode = PictureBoxSizeMode.CenterImage,
        Cursor = Cursors.Hand,
    };
    private readonly FieldPopup _popup;
    private readonly Label _month = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = Theme.Type.Emphasis,
    };
    private readonly Label[] _days = new Label[42];
    private DateOnly _cursor;
    private bool _optional;

    public DateField(string label) : base(label)
    {
        _input.AccessibleName = label;
        _input.Command = HandleKey;
        _toggle = new CheckBox
        {
            Text = label, AccessibleName = label, Checked = true, AutoSize = true,
            Font = Theme.Type.Emphasis, Margin = Padding.Empty, UseMnemonic = false,
        };
        ListControls.SetIcon(_icon, OutlineIcons.Calendar, Theme.Space.Lg);
        Frame.Controls.AddRange([_input, _icon]);
        _popup = new FieldPopup(CreateCalendar());
        _icon.Click += (_, _) => ToggleCalendar();
        _input.TextChanged += (_, _) => ValueChanged?.Invoke(this, EventArgs.Empty);
        _input.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (!_input.Focused && !_popup.IsDisposed) _popup.Hide();
        });
        _toggle.CheckedChanged += (_, _) =>
        {
            UpdateInput();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        };
        Frame.EnabledChanged += (_, _) => UpdateInput();
        Frame.VisibleChanged += (_, _) =>
        {
            if (!Frame.Visible && !_popup.IsDisposed) _popup.Hide();
        };
        UpdateInput();
    }

    public event EventHandler? ValueChanged;

    public DateOnly? Value => (!_optional || _toggle.Checked) &&
        DateOnly.TryParseExact(_input.Text, Format.DatePattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) &&
        date >= Minimum && date <= Maximum ? date : null;

    public bool IsValid => _optional && !_toggle.Checked || Value.HasValue;

    public void SetDate(DateOnly value) => _input.Text = Format.Date(value);

    public void SetOptional(bool optional)
    {
        _optional = optional;
        if (!optional) _toggle.Checked = true;
        UseOptionalLabel(_toggle, optional);
        UpdateInput();
    }

    private void UpdateInput()
    {
        _input.Enabled = _icon.Enabled = !_optional || _toggle.Checked;
        _input.BackColor = Frame.BackColor = _input.Enabled ? Theme.Colors.Surface : Theme.Colors.NeutralTint;
        if (!_input.Enabled && !_popup.IsDisposed) _popup.Hide();
    }

    private TableLayoutPanel CreateCalendar()
    {
        var table = new TableLayoutPanel
        {
            RightToLeft = RightToLeft.Yes, ColumnCount = 7, RowCount = 8,
            BackColor = Theme.Colors.Surface, Padding = new Padding(Theme.Space.Xs),
        };
        for (var column = 0; column < table.ColumnCount; column++)
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 1));
        for (var row = 0; row < table.RowCount; row++)
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 1));

        table.Controls.Add(MonthArrow(-1, Strings.CalendarPreviousMonth), 0, 0);
        table.Controls.Add(_month, 1, 0);
        table.SetColumnSpan(_month, 5);
        table.Controls.Add(MonthArrow(1, Strings.CalendarNextMonth), 6, 0);
        var weekdays = CalendarCulture.DateTimeFormat;
        for (var column = 0; column < 7; column++)
        {
            var day = (DayOfWeek)(((int)weekdays.FirstDayOfWeek + column) % 7);
            var name = weekdays.GetAbbreviatedDayName(day);
            table.Controls.Add(new Label
            {
                Text = name.StartsWith("ال", StringComparison.Ordinal) ? name[2..] : name,
                Dock = DockStyle.Fill, Margin = Padding.Empty,
                Font = Theme.Type.Caption, ForeColor = Theme.Colors.Neutral, TextAlign = ContentAlignment.MiddleCenter,
            }, column, 1);
        }
        for (var index = 0; index < _days.Length; index++)
        {
            var cell = new Label
            {
                Dock = DockStyle.Fill, Margin = new Padding(1), Font = Theme.Type.Input,
                TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, AccessibleRole = AccessibleRole.PushButton,
            };
            cell.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && cell.Tag is DateOnly date) Commit(date);
            };
            _days[index] = cell;
            table.Controls.Add(cell, index % 7, 2 + index / 7);
        }
        return table;
    }

    private Control MonthArrow(int direction, string label)
    {
        var arrow = new Label
        {
            Dock = DockStyle.Fill, AccessibleName = label, AccessibleRole = AccessibleRole.PushButton,
            Cursor = Cursors.Hand, Margin = Padding.Empty,
        };
        arrow.Paint += (_, e) =>
        {
            var x = arrow.Width / 2;
            var y = arrow.Height / 2;
            var step = Theme.Scale(this, Theme.Space.Xs);
            using var pen = new Pen(Theme.Colors.Primary, 1.5f);
            e.Graphics.DrawLines(pen, [new(x + direction * step, y - step), new(x, y), new(x + direction * step, y + step)]);
        };
        arrow.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            _input.Focus();
            MoveCursor(_cursor.AddMonths(direction));
        };
        return arrow;
    }

    private void ToggleCalendar()
    {
        _input.Focus();
        if (_popup.Visible)
        {
            _popup.Hide();
            return;
        }
        MoveCursor(Value ?? ReportingCalendar.LocalDate(DateTime.UtcNow));
        _popup.ShowAt(Frame, Theme.Scale(this, 7 * Theme.Sizes.ControlHeight),
            Theme.Scale(this, 8 * Theme.Sizes.CompactButtonHeight + 2 * Theme.Space.Xs));
    }

    private void MoveCursor(DateOnly date)
    {
        _cursor = date < Minimum ? Minimum : date > Maximum ? Maximum : date;
        var first = new DateOnly(_cursor.Year, _cursor.Month, 1);
        var padding = (7 + (int)first.DayOfWeek - (int)CalendarCulture.DateTimeFormat.FirstDayOfWeek) % 7;
        _month.Text = _cursor.ToString("MMMM yyyy", CalendarCulture);
        for (var index = 0; index < _days.Length; index++)
        {
            var day = first.AddDays(index - padding);
            var cell = _days[index];
            var available = day >= Minimum && day <= Maximum;
            cell.Tag = available ? day : null;
            cell.Enabled = available;
            cell.Text = available ? day.Day.ToString(CultureInfo.InvariantCulture) : "";
            cell.AccessibleName = available ? Format.Date(day) : "";
            cell.ForeColor = day.Month == _cursor.Month ? Theme.Colors.TextPrimary : Theme.Colors.Neutral;
            cell.BackColor = day == _cursor ? Theme.Colors.Selected : Theme.Colors.Surface;
        }
    }

    private bool HandleKey(Keys key)
    {
        if (key is Keys.F4 or (Keys.Alt | Keys.Down) || !_popup.Visible && key == Keys.Down)
        {
            ToggleCalendar();
            return true;
        }
        if (!_popup.Visible) return false;
        switch (key)
        {
            case Keys.Escape: _popup.Hide(); break;
            case Keys.Enter: Commit(_cursor); break;
            case Keys.Left: MoveCursor(_cursor.AddDays(1)); break;
            case Keys.Right: MoveCursor(_cursor.AddDays(-1)); break;
            case Keys.Up: MoveCursor(_cursor.AddDays(-7)); break;
            case Keys.Down: MoveCursor(_cursor.AddDays(7)); break;
            case Keys.PageUp: MoveCursor(_cursor.AddMonths(-1)); break;
            case Keys.PageDown: MoveCursor(_cursor.AddMonths(1)); break;
            default: return false;
        }
        return true;
    }

    private void Commit(DateOnly date)
    {
        _popup.Hide();
        SetDate(date);
        _input.Focus();
        _input.SelectionStart = _input.TextLength;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _popup.Dispose();
        base.Dispose(disposing);
    }

}
