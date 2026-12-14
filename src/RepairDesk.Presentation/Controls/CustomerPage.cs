using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomerPage : ShellPage
{
    private readonly MainForm _shell;
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly Action<int> _openRepair;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private readonly EmptyState _failure = new();
    private readonly Label _loading = Caption(Strings.Loading);
    private readonly Label _name = Caption("", Theme.Type.PageTitle);
    private readonly Label _contact = Caption("");
    private readonly Label _address = Caption("");
    private readonly DataGridView _deviceGrid = Grids.Create();
    private readonly DataGridView _history = Grids.Create();
    private readonly Label _noDevices = Caption(Strings.NoDevices);
    private readonly Label _noRepairs = Caption(Strings.NoRepairs);
    private readonly Button _editDevice = Buttons.Default(Strings.Edit);
    private readonly Button _deleteDevice = Buttons.DangerText(Strings.Delete);
    private readonly Button _open = Buttons.Default(Strings.OpenRepair);
    private readonly TableLayoutPanel _content = new()
    {
        Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        RowStyles =
        {
            new RowStyle(SizeType.Absolute, Theme.Sizes.PageHeader + Theme.Space.Xxxl),
            new RowStyle(SizeType.Percent, 50),
            new RowStyle(SizeType.Percent, 50),
        },
    };
    private int _customerId;
    private CustomerDetail? _detail;
    private DeviceSummary? Selected => _deviceGrid.CurrentRow?.Tag as DeviceSummary;

    public CustomerPage(MainForm shell, CustomerService customers, DeviceService devices, int customerId, Action<int> openRepair)
    {
        _shell = shell;
        _customers = customers;
        _devices = devices;
        _customerId = customerId;
        _openRepair = openRepair;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Lg);

        var create = Buttons.Default(Strings.CustomerNew);
        var edit = Buttons.Default(Strings.Edit);
        var delete = Buttons.DangerText(Strings.Delete);
        create.Click += async (_, _) => await EditCustomerAsync(null);
        edit.Click += async (_, _) => await EditCustomerAsync(_detail);
        delete.Click += async (_, _) => await DeleteCustomerAsync();
        var header = new Card { Padding = new Padding(Theme.Space.Md), Margin = Padding.Empty };
        header.Controls.Add(ListControls.Row(Theme.Space.Xl, _contact, _address));
        header.Controls.Add(ListControls.Row(Theme.Sizes.ControlHeight, _name, create, edit, delete));
        _content.Controls.Add(header, 0, 0);

        _deviceGrid.Columns.AddRange(
            Grids.Column("type", Strings.DeviceTypeLabel, 1.3f),
            Grids.Column("brand", Strings.Brand),
            Grids.Column("model", Strings.Model, 1.5f),
            Grids.Column("serial", Strings.SerialNumber, 1.6f),
            Grids.Number("repairs", Strings.RepairsCount, 1.4f));
        var add = Buttons.Primary(Strings.DeviceNew, "PlusOutlined");
        Bind(Keys.Control | Keys.N, add);
        Bind(Keys.Delete, _deleteDevice);
        add.Click += async (_, _) => await EditDeviceAsync(null);
        _editDevice.Click += async (_, _) => await EditDeviceAsync(Selected);
        _deleteDevice.Click += async (_, _) => await DeleteDeviceAsync();
        _deviceGrid.CurrentCellChanged += (_, _) => ShowHistory();
        _content.Controls.Add(Section(Strings.DevicesTitle, _deviceGrid, _noDevices, _editDevice, _deleteDevice, add), 0, 1);

        _history.Columns.AddRange(
            Grids.Column("number", Strings.RepairNumber, 1.2f),
            Grids.Column("status", Strings.Status, 1.6f),
            Grids.Column("issue", Strings.ReportedIssue, 2.4f),
            Grids.Column("received", Strings.ReceivedAt, 1.8f));
        _open.Click += async (_, _) =>
        {
            if (_history.CurrentRow?.Tag is not RepairSummary repair) return;
            _openRepair(repair.Id);
            await ReloadAsync();
        };
        _content.Controls.Add(Section(Strings.RepairHistoryTitle, _history, _noRepairs, _open), 0, 2);

        _loading.Visible = false;
        _loading.TextAlign = ContentAlignment.MiddleCenter;
        Controls.AddRange([_content, _failure, _loading]);
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _loading.Show();
            _loading.BringToFront();
        };
        Load += async (_, _) => await ReloadAsync();
    }

    private static Label Caption(string text, Font? font = null) => new()
    {
        Text = text, Dock = DockStyle.Fill, AutoEllipsis = true, UseMnemonic = false,
        Font = font ?? Theme.Type.Body, TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = font == null ? Theme.Colors.TextSecondary : Theme.Colors.TextPrimary,
    };

    private Card Section(string title, DataGridView grid, Label empty, params Button[] actions)
    {
        var card = new Card { Padding = new Padding(Theme.Space.Sm), Margin = new Padding(0, Theme.Space.Sm, 0, 0) };
        var toolbar = ListControls.Row(Theme.Sizes.NavItem, [Caption(title, Theme.Type.SectionTitle), ..actions]);
        empty.TextAlign = ContentAlignment.MiddleCenter;
        card.Controls.AddRange([grid, empty, toolbar]);
        grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) actions[0].PerformClick();
        };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyData is Keys.Enter or Keys.Delete && HandleShortcut(e.KeyData))
                e.SuppressKeyPress = true;
        };
        return card;
    }

    public override bool HandleShortcut(Keys keys)
    {
        if (keys == Keys.F5)
        {
            _ = ReloadAsync();
            return true;
        }
        if (keys == Keys.Enter && (_deviceGrid.Focused || _history.Focused))
        {
            (_deviceGrid.Focused ? _editDevice : _open).PerformClick();
            return true;
        }
        if (keys == Keys.Delete && !_deviceGrid.Focused) return false;
        return base.HandleShortcut(keys);
    }

    private async Task ReloadAsync(int? deviceId = null)
    {
        if (IsDisposed || !_content.Enabled) return;
        _content.Enabled = false;
        _failure.Hide();
        _delay.Start();
        CustomerDetail? detail = null;
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this,
            async () => detail = await _customers.GetAsync(_customerId, _lifetime.Token), message => error = message);
        if (IsDisposed) return;
        _delay.Stop();
        _loading.Hide();
        _content.Enabled = true;
        if (outcome == ActionOutcome.Stale)
        {
            await _shell.BackAsync();
            return;
        }
        if (detail == null)
        {
            _content.Hide();
            _failure.Display(error, Strings.StartupRetry, async () => await ReloadAsync());
            return;
        }

        _detail = detail;
        _shell.UpdateTitle(this, detail.FullName);
        _name.Text = detail.FullName;
        _contact.Text = string.Join("   ·   ", new[] { detail.Phone, detail.Email }.Where(s => s != null));
        _address.Text = detail.Address ?? "";
        deviceId ??= Selected?.Id;
        _deviceGrid.Rows.Clear();
        foreach (var device in detail.Devices)
        {
            var row = _deviceGrid.Rows[_deviceGrid.Rows.Add(Strings.DeviceTypeName(device.Type),
                device.Brand, device.Model, device.SerialNumber ?? "-", device.Repairs.Count)];
            row.Tag = device;
            if (device.Id == deviceId) _deviceGrid.CurrentCell = row.Cells[0];
        }
        _content.Show();
        _deviceGrid.Visible = detail.Devices.Count > 0;
        _noDevices.Visible = detail.Devices.Count == 0;
        ShowHistory();
    }

    private void ShowHistory()
    {
        var device = Selected;
        _editDevice.Enabled = _deleteDevice.Enabled = device != null;
        _history.Rows.Clear();
        foreach (var repair in device?.Repairs ?? [])
        {
            var row = _history.Rows[_history.Rows.Add(repair.RepairNumber, RepairBadge(repair.Status),
                repair.ReportedIssue, Format.Date(repair.ReceivedAt.ToLocalTime(), includeTime: true))];
            row.Tag = repair;
        }
        _open.Enabled = _history.Visible = _history.Rows.Count > 0;
        _noRepairs.Visible = _history.Rows.Count == 0;
    }

    private static StatusBadge RepairBadge(RepairStatus status)
    {
        var text = Strings.RepairStatusName(status);
        return status switch
        {
            RepairStatus.Received => new(text, Theme.Colors.Brown800, Theme.Colors.Brown100),
            RepairStatus.Diagnosing => new(text, Theme.Colors.Info, Theme.Colors.InfoTint),
            RepairStatus.AwaitingApproval => new(text, Theme.Colors.Warning, Theme.Colors.WarningTint),
            RepairStatus.InProgress => new(text, Theme.Colors.Brown800, Theme.Colors.Divider),
            RepairStatus.Completed => new(text, Theme.Colors.Success, Theme.Colors.SuccessTint),
            RepairStatus.Delivered => new(text, Theme.Colors.TextSecondary, Theme.Colors.Surface, Outline: true),
            _ => new(text, Theme.Colors.Error, Theme.Colors.ErrorTint),
        };
    }

    private async Task EditCustomerAsync(CustomerDetail? customer)
    {
        using var form = new CustomerEditForm(_customers, customer);
        if (form.ShowDialog(_shell) == DialogResult.Cancel) return;
        _customerId = form.CreatedId ?? _customerId;
        await ReloadAsync();
    }

    private async Task DeleteCustomerAsync()
    {
        if (_detail is not { } customer) return;
        using var dialog = CustomerEditForm.ConfirmDelete(_customers, customer.Id, customer.FullName, customer.Version);
        var result = dialog.ShowDialog(_shell);
        if (result == DialogResult.OK) await _shell.BackAsync();
        else if (result == DialogResult.Retry) await ReloadAsync();
    }

    private async Task EditDeviceAsync(DeviceSummary? device)
    {
        using var form = new DeviceEditForm(_devices, _customerId, device);
        if (form.ShowDialog(_shell) != DialogResult.Cancel) await ReloadAsync(form.SavedId);
    }

    private async Task DeleteDeviceAsync()
    {
        if (Selected is not { } device) return;
        using var dialog = new ConfirmDialog(Strings.DeviceDelete,
            string.Format(Strings.DeviceDeleteConfirm, $"{device.Brand} {device.Model}"),
            Strings.Delete, () => _devices.DeleteAsync(device.Id, device.Version), danger: true);
        if (dialog.ShowDialog(_shell) != DialogResult.Cancel) await ReloadAsync();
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
