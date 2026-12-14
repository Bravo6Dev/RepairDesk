using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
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
    private readonly Card _summary = new() { Dock = DockStyle.Top, Visible = false };
    private readonly Label _identity = new()
    {
        Dock = DockStyle.Fill, AutoEllipsis = true, UseMnemonic = false,
        Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly Label _quantity = Metric(), _minimum = Metric(), _purchase = Metric(), _selling = Metric();
    private readonly Panel _badge = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _grid = Grids.Create();
    private readonly EmptyState _empty = new();
    private readonly Label _loading = new()
    {
        Dock = DockStyle.Fill, Text = Strings.Loading, TextAlign = ContentAlignment.MiddleCenter, Visible = false,
    };
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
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
        Padding = new(Theme.Space.Lg);

        var stockIn = Buttons.Primary(Strings.StockIn, "PlusOutlined");
        var adjust = Buttons.Default(Strings.StockAdjust);
        var edit = Buttons.Default(Strings.Edit);
        var delete = Buttons.DangerText(Strings.Delete);
        var actions = ListControls.Row(Theme.Sizes.ControlHeight, _identity, stockIn, adjust, edit, delete);
        var metrics = ListControls.Row(Theme.Sizes.PageHeader, _quantity, _minimum, _purchase, _selling, _badge);
        metrics.Dock = DockStyle.Bottom;
        _summary.Height = Theme.Sizes.CardPadding * 2 + actions.Height + Theme.Space.Sm + metrics.Height;
        _summary.Controls.AddRange([metrics, actions]);
        _badge.Paint += (_, e) =>
        {
            if (_part != null)
                InventoryPage.StockBadge(_part.Quantity, _part.IsLowStock).Paint(_badge, e.Graphics, _badge.ClientRectangle);
        };

        var title = new Label
        {
            Dock = DockStyle.Top, Height = Theme.Sizes.PageHeader, Text = Strings.MovementsTitle,
            Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
        };
        _grid.Columns.AddRange(
            Grids.Column("date", Strings.MovementDate, 1.6f),
            Grids.Column("type", Strings.MovementType, 1.5f),
            Grids.Number("delta", Strings.MovementDelta, .8f),
            Grids.Column("reason", Strings.Reason, 1.8f),
            Grids.Column("by", Strings.MovementBy));
        var card = new Card();
        card.Controls.AddRange([_grid, _empty, _loading]);
        Controls.AddRange([card, title, _summary]);
        Bind(Keys.Delete, delete);
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Delete && HandleShortcut(e.KeyData)) e.SuppressKeyPress = true;
        };
        stockIn.Click += (_, _) => ChangeStock(false);
        adjust.Click += (_, _) => ChangeStock(true);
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
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _loading.Show();
            _loading.BringToFront();
        };
        Load += (_, _) => Reload();
    }

    private static Label Metric() => new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true,
    };

    private void ChangeStock(bool adjustment)
    {
        if (_part == null) return;
        using var form = new StockChangeForm(_inventory, _staffAccountId, _part, adjustment);
        var result = form.ShowDialog(_shell);
        if (result == DialogResult.OK) _shell.ShowSuccess(adjustment ? Strings.StockAdjusted : Strings.StockReceived);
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
        _summary.Enabled = _empty.Enabled = false;
        _delay.Start();
        var error = Strings.DatabaseError;
        var token = _lifetime.Token;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var part = await _inventory.GetAsync(_id, token);
            var movements = await _inventory.ListMovementsAsync(_id, token);
            if (!IsDisposed) Display(part, movements);
        }, message => error = message);
        if (IsDisposed) return;
        _delay.Stop();
        _loading.Hide();
        _busy = false;
        _summary.Enabled = _empty.Enabled = true;
        if (outcome == ActionOutcome.Stale) await _shell.BackAsync();
        else if (outcome == ActionOutcome.Rejected)
        {
            _summary.Hide();
            _grid.Hide();
            _empty.Display(error, Strings.StartupRetry, Reload);
        }
    }

    private void Display(SparePartDetail part, IReadOnlyList<StockMovementItem> movements)
    {
        _part = part;
        _shell.SetRecordTitle(this, part.Name);
        _identity.Text = $"{part.Sku}  ·  {part.Category}";
        _quantity.Text = $"{Strings.CurrentQuantity}\n{part.Quantity}";
        _minimum.Text = $"{Strings.MinStock}\n{part.MinStock}";
        _purchase.Text = $"{Strings.PurchasePrice}\n{Format.Money(part.PurchasePrice)}";
        _selling.Text = $"{Strings.SellingPrice}\n{Format.Money(part.SellingPrice)}";
        _badge.Invalidate();
        _summary.Show();
        _grid.Rows.Clear();
        foreach (var movement in movements)
        {
            var delta = movement.QuantityDelta.ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture);
            _grid.Rows.Add("\u200e" + Format.Date(movement.CreatedAtUtc.ToLocalTime(), includeTime: true),
                MovementBadge(movement.Type), "\u200e" + delta, movement.Reason ?? "", movement.StaffUsername);
        }
        _grid.Visible = movements.Count > 0;
        if (movements.Count == 0)
            _empty.Display(Strings.NoMovements, Strings.StockIn, () => ChangeStock(false));
        else _empty.Hide();
    }

    private static StatusBadge MovementBadge(StockMovementType type)
    {
        var text = Strings.MovementTypeName(type);
        return type switch
        {
            StockMovementType.StockIn => new(text, Theme.Colors.Success, Theme.Colors.SuccessTint),
            StockMovementType.Return => new(text, Theme.Colors.Info, Theme.Colors.InfoTint),
            StockMovementType.RepairConsumption => new(text, Theme.Colors.Brown800, Theme.Colors.Brown100),
            _ => new(text, Theme.Colors.Warning, Theme.Colors.WarningTint),
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _delay.Dispose();
        }
        base.Dispose(disposing);
    }
}
