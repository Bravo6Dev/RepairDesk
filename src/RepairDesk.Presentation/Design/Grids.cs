using System.Drawing.Drawing2D;
using RepairDesk.Presentation.Infrastructure;
namespace RepairDesk.Presentation.Design;

internal sealed class Card : Panel
{
    public Card()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Colors.Surface;
        Padding = new(Theme.Sizes.CardPadding);
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 2 || Height < 2) return;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Colors.AppBackground);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        var corners = Theme.ScaleCornerDiameter(this, Theme.Sizes.CardRadius);
        using var fill = new SolidBrush(BackColor);
        using var border = new Pen(Theme.Colors.Border);
        e.Graphics.FillRoundedRectangle(fill, bounds, corners);
        e.Graphics.DrawRoundedRectangle(border, bounds, corners);
    }
}

internal static class Grids
{
    public static DataGridView Create()
    {
        var grid = CreateBaseGrid();
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Colors.TableHeader;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Colors.TableHeaderText;
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.Value is not StatusBadge badge) return;
            e.Paint(e.ClipBounds, e.PaintParts & ~(DataGridViewPaintParts.ContentForeground | DataGridViewPaintParts.Focus));
            var badgeArea = Rectangle.Inflate(e.CellBounds, -Theme.Scale(grid, Theme.Space.Xs), 0);
            badge.Paint(grid, e.Graphics!, badgeArea);
            e.Paint(e.ClipBounds, e.PaintParts & DataGridViewPaintParts.Focus);
            e.Handled = true;
        };
        void ResizeColumns()
        {
            grid.ColumnHeadersHeight = Theme.Scale(grid, Theme.Sizes.GridHeader);
            grid.RowTemplate.Height = Theme.Scale(grid, Theme.Sizes.GridRow);
            var inset = Theme.Scale(grid, Theme.Sizes.GridInset);
            grid.ColumnHeadersDefaultCellStyle.Padding = grid.DefaultCellStyle.Padding = new Padding(inset, 0, inset, 0);
            ApplyColumnPriorities(grid);
        }
        grid.Resize += (_, _) => ResizeColumns();
        grid.HandleCreated += (_, _) => ResizeColumns();
        grid.DpiChangedAfterParent += (_, _) =>
        {
            ResizeColumns();
            foreach (DataGridViewRow row in grid.Rows) row.Height = grid.RowTemplate.Height;
        };
        return grid;
    }

    public static void ApplyColumnPriorities(DataGridView grid)
    {
        var width = grid.ClientSize.Width;
        foreach (DataGridViewColumn column in grid.Columns)
        {
            if (column.Tag is int priority && priority > 0)
                column.Visible = width >= Theme.Scale(grid, Theme.Sizes.NarrowWidth - (priority - 1) * 120);
        }
    }

    private static DataGridView CreateBaseGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Theme.Colors.Surface,
        BorderStyle = BorderStyle.None,
        RightToLeft = RightToLeft.Yes,
        EnableHeadersVisualStyles = false,
        GridColor = Theme.Colors.Divider,
        ColumnHeadersHeight = Theme.Sizes.GridHeader,
        RowTemplate = { Height = Theme.Sizes.GridRow },
        ColumnHeadersDefaultCellStyle =
        {
            Font = Theme.Type.TableHeader,
            BackColor = Theme.Colors.TableHeader,
            ForeColor = Theme.Colors.TableHeaderText,
        },
        DefaultCellStyle =
        {
            Font = Theme.Type.TableCell,
            BackColor = Theme.Colors.Surface,
            ForeColor = Theme.Colors.TextPrimary,
            SelectionBackColor = Theme.Colors.Selected,
            SelectionForeColor = Theme.Colors.TextPrimary,
        },
    };

    public static DataGridViewTextBoxColumn Column(string name, string header, float weight = 1f, int priority = 0) => new()
    {
        Name = name,
        Tag = priority,
        HeaderText = header,
        FillWeight = weight * 100,
        SortMode = DataGridViewColumnSortMode.NotSortable,
    };

    public static DataGridViewTextBoxColumn Number(string name, string header, float weight = 1, int priority = 0)
    {
        var column = Column(name, header, weight, priority);
        column.DefaultCellStyle.Alignment = column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        return column;
    }

    public static void BindRowOpen<T>(DataGridView grid, Action<T> open, bool doubleClick = false, Func<bool>? enabled = null)
    {
        var hoveredRow = -1;
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex == hoveredRow && hoveredRow >= 0 && (enabled?.Invoke() ?? true))
                e.CellStyle!.BackColor = Theme.Colors.AppBackground;
        };
        grid.MouseMove += (_, e) =>
        {
            var hit = grid.HitTest(e.X, e.Y);
            SetHover(hit.Type == DataGridViewHitTestType.Cell && grid.Rows[hit.RowIndex].Tag is T
                && (enabled?.Invoke() ?? true) ? hit.RowIndex : -1);
        };
        grid.MouseLeave += (_, _) => SetHover(-1);
        grid.Scroll += (_, _) => SetHover(-1);

        if (doubleClick) grid.CellMouseDoubleClick += Activate;
        else grid.CellMouseClick += Activate;

        void Activate(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.RowIndex >= 0 && e.ColumnIndex >= 0
                && grid.Columns[e.ColumnIndex] is not RowActionsColumn
                && grid.Rows[e.RowIndex].Tag is T item && (enabled?.Invoke() ?? true))
                open(item);
        }

        void SetHover(int row)
        {
            grid.Cursor = row >= 0 ? Cursors.Hand : Cursors.Default;
            if (row == hoveredRow) return;
            var previous = hoveredRow;
            hoveredRow = row;
            if (previous >= 0 && previous < grid.Rows.Count) grid.InvalidateRow(previous);
            if (row >= 0) grid.InvalidateRow(row);
        }
    }

    public static void AddRowActions<T>(DataGridView grid, Action<T> edit, Action<T> delete, Func<bool>? enabled = null) where T : class
    {
        var column = new RowActionsColumn();
        grid.Columns.Add(column);
        void SizeColumn() => column.Width = Theme.Scale(grid, Theme.Sizes.ControlHeight);
        grid.HandleCreated += (_, _) => SizeColumn();
        grid.DpiChangedAfterParent += (_, _) => SizeColumn();
        SizeColumn();

        Form? menu = null;
        grid.Disposed += (_, _) => menu?.Close();
        grid.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == column.Index) ShowMenu(grid.Rows[e.RowIndex]);
        };
        grid.CellMouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Right || e.RowIndex < 0 || e.ColumnIndex < 0) return;
            grid.CurrentCell = grid[e.ColumnIndex, e.RowIndex];
            ShowMenu(grid.Rows[e.RowIndex]);
        };
        grid.KeyDown += (_, e) =>
        {
            if (grid.CurrentRow?.Tag is not T item || !CanAct()) return;
            if (e.KeyData is Keys.Delete)
            {
                e.SuppressKeyPress = true;
                delete(item);
            }
            else if (e.KeyData is Keys.Apps or (Keys.Shift | Keys.F10)
                || e.KeyData == Keys.Space && grid.CurrentCell?.OwningColumn == column)
            {
                e.SuppressKeyPress = true;
                ShowMenu(grid.CurrentRow);
            }
        };

        bool CanAct() => !grid.IsDisposed && grid.Enabled && (enabled?.Invoke() ?? true);

        void ShowMenu(DataGridViewRow row)
        {
            if (!CanAct() || row.Tag is not T item || menu is { IsDisposed: false }) return;
            var cell = grid.GetCellDisplayRectangle(column.Index, row.Index, cutOverflow: true);
            var anchor = cell.IsEmpty ? grid.GetRowDisplayRectangle(row.Index, cutOverflow: true) : cell;
            var editItem = new AntdUI.ContextMenuStripItem(Strings.Edit)
            {
                IconSvg = OutlineIcons.Svg(OutlineIcons.Edit, Theme.Colors.TextPrimary),
            };
            var deleteItem = new AntdUI.ContextMenuStripItem(Strings.Delete)
            {
                IconSvg = OutlineIcons.Svg(OutlineIcons.Delete, Theme.Colors.Error),
                Fore = Theme.Colors.Error,
                BackHover = Theme.Colors.ErrorTint,
            };
            menu = AntdUI.ContextMenuStrip.open(new AntdUI.ContextMenuStrip.Config(grid, selected =>
            {
                if (!CanAct() || row.DataGridView != grid || !ReferenceEquals(row.Tag, item)) return;
                if (ReferenceEquals(selected, editItem)) edit(item);
                else if (ReferenceEquals(selected, deleteItem)) delete(item);
            }, [editItem, deleteItem])
            {
                Font = Theme.Type.Body,
                Radius = Theme.Sizes.ButtonRadius,
                Location = grid.PointToScreen(new Point(anchor.Left, anchor.Bottom)),
            });
        }
    }

    private sealed class RowActionsColumn : DataGridViewButtonColumn
    {
        public RowActionsColumn()
        {
            Name = "actions";
            HeaderText = " ";
            CellTemplate = new RowActionsCell { ToolTipText = Strings.RowActions };
            Text = "⋮";
            UseColumnTextForButtonValue = true;
            FlatStyle = FlatStyle.Flat;
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            Resizable = DataGridViewTriState.False;
            SortMode = DataGridViewColumnSortMode.NotSortable;
            DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            DefaultCellStyle.Padding = new Padding(Theme.Space.Xs);
        }
    }

    private sealed class RowActionsCell : DataGridViewButtonCell
    {
        protected override AccessibleObject CreateAccessibilityInstance() => new RowActionsAccessibleObject(this);

        private sealed class RowActionsAccessibleObject(RowActionsCell owner) : DataGridViewButtonCellAccessibleObject(owner)
        {
            public override string? Name { get => Strings.RowActions; set => base.Name = value; }
            public override string DefaultAction => Strings.RowActions;
        }
    }
}
