using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class ReceptionDialog : AppDialog
{
    private sealed record Choice(int Id, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly int _staff;
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = 300 };
    private readonly CancellationTokenSource _lifetime = new();
    private int _sequence;
    private bool _fixedCustomer;
    private bool _fixedDevice;

    private readonly TextBox _search = new() { PlaceholderText = Strings.SearchHint, AccessibleName = Strings.SearchHint };
    private readonly Control _searchRow;
    private readonly ComboBox _customer = Picker(Strings.Customer);
    private readonly ComboBox _device = Picker(Strings.Device);
    private readonly CheckBox _newCustomer = Toggle(Strings.CustomerNew);
    private readonly CheckBox _newDevice = Toggle(Strings.DeviceNew);
    private readonly TextField _name = new(Strings.FullName, null, Customer.MaxFullNameLength);
    private readonly TextField _phone = new(Strings.Phone, null, Customer.MaxPhoneLength);
    private readonly ComboBox _type = Picker(Strings.DeviceTypeLabel);
    private readonly TextField _brand = new(Strings.Brand, null, Device.MaxBrandLength);
    private readonly TextField _model = new(Strings.Model, null, Device.MaxModelLength);
    private readonly TextField _serial = new(Strings.SerialNumber, null, Device.MaxSerialNumberLength, required: false);
    private readonly TextField _issue = new(Strings.ReportedIssue, null, RepairOrder.MaxReportedIssueLength, multiline: true);
    private readonly Control _customerFields;
    private readonly Control _deviceFields;
    private readonly Label _error = new() { ForeColor = Theme.Colors.Error, AutoSize = true, Visible = false };

    public int CreatedId { get; private set; }

    public ReceptionDialog(RepairService repairs, CustomerService customers, DeviceService devices, int staff,
        CustomerDetail? customer = null, DeviceSummary? device = null)
        : base(Strings.ReceiveTitle, Strings.ReceiveDevice)
    {
        _repairs = repairs;
        _customers = customers;
        _devices = devices;
        _staff = staff;

        AddContent(Section(Strings.Customer, _newCustomer));
        _searchRow = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Sm, ListControls.SearchBox(_search, Search));
        AddContent(_searchRow);
        AddContent(_customer);
        AddContent(_customerFields = Fields(_name, _phone));

        AddContent(Section(Strings.Device, _newDevice));
        AddContent(_device);
        _type.Format += (_, e) => e.Value = Strings.DeviceTypeName((DeviceType)e.ListItem!);
        _type.FormattingEnabled = true;
        _type.Items.AddRange(Enum.GetValues<DeviceType>().Cast<object>().ToArray());
        _type.SelectedItem = DeviceType.Desktop;
        var typeField = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty };
        typeField.Controls.Add(new Label { Text = Strings.DeviceTypeLabel + " *", AutoSize = true, Font = Theme.Type.Emphasis });
        typeField.Controls.Add(_type);
        AddContent(_deviceFields = Fields(typeField, _brand, _model, _serial));
        AddContent(_error);
        AddContent(_issue);

        if (customer != null && device != null)
        {
            _fixedCustomer = _fixedDevice = true;
            SelectSaved(_customer, _newCustomer, new(customer.Id, $"{customer.FullName} — {customer.Phone}"));
            SelectSaved(_device, _newDevice, DeviceChoice(device));
            Shown += (_, _) => _issue.Input.Focus();
        }
        else
        {
            _search.TextChanged += (_, _) =>
            {
                _sequence++;
                _customer.Items.Clear();
                _device.Items.Clear();
                _debounce.Stop();
                _debounce.Start();
            };
            _debounce.Tick += (_, _) => Search();
            _customer.SelectionChangeCommitted += (_, _) => LoadDevices();
            _newCustomer.CheckedChanged += (_, _) =>
            {
                if (_newCustomer.Checked)
                {
                    _sequence++;
                    _debounce.Stop();
                    _device.Items.Clear();
                    _newDevice.Checked = true;
                }
                else if (!_fixedCustomer) Search();
                UpdateFields();
            };
            _newDevice.CheckedChanged += (_, _) => UpdateFields();
            Shown += (_, _) => Search();
        }
        UpdateFields();
    }

    private static CheckBox Toggle(string text) => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.None };

    private static ComboBox Picker(string label) => new()
    {
        AccessibleName = label, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Type.Input,
        Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap),
    };

    private static Control Section(string title, CheckBox toggle) =>
        ListControls.Row(Theme.Sizes.ControlHeight, new Label
        {
            Text = title + " *", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = Theme.Type.SectionTitle,
        }, toggle);

    private static Control Fields(params Control[] controls)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty, ColumnCount = 3,
            ColumnStyles =
            {
                new ColumnStyle(SizeType.Percent, 50),
                new ColumnStyle(SizeType.Absolute, Theme.Sizes.FieldGap),
                new ColumnStyle(SizeType.Percent, 50),
            },
        };
        for (int i = 0; i < controls.Length; i++) panel.Controls.Add(controls[i], i % 2 * 2, i / 2);
        return panel;
    }

    private void UpdateFields()
    {
        _searchRow.Visible = !_fixedCustomer && !_newCustomer.Checked;
        _customer.Visible = !_newCustomer.Checked;
        _customerFields.Visible = _newCustomer.Checked;
        _newDevice.Visible = !_newCustomer.Checked && _device.Items.Count > 0 && !_fixedDevice;
        _device.Visible = !_newDevice.Checked;
        _deviceFields.Visible = _newDevice.Checked;
        _error.Hide();
        if (Visible) Fit();
    }

    private async void Search()
    {
        _debounce.Stop();
        var sequence = ++_sequence;
        _customer.Items.Clear();
        _device.Items.Clear();
        _newDevice.Checked = false;
        UpdateFields();
        IReadOnlyList<CustomerListItem>? matches = null;
        var error = Strings.NoSearchResults;
        await Dialogs.RunAsync(this, async () => matches = await _customers.SearchAsync(_search.Text, _lifetime.Token),
            message => error = message);
        if (IsDisposed || sequence != _sequence) return;
        if (matches is not { Count: > 0 })
        {
            ShowError(error);
            return;
        }
        foreach (var match in matches) _customer.Items.Add(new Choice(match.Id, $"{match.FullName} — {match.Phone}"));
        _customer.SelectedIndex = 0;
        LoadDevices();
    }

    private async void LoadDevices()
    {
        var sequence = ++_sequence;
        _device.Items.Clear();
        _newDevice.Checked = false;
        UpdateFields();
        if (_customer.SelectedItem is not Choice customer) return;
        CustomerDetail? detail = null;
        var error = Strings.DatabaseError;
        await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(customer.Id, _lifetime.Token),
            message => error = message);
        if (IsDisposed || sequence != _sequence) return;
        if (detail == null)
        {
            ShowError(error);
            return;
        }
        foreach (var device in detail.Devices) _device.Items.Add(DeviceChoice(device));
        if (_device.Items.Count == 0) _newDevice.Checked = true;
        else _device.SelectedIndex = 0;
        UpdateFields();
    }

    private static Choice DeviceChoice(DeviceSummary device) =>
        new(device.Id, $"{Strings.DeviceTypeName(device.Type)} — {device.Brand} {device.Model} {device.SerialNumber}");

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.Show();
        Fit();
    }

    protected override bool ValidateInput()
    {
        var valid = _issue.ValidateRequired();
        if (_newCustomer.Checked) valid &= _name.ValidateRequired() & _phone.ValidateRequired();
        if (_newDevice.Checked) valid &= _brand.ValidateRequired() & _model.ValidateRequired();
        if ((!_newCustomer.Checked && _customer.SelectedItem == null) ||
            (!_newDevice.Checked && _device.SelectedItem == null))
        {
            ShowError(Strings.PickCustomerAndDevice);
            return false;
        }
        return valid;
    }

    private static void SelectSaved(ComboBox picker, CheckBox toggle, Choice saved)
    {
        picker.Items.Clear();
        picker.Items.Add(saved);
        picker.SelectedIndex = 0;
        picker.Enabled = toggle.Enabled = toggle.Visible = false;
        toggle.Checked = false;
    }

    protected override async Task ExecuteAsync()
    {
        if (_newCustomer.Checked)
        {
            var id = await _customers.CreateAsync(new(_name.Value, _phone.Value, null, null, null));
            _fixedCustomer = true;
            SelectSaved(_customer, _newCustomer, new(id, $"{_name.Value} — {_phone.Value}"));
        }
        if (_newDevice.Checked)
        {
            var customer = (Choice)_customer.SelectedItem!;
            var input = new DeviceInput((DeviceType)_type.SelectedItem!, _brand.Value, _model.Value, _serial.Value, null);
            var id = await _devices.AddAsync(customer.Id, input);
            _fixedCustomer = _fixedDevice = true;
            _newCustomer.Visible = _customer.Enabled = false;
            SelectSaved(_device, _newDevice, new(id, $"{input.Brand} {input.Model} {input.SerialNumber}"));
        }
        CreatedId = await _repairs.ReceiveAsync(((Choice)_device.SelectedItem!).Id, _issue.Value, _staff);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
            _debounce.Dispose();
        }
        base.Dispose(disposing);
    }
}
