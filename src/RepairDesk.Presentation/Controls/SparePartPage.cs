using System.Globalization;
using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class SparePartPage : ShellPage
{
    private readonly MainForm _shell;
    private readonly InventoryService _inventory;
    private readonly int _staffAccountId;
    private readonly int _id;
    private readonly CancellationTokenSource _lifetime = new();
    private const int IdentityHeight = 116;
    private const int FinancialHeight = 140;
    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
    private readonly TableLayoutPanel _content = new()
    {
        Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        RightToLeft = RightToLeft.Yes,
    };
    private readonly Label _name = Caption(Theme.Type.PageTitle);
    private readonly Label _sku = Caption(Theme.Type.Emphasis);
    private readonly Label _quantity = MetricCard.Value(), _minimum = MetricCard.Value(),
        _purchase = MetricCard.Value(), _selling = MetricCard.Value();
    private readonly Label _purchaseValue = Caption(Theme.Type.Emphasis), _sellingValue = Caption(Theme.Type.Emphasis),
        _difference = Caption(Theme.Type.Emphasis), _movementCount = Caption(Theme.Type.Caption);
    private readonly Panel _badge = new() { Size = new(108, Theme.Sizes.BadgeHeight), Anchor = AnchorStyles.None };
    private readonly Card _movementCard = new();
    private readonly DataGridView _grid = Grids.Create();
    private readonly EmptyState _empty = new(), _failure = new();
    private readonly LoadingOverlay _loading = new();
    private SparePartDetail? _part;
    private bool _busy;

    public SparePartPage(MainForm shell, InventoryService inventory, int staffAccountId, int id)
    {
        _shell = shell;
        _inventory = inventory;
        _staffAccountId = staffAccountId;
        _id = id;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new(Theme.Sizes.PagePadding, Theme.Space.Sm, Theme.Sizes.PagePadding, Theme.Space.Md);

        var back = Buttons.Default("→  " + Strings.BackToInventory, Theme.Sizes.ButtonLong);
        back.AccessibleName = Strings.BackToInventory;
        back.Anchor = AnchorStyles.None;
        back.TabStop = true;
        back.Click += async (_, _) => await _shell.BackAsync();
        var navigation = ListControls.Row(Theme.Sizes.PageHeader, back, new Panel { Dock = DockStyle.Fill });

        var stockIn = Buttons.Primary(Strings.StockIn, OutlineIcons.Add);
        var edit = Buttons.Default(Strings.Edit, Theme.Sizes.ButtonShort);
        var delete = Buttons.Danger(Strings.Delete, Theme.Sizes.ButtonShort);
        foreach (var button in new[] { stockIn, edit, delete })
        {
            button.Anchor = AnchorStyles.None;
            button.TabStop = true;
        }

        _content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddSection(IdentityCard(stockIn, edit, delete), IdentityHeight);
        var metrics = ListControls.Row(0,
            MetricCard.Create(Strings.PartAvailableQuantity, Strings.PartStockUnits, _quantity,
                OutlineIcons.Stock, Theme.Colors.Brown, Theme.Colors.BrownTint),
            MetricCard.Create(Strings.MinStock, Strings.PartReorderThreshold, _minimum,
                OutlineIcons.Warning, Theme.Colors.Warning, Theme.Colors.WarningTint),
            MetricCard.Create(Strings.PartUnitPurchasePrice, Strings.PartPerUnit, _purchase,
                OutlineIcons.Money, Theme.Colors.Info, Theme.Colors.InfoTint),
            MetricCard.Create(Strings.PartUnitSellingPrice, Strings.PartPerUnit, _selling,
                OutlineIcons.Money, Theme.Colors.Brown, Theme.Colors.BrownTint));
        foreach (Control metric in metrics.Controls)
            metric.Margin = new Padding(Theme.Space.Xs, 0, Theme.Space.Xs, 0);
        AddSection(metrics, Theme.Sizes.KpiCardHeight);
        AddSection(FinancialCard(), FinancialHeight);

        var title = Caption(Theme.Type.SectionTitle, Strings.MovementsTitle);
        _movementCount.Dock = DockStyle.None;
        _movementCount.AutoSize = true;
        _movementCount.Anchor = AnchorStyles.None;
        _movementCount.ForeColor = Theme.Colors.TextSecondary;
        _grid.Columns.AddRange(
            Grids.Column("date", Strings.MovementDate, 1.05f),
            Grids.Column("time", Strings.MovementTime, .7f),
            Grids.Column("type", Strings.MovementType, 1.45f),
            Grids.Number("delta", Strings.Quantity, .75f),
            Grids.Column("by", Strings.MovementBy, 1.25f),
            Grids.Column("reference", Strings.MovementReference, 1.8f));
        _grid.HandleCreated += (_, _) => SizeMovementColumns();
        _grid.DpiChangedAfterParent += (_, _) => SizeMovementColumns();
        _movementCard.Controls.AddRange([_grid, _empty, ListControls.Row(Theme.Sizes.ControlHeight, title, _movementCount)]);
        AddSection(_movementCard, 0);
        _scroll.SizeChanged += (_, _) => SizeMovementCard();
        _scroll.DpiChangedAfterParent += (_, _) => SizeMovementCard();
        _scroll.Controls.Add(_content);
        _scroll.Hide();
        var body = new Panel { Dock = DockStyle.Fill };
        body.Controls.AddRange([_scroll, _failure, _loading]);
        Controls.AddRange([body, navigation]);
        SizeMovementCard();

        Bind(Keys.Delete, delete);
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Delete && HandleShortcut(e.KeyData)) e.SuppressKeyPress = true;
        };
        stockIn.Click += (_, _) => ReceiveStock();
        edit.Click += (_, _) =>
        {
            if (_part == null) return;
            using var form = new SparePartEditForm(_inventory, _staffAccountId, _part);
            if (form.ShowDialog(_shell) != DialogResult.Cancel) Reload();
        };
        delete.Click += async (_, _) =>
        {
            if (_part == null) return;
            using var dialog = InventoryPage.ConfirmDelete(_inventory, _id, _part.Name, _part.Version);
            var result = dialog.ShowDialog(_shell);
            if (result == DialogResult.OK) await _shell.BackAsync();
            else if (result == DialogResult.Retry) Reload();
        };
        Load += (_, _) => Reload();
    }

    private void AddSection(Control control, int height)
    {
        var row = _content.RowCount++;
        _content.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(0, 0, 0, Theme.Space.Md);
        _content.Controls.Add(control, 0, row);
    }

    private void SizeMovementCard()
    {
        var sections = Theme.Scale(this, IdentityHeight + Theme.Sizes.KpiCardHeight + FinancialHeight);
        var minimum = Theme.Scale(this, Theme.Sizes.ControlHeight + Theme.Sizes.GridHeader +
            3 * Theme.Sizes.GridRow + 2 * Theme.Sizes.CardPadding + Theme.Space.Md);
        _content.RowStyles[_content.GetRow(_movementCard)].Height = Math.Max(minimum, _scroll.ClientSize.Height - sections);
    }

    private void SizeMovementColumns()
    {
        int[] widths = [94, 62, 125, 66, 96, 110];
        var inset = new Padding(Theme.Scale(_grid, Theme.Space.Sm), 0, Theme.Scale(_grid, Theme.Space.Sm), 0);
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            column.MinimumWidth = Theme.Scale(_grid, widths[column.Index]);
            column.HeaderCell.Style.Padding = column.DefaultCellStyle.Padding = inset;
        }
    }

    private Card IdentityCard(params Control[] actions)
    {
        var icon = new PictureBox
        {
            Width = 54, Height = 54, Anchor = AnchorStyles.None,
            BackColor = Theme.Colors.BrownTint, SizeMode = PictureBoxSizeMode.CenterImage,
        };
        ListControls.SetIcon(icon, OutlineIcons.Stock, 28);
        _name.Dock = DockStyle.Top;
        _name.Height = Theme.Space.Xxl;
        _sku.RightToLeft = RightToLeft.No;
        _sku.TextAlign = ContentAlignment.MiddleRight;
        _badge.AccessibleRole = AccessibleRole.StaticText;
        _badge.Paint += (_, e) =>
        {
            if (_part is { } part)
                StatusBadge.Stock(part.Quantity, part.IsLowStock).Paint(_badge, e.Graphics, _badge.ClientRectangle);
        };
        var metadata = ListControls.Row(0, _badge, _sku);
        metadata.Dock = DockStyle.Fill;
        var text = new Panel { Dock = DockStyle.Fill };
        text.Controls.AddRange([metadata, _name]);
        var identity = ListControls.Row(0, icon, text);
        identity.Dock = DockStyle.Fill;
        var header = ListControls.Row(0, [identity, .. actions]);
        header.Dock = DockStyle.Fill;
        return new Card { Controls = { header } };
    }

    private Card FinancialCard()
    {
        var heading = Caption(Theme.Type.SectionTitle, Strings.PartFinancialValue);
        heading.Dock = DockStyle.Top;
        heading.Height = Theme.Space.Xxl;
        var values = ListControls.Row(0,
            FinancialFact(Strings.PartPurchaseValue, _purchaseValue),
            FinancialFact(Strings.PartPotentialSellingValue, _sellingValue),
            FinancialFact(Strings.PartUnitPriceDifference, _difference));
        values.Dock = DockStyle.Fill;
        return new Card { Controls = { values, heading } };
    }

    private static Panel FinancialFact(string caption, Label value)
    {
        var label = Caption(Theme.Type.Caption, caption);
        label.Dock = DockStyle.Top;
        label.Height = Theme.Space.Xl;
        label.ForeColor = Theme.Colors.TextSecondary;
        var fact = new Panel { Dock = DockStyle.Fill };
        fact.Controls.AddRange([value, label]);
        return fact;
    }

    private static Label Caption(Font font, string text = "") => new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
        UseMnemonic = false, Font = font, Text = text,
    };

    private void ReceiveStock()
    {
        if (_part == null) return;
        using var form = new StockChangeForm(_inventory, _staffAccountId, _part);
        var result = form.ShowDialog(_shell);
        if (result == DialogResult.OK) _shell.ShowSuccess(Strings.StockReceived);
        if (result != DialogResult.Cancel) Reload();
    }

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        Reload();
        return true;
    }

    private async void Reload()
    {
        if (_busy) return;
        _busy = true;
        _scroll.Enabled = _failure.Enabled = false;
        _loading.Begin();
        var error = Strings.DatabaseError;
        var token = _lifetime.Token;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var part = await _inventory.GetAsync(_id, token);
            var movements = await _inventory.ListMovementsAsync(_id, token);
            if (!IsDisposed) Display(part, movements);
        }, message => error = message);
        if (IsDisposed) return;
        _loading.End();
        _busy = false;
        _scroll.Enabled = _failure.Enabled = true;
        if (outcome == ActionOutcome.Stale) await _shell.BackAsync();
        else if (outcome == ActionOutcome.Rejected)
        {
            _scroll.Hide();
            _failure.Display(error, Strings.StartupRetry, Reload);
        }
    }

    private void Display(SparePartDetail part, IReadOnlyList<StockMovementItem> movements)
    {
        _part = part;
        _shell.UpdateTitle(this, part.Name);
        _name.Text = part.Name;
        _sku.Text = part.Sku;
        _badge.AccessibleName = StatusBadge.Stock(part.Quantity, part.IsLowStock).Text;
        _badge.Invalidate();
        _quantity.Text = part.Quantity.ToString(CultureInfo.InvariantCulture);
        _minimum.Text = part.MinStock.ToString(CultureInfo.InvariantCulture);
        _purchase.Text = Format.Money(part.PurchasePrice);
        _selling.Text = Format.Money(part.SellingPrice);
        _purchaseValue.Text = Format.Total(part.PurchaseValue);
        _sellingValue.Text = Format.Total(part.PotentialSellingValue);
        _difference.Text = Format.Total(part.UnitPriceDifference);
        _difference.ForeColor = part.UnitPriceDifference switch
        {
            > 0 => Theme.Colors.Success,
            < 0 => Theme.Colors.Error,
            _ => Theme.Colors.TextPrimary,
        };
        _movementCount.Text = string.Format(Strings.PartMovementCount, movements.Count);
        _grid.Rows.Clear();
        foreach (var movement in movements)
        {
            var local = ReportingCalendar.ToLocal(movement.CreatedAtUtc);
            var delta = movement.QuantityDelta.ToString("+0;-0;0", CultureInfo.InvariantCulture);
            var reference = movement.RepairNumber is { } number ? "\u200e" + number : movement.Reason ?? "—";
            var index = _grid.Rows.Add("\u200e" + Format.Date(local), "\u200e" + Format.Time(local),
                StatusBadge.Movement(movement.Type), "\u200e" + delta, movement.StaffDisplayName, reference);
            var deltaStyle = _grid.Rows[index].Cells["delta"].Style;
            deltaStyle.ForeColor = deltaStyle.SelectionForeColor = movement.QuantityDelta > 0
                ? Theme.Colors.Success : Theme.Colors.Error;
        }
        _grid.Visible = movements.Count > 0;
        if (movements.Count == 0)
            _empty.Display(Strings.NoMovements, Strings.StockIn, ReceiveStock);
        else _empty.Hide();
        _failure.Hide();
        _scroll.Show();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
