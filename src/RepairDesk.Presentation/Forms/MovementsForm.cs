using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Read-only list of one part's stock movements, newest first.</summary>
internal sealed class MovementsForm : AppForm
{
    private readonly InventoryService _service;
    private readonly SparePartListItem _part;
    private readonly CancellationTokenSource _cts = new();
    private readonly DataGridView _grid = FormBuilder.ReadOnlyGrid();
    private readonly Label _empty = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly AntdUI.Button _close = FormBuilder.ActionButton(Strings.Close);

    public MovementsForm(InventoryService service, SparePartListItem part)
    {
        _service = service;
        _part = part;

        Text = $"{Strings.MovementsTitle}: {part.Name} ({part.Sku})";
        ClientSize = new Size(760, 420);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;

        _grid.Columns.AddRange(
            FormBuilder.Column("date", Strings.MovementDate, 1.3f),
            FormBuilder.Column("type", Strings.MovementType, 1.2f),
            FormBuilder.Column("delta", Strings.MovementDelta, 0.7f),
            FormBuilder.Column("reason", Strings.Reason, 2f),
            FormBuilder.Column("by", Strings.MovementBy, 1f));

        var host = new Panel { Dock = DockStyle.Fill };
        host.Controls.Add(_grid);
        host.Controls.Add(_empty);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_close);
        Controls.Add(host);
        Controls.Add(bar);

        CancelButton = _close;
        _close.Click += (_, _) => Close();
        _empty.Text = Strings.Loading;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cts.Cancel();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts.Dispose();
        }

        base.Dispose(disposing);
    }

    private async Task LoadAsync()
    {
        IReadOnlyList<StockMovementItem>? items = null;
        var outcome = await Dialogs.RunAsync(this, async () => items = await _service.ListMovementsAsync(_part.Id, _cts.Token));
        if (IsDisposed)
        {
            return;
        }

        if (outcome != ActionOutcome.Succeeded || items is null)
        {
            _empty.Text = Strings.DatabaseError;
            return;
        }

        foreach (var item in items)
        {
            var delta = item.QuantityDelta > 0 ? $"+{item.QuantityDelta}" : item.QuantityDelta.ToString();
            _grid.Rows.Add(
                Format.Date(item.CreatedAtUtc.ToLocalTime(), includeTime: true),
                Strings.MovementTypeName(item.Type),
                delta,
                item.Reason ?? string.Empty,
                item.StaffUsername);
        }

        _empty.Text = Strings.NoMovements;
        _empty.Visible = items.Count == 0;
        if (items.Count > 0)
        {
            _grid.BringToFront();
        }
    }
}
