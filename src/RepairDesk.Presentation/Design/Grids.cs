using System.Drawing.Drawing2D;
using RepairDesk.DataAccess.Entities;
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
        var radius = Theme.ScaleRadius(this);
        using var fill = new SolidBrush(BackColor);
        using var border = new Pen(Theme.Colors.Border);
        e.Graphics.FillRoundedRectangle(fill, bounds, radius);
        e.Graphics.DrawRoundedRectangle(border, bounds, radius);
    }
}

internal readonly record struct StatusBadge(string Text, Color Ink, Color Tint, bool Outline = false)
{
    public static StatusBadge Repair(RepairStatus status)
    {
        var text = Strings.RepairStatusName(status);
        return status switch
        {
            RepairStatus.Received => new(text, Theme.Colors.Brown800, Theme.Colors.Divider),
            RepairStatus.Diagnosing => new(text, Theme.Colors.Info, Theme.Colors.InfoTint),
            RepairStatus.AwaitingApproval => new(text, Theme.Colors.Warning, Theme.Colors.WarningTint),
            RepairStatus.InProgress => new(text, Theme.Colors.Brown800, Theme.Colors.Brown100),
            RepairStatus.Completed => new(text, Theme.Colors.Success, Theme.Colors.SuccessTint),
            RepairStatus.Delivered => new(text, Theme.Colors.TextSecondary, Theme.Colors.Surface, Outline: true),
            _ => new(text, Theme.Colors.Error, Theme.Colors.ErrorTint),
        };
    }

    public static StatusBadge Payment(InvoicePaymentStatus status)
    {
        var text = Strings.PaymentStatusName(status);
        return status switch
        {
            InvoicePaymentStatus.Unpaid => new(text, Theme.Colors.Error, Theme.Colors.ErrorTint),
            InvoicePaymentStatus.PartiallyPaid => new(text, Theme.Colors.Warning, Theme.Colors.WarningTint),
            _ => new(text, Theme.Colors.Success, Theme.Colors.SuccessTint),
        };
    }

    public override string ToString() => Text;

    public void Paint(Control grid, Graphics graphics, Rectangle cell)
    {
        var font = Theme.Type.Emphasis;
        var width = Math.Min(cell.Width, TextRenderer.MeasureText(Text, font).Width + Theme.Scale(grid, Theme.Space.Lg));
        var height = Theme.Scale(grid, Theme.Space.Xl);
        var bounds = new Rectangle(cell.X + (cell.Width - width) / 2, cell.Y + (cell.Height - height) / 2, width, height);
        var radius = Theme.ScaleRadius(grid);
        using var fill = new SolidBrush(Tint);
        graphics.FillRoundedRectangle(fill, bounds, radius);
        if (Outline)
        {
            using var border = new Pen(Theme.Colors.Border);
            graphics.DrawRoundedRectangle(border, bounds, radius);
        }
        TextRenderer.DrawText(graphics, Text, font, bounds, Ink, TextFormatFlags.RightToLeft |
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Colors.AppBackground;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Colors.TextPrimary;
        grid.ColumnHeadersDefaultCellStyle.Padding = grid.DefaultCellStyle.Padding = new Padding(Theme.Space.Xs, 0, Theme.Space.Xs, 0);
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.Value is not StatusBadge badge) return;
            e.PaintBackground(e.CellBounds, true);
            badge.Paint(grid, e.Graphics!, e.CellBounds);
            e.Handled = true;
        };
        void ResizeColumns()
        {
            grid.ColumnHeadersHeight = Theme.Scale(grid, Theme.Sizes.GridHeader);
            grid.RowTemplate.Height = Theme.Scale(grid, Theme.Sizes.GridRow);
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

    public static DataGridView CreateBaseGrid() => new()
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
            BackColor = Theme.Colors.AppBackground,
            ForeColor = Theme.Colors.TextPrimary,
        },
        DefaultCellStyle =
        {
            Font = Theme.Type.TableCell,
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
}
