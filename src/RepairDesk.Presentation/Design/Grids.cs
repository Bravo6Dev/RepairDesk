using System.Drawing.Drawing2D;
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

    public static DataGridViewLinkColumn OpenArrow(string action) => new()
    {
        CellTemplate = new OpenArrowCell { ToolTipText = action },
        Text = action, Name = "open", HeaderText = " ", UseColumnTextForLinkValue = true,
        LinkBehavior = LinkBehavior.NeverUnderline, LinkColor = Theme.Colors.Primary,
        ActiveLinkColor = Theme.Colors.PrimaryHover, TrackVisitedState = false, FillWeight = 48,
        DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter },
    };

    private sealed class OpenArrowCell : DataGridViewLinkCell
    {
        protected override object GetValue(int rowIndex) => "←";

        protected override AccessibleObject CreateAccessibilityInstance() => new OpenArrowAccessibleObject(this);

        private sealed class OpenArrowAccessibleObject(OpenArrowCell owner) : DataGridViewLinkCellAccessibleObject(owner)
        {
            private string Action => (owner.OwningColumn as DataGridViewLinkColumn)?.Text ?? "";
            public override string? Name { get => Action; set => base.Name = value; }
            public override string DefaultAction => Action;
        }
    }
}
