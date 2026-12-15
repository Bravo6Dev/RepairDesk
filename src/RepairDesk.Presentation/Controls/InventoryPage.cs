using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class InventoryPage : ListPage<SparePartListItem>
{
    private readonly InventoryService _inventory;
    private readonly CheckBox _lowOnly;

    public InventoryPage(MainForm shell, InventoryService inventory, int staffAccountId, bool lowOnly = false)
        : this(shell, inventory, staffAccountId, new CheckBox
        {
            Text = Strings.LowStockOnly, Checked = lowOnly, AutoSize = true,
            Margin = new Padding(Theme.Space.Sm),
        }, Buttons.Default(Strings.OpenPart), Buttons.DangerText(Strings.Delete)) { }

    private InventoryPage(MainForm shell, InventoryService inventory, int staffAccountId, CheckBox lowOnly, Button open, Button delete)
        : base(Strings.InventoryTitle, Strings.InventorySearchHint, Strings.SparePartNew, Strings.NoSpareParts,
            lowOnly, [open, delete])
    {
        _inventory = inventory;
        _lowOnly = lowOnly;
        Grid.Columns.AddRange(
            Grids.Column("name", Strings.PartName, 1.7f),
            Grids.Column("sku", Strings.Sku, 1.3f),
            Grids.Column("category", Strings.Category, priority: 1),
            Grids.Number("selling", Strings.SellingPrice, 1.5f),
            Grids.Number("quantity", Strings.Quantity, .8f),
            Grids.Number("min", Strings.MinStock, priority: 1),
            Grids.Column("status", Strings.StockStatus));

        Bind(Keys.Delete, delete);
        lowOnly.CheckedChanged += (_, _) => RefreshList();
        CreateButton.Click += (_, _) =>
        {
            using var form = new SparePartEditForm(inventory, staffAccountId);
            if (form.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
        bool returning = false;
        VisibleChanged += (_, _) =>
        {
            if (!Visible || !returning) return;
            returning = false;
            RefreshList();
        };
        open.Click += async (_, _) =>
        {
            if (Selected is not { } item) return;
            returning = true;
            await shell.PushAsync(item.Name, () => new SparePartPage(shell, inventory, staffAccountId, item.Id));
        };
        delete.Click += (_, _) =>
        {
            if (Selected is not { } item) return;
            using var dialog = ConfirmDelete(inventory, item.Id, item.Name, item.Version);
            if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
        };
    }

    protected override bool ShowFilteredEmpty(EmptyState empty)
    {
        if (!_lowOnly.Checked) return false;
        empty.Display(Strings.NoLowStock, Strings.AllSpareParts, () => _lowOnly.Checked = false);
        return true;
    }

    protected override Task<IReadOnlyList<SparePartListItem>> LoadItemsAsync(string term, CancellationToken token)
        => _inventory.ListAsync(term, _lowOnly.Checked, token);

    protected override int Id(SparePartListItem item) => item.Id;

    protected override object[] Cells(SparePartListItem item) =>
        [item.Name, item.Sku, item.Category, Format.Money(item.SellingPrice), item.Quantity, item.MinStock,
            StockBadge(item.Quantity, item.IsLowStock)];

    internal static StatusBadge StockBadge(int quantity, bool low) => quantity == 0
        ? new(Strings.StockOut, Theme.Colors.Error, Theme.Colors.ErrorTint)
        : low ? new(Strings.StockLow, Theme.Colors.Warning, Theme.Colors.WarningTint)
              : new(Strings.StockOk, Theme.Colors.Success, Theme.Colors.SuccessTint);

    internal static ConfirmDialog ConfirmDelete(InventoryService inventory, int id, string name, uint version)
        => new(Strings.DeletePart, string.Format(Strings.SparePartDeleteConfirm, name), Strings.Delete,
            () => inventory.DeleteAsync(id, version), danger: true);
}
