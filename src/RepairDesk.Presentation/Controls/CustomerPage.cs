using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class CustomerPage : ShellPage
{
    private const int HeaderHeight = Theme.Sizes.ControlHeight + Theme.Sizes.NavItem + 2 * Theme.Sizes.CardPadding;
    private const int SectionToolbarHeight = Theme.Sizes.ControlHeight + Theme.Space.Sm;
    private const int MinimumSectionHeight = SectionToolbarHeight + Theme.Space.Md + 2 * Theme.Sizes.CardPadding
        + Theme.Sizes.GridHeader + Theme.Sizes.GridRow + 2;

    private readonly MainForm _shell;
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly Action<int> _openRepair;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly EmptyState _failure = new();
    private readonly LoadingOverlay _loading = new();
    private readonly Label _name = Caption("", Theme.Type.PageTitle);
    private readonly Label _phone = Caption("", Theme.Type.Emphasis);
    private readonly Label _email = Caption("", Theme.Type.Emphasis);
    private readonly Label _address = Caption("", Theme.Type.Emphasis);
    private readonly DataGridView _deviceGrid = Grids.Create();
    private readonly DataGridView _history = Grids.Create();
    private readonly Label _noDevices = Caption(Strings.NoDevices);
    private readonly Label _noRepairs = Caption(Strings.NoRepairs);
    private readonly Button _receive = Buttons.Primary(Strings.ReceiveForRepair, OutlineIcons.Add);
    private readonly Button _editDevice = Buttons.Default(Strings.Edit, Theme.Sizes.ButtonShort);
    private readonly Button _deleteDevice = Buttons.Danger(Strings.Delete, Theme.Sizes.ButtonShort);
    private readonly TableLayoutPanel _content = new()
    {
        Dock = DockStyle.Top, RightToLeft = RightToLeft.Yes, ColumnCount = 1, RowCount = 3,
        ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        RowStyles =
        {
            new RowStyle(SizeType.Absolute, HeaderHeight),
            new RowStyle(SizeType.Percent, 50),
            new RowStyle(SizeType.Percent, 50),
        },
    };
    private int _customerId;
    private CustomerDetail? _detail;
    private DeviceSummary? Selected => _deviceGrid.CurrentRow?.Tag as DeviceSummary;

    public CustomerPage(MainForm shell, CustomerService customers, DeviceService devices, int customerId, Action<int> openRepair,
        Action<CustomerDetail?, DeviceSummary?> receive)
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
        Resize += (_, _) =>
        {
            var inset = Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
                ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding);
            Padding = new Padding(inset, 0, inset, inset);
        };

        var create = Buttons.Default(Strings.CustomerNew);
        var edit = Buttons.Default(Strings.Edit, Theme.Sizes.ButtonShort);
        var delete = Buttons.Danger(Strings.Delete, Theme.Sizes.ButtonShort);
        create.Click += async (_, _) => await EditCustomerAsync(null);
        edit.Click += async (_, _) => await EditCustomerAsync(_detail);
        delete.Click += async (_, _) => await DeleteCustomerAsync();
        var header = new Card { Margin = Padding.Empty };
        _phone.RightToLeft = _email.RightToLeft = RightToLeft.No;
        _phone.TextAlign = _email.TextAlign = ContentAlignment.MiddleRight;
        header.Controls.Add(ListControls.Row(Theme.Sizes.NavItem,
            Fact(Strings.Phone, _phone), Fact(Strings.Email, _email), Fact(Strings.Address, _address)));
        header.Controls.Add(ListControls.Row(Theme.Sizes.ControlHeight, _name, create, edit, delete));
        _content.Controls.Add(header, 0, 0);

        var deviceType = Grids.Column("type", Strings.DeviceTypeLabel, 1.3f);
        var serial = Grids.Column("serial", Strings.SerialNumber, 1.6f);
        _deviceGrid.Columns.AddRange(
            deviceType,
            Grids.Column("brand", Strings.Brand),
            Grids.Column("model", Strings.Model, 1.5f),
            serial,
            Grids.Number("repairs", Strings.RepairsTitle, 1.4f));
        var add = Buttons.Default(Strings.DeviceNew);
        Bind(Keys.Control | Keys.N, add);
        Bind(Keys.Delete, _deleteDevice);
        add.Click += async (_, _) => await EditDeviceAsync(null);
        _editDevice.Click += async (_, _) => await EditDeviceAsync(Selected);
        _deleteDevice.Click += async (_, _) => await DeleteDeviceAsync();
        _receive.Click += (_, _) =>
        {
            if (_detail == null || Selected is not { } device) return;
            receive(_detail, device);
        };
        _deviceGrid.CurrentCellChanged += (_, _) => ShowHistory();
        _deviceGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) _editDevice.PerformClick();
        };
        _content.Controls.Add(Section(Strings.DevicesTitle, _deviceGrid, _noDevices, add, _receive, _editDevice, _deleteDevice), 0, 1);

        var open = RepairsPage.OpenColumn();
        var number = Grids.Column("number", Strings.RepairListNumber, 1.2f);
        var received = Grids.Column("received", Strings.ReceivedAt, 1.8f);
        _history.Columns.AddRange(
            number,
            Grids.Column("status", Strings.Status, 1.6f),
            Grids.Column("issue", Strings.ReportedIssue, 2.4f),
            received, open);
        SizeColumns(_deviceGrid, (deviceType, 132), (serial, 146));
        SizeColumns(_history, (number, 108), (received, 156), (open, 60));
        _history.CellContentClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == open.Index) OpenRepair(e.RowIndex);
        };
        _history.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.ColumnIndex != open.Index) OpenRepair(e.RowIndex);
        };
        _content.Controls.Add(Section(Strings.RepairHistoryTitle, _history, _noRepairs), 0, 2);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
        scroll.Controls.Add(_content);
        scroll.Resize += (_, _) => _content.Height = Math.Max(scroll.ClientSize.Height,
            Theme.Scale(scroll, HeaderHeight + 2 * MinimumSectionHeight));
        Controls.AddRange([scroll, _failure, _loading]);
        Load += async (_, _) => await ReloadAsync();
    }

    private static Label Caption(string text, Font? font = null) => new()
    {
        Text = text, Dock = DockStyle.Fill, AutoEllipsis = true, UseMnemonic = false,
        Font = font ?? Theme.Type.Body, TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = font == null ? Theme.Colors.TextSecondary : Theme.Colors.TextPrimary,
    };

    private static Control Fact(string title, Label value)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(Theme.Space.Sm, 0, Theme.Space.Sm, 0) };
        var label = Caption(title);
        label.Dock = DockStyle.Top;
        label.Height = Theme.Space.Xl;
        panel.Controls.AddRange([value, label]);
        return panel;
    }

    private static void SizeColumns(DataGridView grid, params (DataGridViewColumn Column, int Width)[] columns)
    {
        void Apply()
        {
            foreach (var (column, width) in columns) column.MinimumWidth = Theme.Scale(grid, width);
        }

        grid.HandleCreated += (_, _) => Apply();
        grid.DpiChangedAfterParent += (_, _) => Apply();
    }

    private Card Section(string title, DataGridView grid, Label empty, params Button[] actions)
    {
        var card = new Card { Margin = new Padding(0, Theme.Space.Md, 0, 0) };
        var toolbar = ListControls.Row(SectionToolbarHeight,
            [Caption(title, Theme.Type.SectionTitle), ..actions]);
        toolbar.Padding = new Padding(0, 0, 0, Theme.Space.Sm);
        empty.TextAlign = ContentAlignment.MiddleCenter;
        card.Controls.AddRange([grid, empty, toolbar]);
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyData is Keys.Enter or Keys.Delete && HandleShortcut(e.KeyData))
                e.SuppressKeyPress = true;
        };
        return card;
    }

    public override void OnReturned() => _ = ReloadAsync();

    public override bool HandleShortcut(Keys keys)
    {
        if (keys == Keys.F5)
        {
            _ = ReloadAsync();
            return true;
        }
        if (keys == Keys.Enter && (_deviceGrid.Focused || _history.Focused))
        {
            if (_deviceGrid.Focused) _editDevice.PerformClick();
            else if (_history.CurrentRow is { } row) OpenRepair(row.Index);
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
        _loading.Begin();
        CustomerDetail? detail = null;
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this,
            async () => detail = await _customers.GetAsync(_customerId, _lifetime.Token), message => error = message);
        if (IsDisposed) return;
        _loading.End();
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
        _phone.Text = detail.Phone;
        _email.Text = detail.Email ?? "—";
        _address.Text = detail.Address ?? "—";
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
        _receive.Enabled = _editDevice.Enabled = _deleteDevice.Enabled = device != null;
        _history.Rows.Clear();
        foreach (var repair in device?.Repairs ?? [])
        {
            var row = _history.Rows[_history.Rows.Add(repair.RepairNumber, StatusBadge.Repair(repair.Status),
                repair.ReportedIssue, Format.Date(ReportingCalendar.ToLocal(repair.ReceivedAt), includeTime: true))];
            row.Tag = repair;
        }
        _history.Visible = _history.Rows.Count > 0;
        _noRepairs.Visible = _history.Rows.Count == 0;
    }

    private void OpenRepair(int rowIndex)
    {
        if (_history.Rows[rowIndex].Tag is RepairSummary repair) _openRepair(repair.Id);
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
        }
        base.Dispose(disposing);
    }
}
