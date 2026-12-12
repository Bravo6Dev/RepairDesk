using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Reception: pick a customer and one of their devices, describe the issue. Closes with OK and <see cref="CreatedId"/> on success.</summary>
internal sealed class ReceiveRepairForm : AppForm
{
    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly TextBox _search = FormBuilder.TextInput(100);
    private readonly AntdUI.Button _searchButton = FormBuilder.ActionButton(Strings.Search, width: 90);
    private readonly ComboBox _customer = new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
    private readonly ComboBox _device = new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
    private readonly TextBox _issue = FormBuilder.TextInput(RepairDesk.DataAccess.Entities.RepairOrder.MaxReportedIssueLength, multiline: true);
    private readonly AntdUI.Button _save = FormBuilder.ActionButton(Strings.Save, AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button _cancel = FormBuilder.ActionButton(Strings.Cancel);
    private bool _busy;
    private int _deviceLoadSequence;

    public ReceiveRepairForm(RepairService repairs, CustomerService customers, int staffAccountId)
    {
        _repairs = repairs;
        _customers = customers;
        _staffAccountId = staffAccountId;

        Text = Strings.ReceiveTitle;
        ClientSize = new Size(560, 400);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var searchRow = new TableLayoutPanel
        {
            ColumnCount = 2, Height = 40, RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 100) },
        };
        searchRow.Controls.Add(_search, 0, 0);
        searchRow.Controls.Add(_searchButton, 1, 0);

        var table = FormBuilder.FieldTable();
        FormBuilder.AddRow(table, Strings.Search, searchRow);
        FormBuilder.AddRow(table, Strings.Customer, _customer);
        FormBuilder.AddRow(table, Strings.Device, _device);
        FormBuilder.AddRow(table, Strings.ReportedIssue, _issue);
        var bar = FormBuilder.ButtonBar();
        bar.Controls.Add(_save);
        bar.Controls.Add(_cancel);
        Controls.Add(table);
        Controls.Add(bar);

        CancelButton = _cancel;
        _searchButton.Click += async (_, _) => await LoadCustomersAsync();
        _search.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadCustomersAsync();
            }
        };
        _customer.SelectedIndexChanged += async (_, _) => await LoadDevicesAsync();
        _save.Click += async (_, _) => await SaveAsync();
        _cancel.Click += (_, _) => Close();
    }

    public int CreatedId { get; private set; }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadCustomersAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true; // never abandon a write in flight
            return;
        }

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

    private async Task LoadCustomersAsync()
    {
        IReadOnlyList<CustomerListItem>? items = null;
        var term = _search.Text;
        var outcome = await Dialogs.RunAsync(this, async () => items = await _customers.SearchAsync(term, _cts.Token));
        if (IsDisposed || outcome != ActionOutcome.Succeeded || items is null)
        {
            return;
        }

        _customer.DataSource = null;
        _customer.DisplayMember = nameof(CustomerListItem.FullName);
        _customer.DataSource = items.ToList();
        if (items.Count == 0)
        {
            _device.DataSource = null;
        }
    }

    private async Task LoadDevicesAsync()
    {
        var sequence = ++_deviceLoadSequence; // a slower, older selection must not overwrite a newer one
        _device.DataSource = null;
        if (_customer.SelectedItem is not CustomerListItem customer)
        {
            return;
        }

        CustomerDetail? detail = null;
        var outcome = await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(customer.Id, _cts.Token));
        if (IsDisposed || sequence != _deviceLoadSequence || outcome != ActionOutcome.Succeeded || detail is null)
        {
            return;
        }

        _device.DisplayMember = nameof(DeviceChoice.Label);
        _device.DataSource = detail.Devices
            .Select(d => new DeviceChoice(d.Id, $"{Strings.DeviceTypeName(d.Type)}: {d.Brand} {d.Model}" + (d.SerialNumber is null ? string.Empty : $" ({d.SerialNumber})")))
            .ToList();
        if (detail.Devices.Count == 0)
        {
            Dialogs.Info(this, Strings.CustomerHasNoDevices);
        }
    }

    private async Task SaveAsync()
    {
        if (_busy)
        {
            return;
        }

        if (_device.SelectedItem is not DeviceChoice device)
        {
            Dialogs.Error(this, Strings.PickCustomerAndDevice);
            return;
        }

        var issue = _issue.Text;
        SetBusy(true);
        var id = 0;
        var outcome = await Dialogs.RunAsync(this, async () => id = await _repairs.ReceiveAsync(device.Id, issue, _staffAccountId, _cts.Token));
        if (IsDisposed)
        {
            return;
        }

        SetBusy(false);
        if (outcome == ActionOutcome.Succeeded)
        {
            CreatedId = id;
            DialogResult = DialogResult.OK;
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ControlBox = !busy;
        _customer.Enabled = !busy;
        _device.Enabled = !busy;
        _issue.Enabled = !busy;
        _save.Enabled = !busy;
        _cancel.Enabled = !busy;
        _save.Loading = busy;
    }

    private sealed record DeviceChoice(int Id, string Label);
}
