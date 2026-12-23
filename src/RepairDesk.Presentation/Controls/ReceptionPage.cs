using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class ReceptionPage : ShellPage
{
    private sealed record Choice(int Id, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly RepairService _repairs;
    private readonly CustomerService _customers;
    private readonly DeviceService _devices;
    private readonly int _staff;
    private readonly Action _saved;
    private readonly System.Windows.Forms.Timer _debounce = new() { Interval = Theme.Sizes.LoadingDelay };
    private readonly CancellationTokenSource _lifetime = new();
    private int _lookupVersion;
    private bool _fixedCustomer;
    private bool _fixedDevice;
    private bool _changedSelection;
    private bool _writing;
    private int? _createdId;
    private Choice[] _deviceChoices = [];

    private readonly Panel _scroll = new() { Dock = DockStyle.Fill, AutoScroll = true, RightToLeft = RightToLeft.No };
    private readonly TableLayoutPanel _form = StackRows();
    private readonly TextBox _search = SearchInput(Strings.SearchHint);
    private readonly TextBox _deviceSearch = SearchInput(Strings.ReceiveDeviceSearch);
    private readonly Control _customerSearchBox;
    private readonly Control _deviceSearchBox;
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
    private readonly InlineAlert _customerStatus = new(AlertKind.Info);
    private readonly InlineAlert _deviceStatus = new(AlertKind.Info);
    private readonly InlineAlert _error = new();
    private readonly AntdUI.Button _submit = Buttons.Primary(Strings.ReceiveSubmit, OutlineIcons.Add);
    private readonly AntdUI.Button _cancel = Buttons.Default(Strings.Cancel);

    public ReceptionPage(RepairService repairs, CustomerService customers, DeviceService devices, int staff,
        Action cancel, Action<int> completed, Action saved, CustomerDetail? customer, DeviceSummary? device)
    {
        _repairs = repairs;
        _customers = customers;
        _devices = devices;
        _staff = staff;
        _saved = saved;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;

        var content = StackRows();
        content.Padding = new Padding(Theme.Sizes.PagePadding);
        AddRow(content, Caption(Strings.ReceiveTitle, Theme.Type.PageTitle));
        var subtitle = Caption(Strings.ReceiveSubtitle, Theme.Type.Body);
        subtitle.ForeColor = Theme.Colors.TextSecondary;
        subtitle.Margin = new Padding(0, Theme.Space.Xs, 0, Theme.Sizes.SectionGap);
        AddRow(content, subtitle);
        var card = new Card
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
            Padding = new Padding(Theme.Sizes.CardPadding), Margin = Padding.Empty,
        };
        card.Controls.Add(_form);
        AddRow(content, card);
        _scroll.Controls.Add(content);
        Controls.Add(_scroll);

        _customerSearchBox = ListControls.SearchBox(_search, () => _ = SearchCustomersAsync());
        _deviceSearchBox = ListControls.SearchBox(_deviceSearch, FilterDevices);
        _customerFields = Fields(_name, _phone);
        _type.FormattingEnabled = true;
        _type.Format += (_, e) => e.Value = Strings.DeviceTypeName((DeviceType)e.ListItem!);
        _type.Items.AddRange(Enum.GetValues<DeviceType>().Cast<object>().ToArray());
        _type.SelectedItem = DeviceType.Desktop;
        var typeField = StackRows();
        var typeLabel = Caption(Strings.DeviceTypeLabel + " *", Theme.Type.Emphasis);
        typeLabel.Margin = new Padding(0, 0, 0, Theme.Sizes.LabelGap);
        AddRow(typeField, typeLabel);
        AddRow(typeField, _type);
        _deviceFields = Fields(typeField, _brand, _model, _serial);
        _phone.Input.RightToLeft = _serial.Input.RightToLeft = RightToLeft.No;
        _issue.Input.PlaceholderText = Strings.ReceiveIssueHint;

        AddRow(_form, ListControls.Row(Theme.Sizes.ControlHeight, Caption(Strings.ReceiveCustomerDetails, Theme.Type.SectionTitle), _newCustomer));
        AddRow(_form, Fields(_customerSearchBox, _customer));
        AddRow(_form, _customerFields);
        AddRow(_form, _customerStatus);
        AddRow(_form, Divider());
        AddRow(_form, ListControls.Row(Theme.Sizes.ControlHeight, Caption(Strings.ReceiveDeviceDetails, Theme.Type.SectionTitle), _newDevice));
        AddRow(_form, Fields(_deviceSearchBox, _device));
        AddRow(_form, _deviceFields);
        AddRow(_form, _deviceStatus);
        AddRow(_form, _issue);
        AddRow(_form, _error);
        AddRow(_form, Divider());

        _submit.TabStop = _cancel.TabStop = true;
        _submit.AutoSizeMode = AntdUI.TAutoSize.Width;
        AddRow(_form, ListControls.Row(Theme.Sizes.ControlHeight, _submit, new Panel { Dock = DockStyle.Fill }, _cancel));
        _cancel.Click += (_, _) => cancel();
        _submit.Click += async (_, _) =>
        {
            if (await SaveChangesAsync() && _createdId is int id) completed(id);
        };

        if (customer != null && device != null)
        {
            _fixedCustomer = _fixedDevice = true;
            SelectSaved(_customer, _newCustomer, new(customer.Id, $"{customer.FullName} — {customer.Phone}"));
            SelectSaved(_device, _newDevice, DeviceChoice(device));
        }
        else
        {
            _search.TextChanged += (_, _) =>
            {
                ResetCustomerSearch();
                _customerStatus.Display(Strings.Loading);
                _debounce.Start();
            };
            _debounce.Tick += (_, _) => _ = SearchCustomersAsync();
            _customer.SelectionChangeCommitted += (_, _) =>
            {
                _changedSelection = true;
                _ = LoadDevicesAsync();
            };
            _device.SelectionChangeCommitted += (_, _) => _changedSelection = true;
            _deviceSearch.TextChanged += (_, _) => FilterDevices();
            _newCustomer.CheckedChanged += (_, _) =>
            {
                if (_fixedCustomer) return;
                if (_newCustomer.Checked)
                {
                    ResetCustomerSearch();
                    _newDevice.Checked = true;
                }
                else _ = SearchCustomersAsync();
                UpdateFields();
            };
            _newDevice.CheckedChanged += (_, _) =>
            {
                if (_newDevice.Checked) _deviceStatus.Hide();
                else if (!_fixedDevice) FilterDevices();
                UpdateFields();
            };
        }
        Load += (_, _) =>
        {
            if (_fixedDevice) BeginInvoke(() => _issue.Input.Focus());
            else _ = SearchCustomersAsync();
        };
        UpdateFields();
    }

    public override bool IsWriting => _writing;

    protected override bool HasUnsavedChanges => !_createdId.HasValue && new ReceptionDraft(
        _changedSelection || !_fixedDevice && _type.SelectedItem is DeviceType type && type != DeviceType.Desktop,
        _fixedCustomer ? "" : _name.Value, _fixedCustomer ? "" : _phone.Value,
        _fixedDevice ? "" : _brand.Value, _fixedDevice ? "" : _model.Value,
        _fixedDevice ? "" : _serial.Value, _issue.Value).HasUnsavedInput;

    private static CheckBox Toggle(string text) => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.None };

    private static TextBox SearchInput(string hint) => new() { PlaceholderText = hint, AccessibleName = hint };

    private static ComboBox Picker(string label) => new()
    {
        AccessibleName = label, DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Type.Input,
        Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, Theme.Sizes.FieldGap),
    };

    private static Label Caption(string text, Font font) => new()
    {
        Text = text, Font = font, AutoSize = true, Dock = DockStyle.Fill, UseMnemonic = false,
        TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty,
    };

    private static Control Divider() => new Panel
    {
        BackColor = Theme.Colors.Border, Height = Theme.Sizes.Border, Dock = DockStyle.Top,
        Margin = new Padding(0, Theme.Space.Sm, 0, Theme.Space.Sm),
    };

    private static TableLayoutPanel StackRows() => new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1, ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        Margin = Padding.Empty, RightToLeft = RightToLeft.Yes,
    };

    private static void AddRow(TableLayoutPanel table, Control control)
    {
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(control, 0, table.RowCount++);
    }

    private static TableLayoutPanel Fields(params Control[] controls)
    {
        var panel = StackRows();
        panel.ColumnCount = 3;
        panel.ColumnStyles[0].Width = 50;
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.Sizes.FieldGap));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < controls.Length; i++) panel.Controls.Add(controls[i], i % 2 * 2, i / 2);
        return panel;
    }

    private void UpdateFields()
    {
        _form.SuspendLayout();
        ArrangePicker(_customer, _customerSearchBox, !_fixedCustomer && !_newCustomer.Checked);
        _customer.Visible = !_newCustomer.Checked;
        _customerFields.Visible = _newCustomer.Checked;
        _newDevice.Visible = !_newCustomer.Checked && _deviceChoices.Length > 0 && !_fixedDevice;
        ArrangePicker(_device, _deviceSearchBox, !_newDevice.Checked && !_fixedDevice && _deviceChoices.Length > 0);
        _device.Visible = !_newDevice.Checked;
        _deviceFields.Visible = _newDevice.Checked;
        _form.ResumeLayout();
    }

    private static void ArrangePicker(ComboBox picker, Control search, bool showSearch)
    {
        var row = (TableLayoutPanel)picker.Parent!;
        search.Visible = showSearch;
        row.SetColumn(picker, showSearch ? 2 : 0);
        row.SetColumnSpan(picker, showSearch ? 1 : row.ColumnCount);
    }

    private void ResetCustomerSearch()
    {
        _lookupVersion++;
        _debounce.Stop();
        _customerStatus.Hide();
        _customer.Items.Clear();
        ResetDevices();
    }

    private void ResetDevices()
    {
        _deviceChoices = [];
        _deviceSearch.Clear();
        _device.Items.Clear();
        _deviceStatus.Hide();
        _newDevice.Checked = false;
        UpdateFields();
    }

    private async Task SearchCustomersAsync()
    {
        if (_fixedCustomer || _newCustomer.Checked || _writing) return;
        ResetCustomerSearch();
        var version = _lookupVersion;
        _customerStatus.Display(Strings.Loading);
        IReadOnlyList<CustomerListItem>? matches = null;
        string? error = null;
        await Dialogs.RunAsync(this, async () => matches = await _customers.SearchAsync(_search.Text, _lifetime.Token),
            message => error = message);
        if (IsDisposed || version != _lookupVersion) return;
        if (matches is not { Count: > 0 })
        {
            _customerStatus.Display(error ?? Strings.NoSearchResults);
            return;
        }
        _customerStatus.Hide();
        foreach (var match in matches) _customer.Items.Add(new Choice(match.Id, $"{match.FullName} — {match.Phone}"));
        _customer.SelectedIndex = 0;
        await LoadDevicesAsync();
    }

    private async Task LoadDevicesAsync()
    {
        var version = ++_lookupVersion;
        ResetDevices();
        if (_customer.SelectedItem is not Choice customer) return;
        _deviceStatus.Display(Strings.Loading);
        CustomerDetail? detail = null;
        string? error = null;
        await Dialogs.RunAsync(this, async () => detail = await _customers.GetAsync(customer.Id, _lifetime.Token),
            message => error = message);
        if (IsDisposed || version != _lookupVersion) return;
        if (detail == null)
        {
            _deviceStatus.Display(error ?? Strings.DatabaseError);
            return;
        }
        _deviceChoices = [.. detail.Devices.Select(DeviceChoice)];
        _newDevice.Checked = _deviceChoices.Length == 0;
        FilterDevices();
        UpdateFields();
    }

    private void FilterDevices()
    {
        var selected = _device.SelectedItem as Choice;
        var term = _deviceSearch.Text.Trim();
        var matches = _deviceChoices.Where(d => d.Label.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToArray();
        _device.Items.Clear();
        _device.Items.AddRange(matches);
        if (matches.Contains(selected)) _device.SelectedItem = selected;
        else if (matches.Length > 0) _device.SelectedIndex = 0;
        if (_deviceChoices.Length > 0 && matches.Length == 0) _deviceStatus.Display(Strings.NoSearchResults);
        else _deviceStatus.Hide();
    }

    private static Choice DeviceChoice(DeviceSummary device) =>
        new(device.Id, $"{Strings.DeviceTypeName(device.Type)} — {device.Brand} {device.Model} {device.SerialNumber}".TrimEnd());

    private bool ValidateInput()
    {
        var valid = _issue.ValidateRequired();
        if (_newCustomer.Checked) valid &= _name.ValidateRequired() & _phone.ValidateRequired();
        if (_newDevice.Checked) valid &= _brand.ValidateRequired() & _model.ValidateRequired();
        if ((!_newCustomer.Checked && _customer.SelectedItem == null) ||
            (!_newDevice.Checked && _device.SelectedItem == null))
        {
            _error.Display(Strings.PickCustomerAndDevice);
            return false;
        }
        return valid;
    }

    private static void SelectSaved(ComboBox picker, CheckBox toggle, Choice choice)
    {
        picker.Items.Clear();
        picker.Items.Add(choice);
        picker.SelectedIndex = 0;
        picker.Enabled = toggle.Enabled = false;
        toggle.Hide();
        toggle.Checked = false;
    }

    protected override async Task<bool> SaveChangesAsync()
    {
        if (_writing) return false;
        if (_createdId.HasValue) return true;
        _error.Hide();
        if (!ValidateInput())
        {
            if (_error.Visible) _scroll.ScrollControlIntoView(_error);
            else if (_newCustomer.Checked && string.IsNullOrWhiteSpace(_name.Value)) _name.Input.Focus();
            else if (_newCustomer.Checked && string.IsNullOrWhiteSpace(_phone.Value)) _phone.Input.Focus();
            else if (_newDevice.Checked && string.IsNullOrWhiteSpace(_brand.Value)) _brand.Input.Focus();
            else if (_newDevice.Checked && string.IsNullOrWhiteSpace(_model.Value)) _model.Input.Focus();
            else _issue.Input.Focus();
            return false;
        }

        _writing = _submit.Loading = true;
        _form.Enabled = false;
        try
        {
            await Dialogs.RunAsync(this, SaveReceptionAsync, _error.Display);
        }
        finally
        {
            _writing = _submit.Loading = false;
            _form.Enabled = true;
        }
        if (!_createdId.HasValue)
        {
            if (_error.Visible) _scroll.ScrollControlIntoView(_error);
            return false;
        }

        _saved();
        return true;
    }

    private async Task SaveReceptionAsync()
    {
        if (_newCustomer.Checked)
        {
            var id = await _customers.CreateAsync(new(_name.Value, _phone.Value, null, null, null));
            _fixedCustomer = true;
            SelectSaved(_customer, _newCustomer, new(id, $"{_name.Value} — {_phone.Value}"));
            UpdateFields();
        }
        if (_newDevice.Checked)
        {
            var customer = (Choice)_customer.SelectedItem!;
            var input = new DeviceInput((DeviceType)_type.SelectedItem!, _brand.Value, _model.Value, _serial.Value, null);
            var id = await _devices.AddAsync(customer.Id, input);
            // A retry must use the same customer and device even if the repair write fails.
            _fixedCustomer = _fixedDevice = true;
            SelectSaved(_customer, _newCustomer, customer);
            SelectSaved(_device, _newDevice, new(id, $"{Strings.DeviceTypeName(input.Type)} — {input.Brand} {input.Model} {input.SerialNumber}".TrimEnd()));
            UpdateFields();
        }
        _createdId = await _repairs.ReceiveAsync(((Choice)_device.SelectedItem!).Id, _issue.Value, _staff);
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
