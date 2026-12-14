using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// One customer with their devices and the repair history of the selected device. Devices are added, edited and
/// deleted here; a device with repair history cannot be deleted. Closes with Retry when the customer vanished.
/// </summary>
internal sealed class CustomerDetailsForm : AppForm
{
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly int _customerId;
    private readonly CancellationTokenSource _cts = new();
    private readonly Label _summary = new() { Dock = DockStyle.Top, Height = 84, Padding = new Padding(Theme.Space.Md), RightToLeft = RightToLeft.Yes };
    private readonly Label _devicesTitle = new() { Dock = DockStyle.Top, Height = 28, Font = Theme.Type.PageTitle, Text = Strings.DevicesTitle };
    private readonly DataGridView _deviceGrid = FormBuilder.ReadOnlyGrid();
    private readonly Label _historyTitle = new() { Dock = DockStyle.Top, Height = 28, Font = Theme.Type.PageTitle, Text = Strings.RepairHistoryTitle };
    private readonly DataGridView _repairGrid = FormBuilder.ReadOnlyGrid();
    private readonly Label _emptyDevices = new() { Dock = DockStyle.Fill, Text = Strings.NoDevices, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly Label _emptyRepairs = new() { Dock = DockStyle.Fill, Text = Strings.NoRepairs, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Colors.TextSecondary, BackColor = Theme.Colors.Surface };
    private readonly AntdUI.Button _add = FormBuilder.ActionButton(Strings.Add, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _edit = FormBuilder.ActionButton(Strings.Edit);
    private readonly AntdUI.Button _delete = FormBuilder.ActionButton(Strings.Delete);
    private readonly AntdUI.Button _close = FormBuilder.ActionButton(Strings.Close);
    private CustomerDetail? _detail;
    private bool _busy;

    public CustomerDetailsForm(CustomerService customers, DeviceService devices, int customerId)
    {
        _customers = customers;
        _devices = devices;
        _customerId = customerId;

        Text = Strings.CustomerDetails;
        ClientSize = new Size(820, 640);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterParent;

        _deviceGrid.Columns.AddRange(
            FormBuilder.Column("type", Strings.DeviceTypeLabel),
            FormBuilder.Column("brand", Strings.Brand),
            FormBuilder.Column("model", Strings.Model),
            FormBuilder.Column("serial", Strings.SerialNumber, 1.4f),
            FormBuilder.Column("repairs", Strings.RepairsCount, 0.7f));
        _repairGrid.Columns.AddRange(
            FormBuilder.Column("number", Strings.RepairNumber),
            FormBuilder.Column("status", Strings.Status),
            FormBuilder.Column("issue", Strings.ReportedIssue, 3f),
            FormBuilder.Column("received", Strings.ReceivedAt));

        var devicesHost = new Panel { Dock = DockStyle.Top, Height = 200 };
        devicesHost.Controls.Add(_deviceGrid);
        devicesHost.Controls.Add(_emptyDevices);
        var historyHost = new Panel { Dock = DockStyle.Fill };
        historyHost.Controls.Add(_repairGrid);
        historyHost.Controls.Add(_emptyRepairs);

        var bar = FormBuilder.ButtonBar();
        bar.Controls.AddRange([_add, _edit, _delete, _close]);

        // Docking order: later-added controls are laid out first, so add bottom-up.
        Controls.Add(historyHost);
        Controls.Add(_historyTitle);
        Controls.Add(devicesHost);
        Controls.Add(_devicesTitle);
        Controls.Add(bar);
        Controls.Add(_summary);

        _deviceGrid.SelectionChanged += (_, _) => ShowRepairsOfSelectedDevice();
        _add.Click += async (_, _) => await AddAsync();
        _edit.Click += async (_, _) => await EditAsync();
        _delete.Click += async (_, _) => await DeleteAsync();
        _close.Click += (_, _) => Close();
        CancelButton = _close;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await ReloadAsync();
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

    private DeviceSummary? SelectedDevice =>
        _deviceGrid.CurrentRow?.Tag as DeviceSummary;

    private async Task ReloadAsync()
    {
        CustomerDetail? detail = null;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(_customerId, _cts.Token));
        if (IsDisposed)
        {
            return;
        }

        if (outcome != ActionOutcome.Succeeded || detail is null)
        {
            DialogResult = DialogResult.Retry; // the customer is gone or unreadable: let the list reload
            return;
        }

        _detail = detail;
        _summary.Text =
            $"{Strings.FullName}: {detail.FullName}\r\n{Strings.Phone}: {detail.Phone}\r\n" +
            $"{Strings.Email}: {detail.Email ?? "-"}   {Strings.Address}: {detail.Address ?? "-"}\r\n" +
            $"{Strings.Notes}: {detail.Notes ?? "-"}";

        var selectedId = SelectedDevice?.Id;
        _deviceGrid.Rows.Clear();
        foreach (var device in detail.Devices)
        {
            var index = _deviceGrid.Rows.Add(
                Strings.DeviceTypeName(device.Type), device.Brand, device.Model, device.SerialNumber ?? "-", device.Repairs.Count);
            _deviceGrid.Rows[index].Tag = device;
            if (device.Id == selectedId)
            {
                _deviceGrid.CurrentCell = _deviceGrid.Rows[index].Cells[0];
            }
        }

        _emptyDevices.Visible = detail.Devices.Count == 0;
        _emptyDevices.BringToFront();
        if (detail.Devices.Count == 0)
        {
            _deviceGrid.SendToBack();
        }

        UpdateButtons();
        ShowRepairsOfSelectedDevice();
    }

    private void ShowRepairsOfSelectedDevice()
    {
        _repairGrid.Rows.Clear();
        var device = SelectedDevice;
        foreach (var repair in device?.Repairs ?? [])
        {
            _repairGrid.Rows.Add(
                repair.RepairNumber,
                Strings.RepairStatusName(repair.Status),
                repair.ReportedIssue,
                Format.Date(repair.ReceivedAt.ToLocalTime(), includeTime: true));
        }

        _emptyRepairs.Visible = _repairGrid.Rows.Count == 0;
        _emptyRepairs.BringToFront();
        if (!_emptyRepairs.Visible)
        {
            _repairGrid.BringToFront();
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var hasSelection = SelectedDevice is not null;
        _add.Enabled = !_busy && _detail is not null;
        _edit.Enabled = !_busy && hasSelection;
        _delete.Enabled = !_busy && hasSelection;
    }

    private async Task AddAsync()
    {
        using var form = new DeviceEditForm(_devices, _customerId);
        if (form.ShowDialog(this) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task EditAsync()
    {
        if (SelectedDevice is not { } device)
        {
            Dialogs.Info(this, Strings.SelectRowFirst);
            return;
        }

        using var form = new DeviceEditForm(_devices, _customerId, device);
        if (form.ShowDialog(this) != DialogResult.Cancel)
        {
            await ReloadAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (_busy || SelectedDevice is not { } device)
        {
            return;
        }

        if (!Dialogs.Confirm(this, string.Format(Strings.DeviceDeleteConfirm, $"{device.Brand} {device.Model}")))
        {
            return;
        }

        _busy = true;
        UpdateButtons();
        await Dialogs.RunAsync(this, () => _devices.DeleteAsync(device.Id, device.Version, _cts.Token));
        _busy = false;
        if (!IsDisposed)
        {
            await ReloadAsync(); // always refresh: after success, a refusal or a conflict the screen may be stale
        }
    }
}
