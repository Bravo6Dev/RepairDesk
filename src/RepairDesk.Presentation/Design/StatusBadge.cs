using System.Drawing.Drawing2D;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;
using static RepairDesk.Presentation.Design.Theme.Colors;

namespace RepairDesk.Presentation.Design;

internal readonly record struct StatusBadge(string Text, Color Ink, Color Tint)
{
    private const TextFormatFlags MeasureFlags =
        TextFormatFlags.RightToLeft | TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
        TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    public static StatusBadge Repair(RepairStatus status)
    {
        var text = Strings.RepairStatusName(status);
        return status switch
        {
            RepairStatus.Received or RepairStatus.Delivered => new(text, Neutral, NeutralTint),
            RepairStatus.Diagnosing => new(text, Info, InfoTint),
            RepairStatus.AwaitingApproval => new(text, Warning, WarningTint),
            RepairStatus.InProgress => new(text, Brown, BrownTint),
            RepairStatus.Completed => new(text, Success, SuccessTint),
            _ => new(text, Error, ErrorTint),
        };
    }

    public static StatusBadge Payment(InvoicePaymentStatus status)
    {
        var text = Strings.PaymentStatusName(status);
        return status switch
        {
            InvoicePaymentStatus.Unpaid => new(text, Error, ErrorTint),
            InvoicePaymentStatus.PartiallyPaid => new(text, Warning, WarningTint),
            _ => new(text, Success, SuccessTint),
        };
    }

    public static StatusBadge Stock(int quantity, bool low) => quantity == 0
        ? new(Strings.StockOut, Error, ErrorTint)
        : low ? new(Strings.InventoryLowStock, Warning, WarningTint) : new(Strings.StockOk, Success, SuccessTint);

    public static StatusBadge Movement(StockMovementType type)
    {
        var text = Strings.MovementTypeName(type);
        return type switch
        {
            StockMovementType.StockIn => new(text, Success, SuccessTint),
            StockMovementType.Return => new(text, Info, InfoTint),
            StockMovementType.RepairConsumption => new(text, Brown, BrownTint),
            _ => new(text, Warning, WarningTint),
        };
    }

    public override string ToString() => Text;

    public void Paint(Control owner, Graphics graphics, Rectangle area)
    {
        var font = Theme.Type.CaptionEmphasis;
        var inset = Theme.Scale(owner, Theme.Sizes.BadgeInset);
        var gap = Theme.Scale(owner, Theme.Sizes.BadgeGap);
        var dot = Theme.Scale(owner, Theme.Sizes.BadgeDot);
        var height = Math.Min(area.Height, Theme.Scale(owner, Theme.Sizes.BadgeHeight));
        var measured = TextRenderer.MeasureText(graphics, Text, font, new Size(int.MaxValue, int.MaxValue), MeasureFlags).Width;
        var chromeWidth = 2 * inset + gap + dot;
        var width = Math.Min(area.Width, measured + chromeWidth);
        if (height < dot || width <= chromeWidth) return;

        var bounds = new Rectangle(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        var dotX = bounds.Right - inset - dot;
        var state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var tint = new SolidBrush(Tint);
        using var ink = new SolidBrush(Ink);
        graphics.FillRoundedRectangle(tint, bounds, Theme.ScaleCornerDiameter(owner, Theme.Sizes.BadgeRadius));
        graphics.FillEllipse(ink, dotX, bounds.Y + (height - dot) / 2, dot, dot);
        graphics.Restore(state);

        var textBounds = new Rectangle(bounds.X + inset, bounds.Y, width - chromeWidth, height);
        TextRenderer.DrawText(graphics, Text, font, textBounds, Ink,
            MeasureFlags | TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsClipping);
    }
}
