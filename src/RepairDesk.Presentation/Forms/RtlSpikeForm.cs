#if DEBUG
using System.ComponentModel;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Debug-only RTL spike: AntdUI controls next to native WinForms equivalents with Arabic and mixed
/// Arabic/Latin sample text. Built in code on purpose; it is a throwaway evaluation tool, not a product form.
/// </summary>
public sealed class RtlSpikeForm : Form
{
    private readonly string _autoAction;
    private AntdUI.Select? _select;
    private AntdUI.DatePicker? _datePicker;
    private AntdUI.Input? _antInput;
    private TextBox? _nativeInput;

    public RtlSpikeForm() : this(string.Empty)
    {
    }

    public RtlSpikeForm(string autoAction)
    {
        _autoAction = autoAction;
        Text = "RtlSpike (debug)";
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = new Font("Segoe UI", 10f);
        ClientSize = new Size(1100, 800);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUi();
    }

    private sealed record SampleRow(string RepairNumber, string Device, string Serial, string Status);

    private static readonly string[] Options = ["جهاز محمول", "حاسوب مكتبي", "طابعة HP-LaserJet", "شاشة Dell U2723"];

    private void BuildUi()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 8,
            RightToLeft = RightToLeft.Yes,
            Padding = new Padding(12),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Controls.Add(grid);

        AddHeader(grid, 0, "AntdUI", "WinForms الأصلي");

        // Input
        var antInput = new AntdUI.Input { Text = "طابعة HP LaserJet 1020 - SN: ABC-12345", PlaceholderText = "ابحث عن عميل", Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        var nativeInput = new TextBox { Text = "طابعة HP LaserJet 1020 - SN: ABC-12345", Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        _antInput = antInput;
        _nativeInput = nativeInput;
        AddRow(grid, 1, "حقل نص", antInput, nativeInput);

        // Select
        _select = new AntdUI.Select { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, PlaceholderText = "اختر نوع الجهاز" };
        foreach (var option in Options)
        {
            _select.Items.Add(option);
        }

        var nativeCombo = new ComboBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, DropDownStyle = ComboBoxStyle.DropDownList };
        nativeCombo.Items.AddRange(Options);
        AddRow(grid, 2, "قائمة منسدلة", _select, nativeCombo);

        // DatePicker
        _datePicker = new AntdUI.DatePicker { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, Value = new DateTime(2026, 12, 12), PlaceholderText = "تاريخ الاستلام" };
        var nativeDate = new DateTimePicker { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, RightToLeftLayout = true, Value = new DateTime(2026, 12, 12) };
        AddRow(grid, 3, "منتقي التاريخ", _datePicker, nativeDate);

        // Checkbox
        var antCheck = new AntdUI.Checkbox { Text = "تم تسليم الجهاز R-000123", Checked = true, Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        var nativeCheck = new CheckBox { Text = "تم تسليم الجهاز R-000123", Checked = true, Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        AddRow(grid, 4, "خانة اختيار", antCheck, nativeCheck);

        // Button (+ Message / Modal triggers)
        var antButton = new AntdUI.Button { Text = "حفظ ومتابعة", Type = AntdUI.TTypeMini.Primary, Dock = DockStyle.Fill };
        antButton.Click += (_, _) => AntdUI.Message.success(this, "تم الحفظ بنجاح: R-000123");
        var nativeButton = new Button { Text = "حفظ ومتابعة", Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        nativeButton.Click += (_, _) => MessageBox.Show(this, "تم الحفظ بنجاح: R-000123", "RepairDesk", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        AddRow(grid, 5, "زر (يفتح رسالة)", antButton, nativeButton);

        // Table
        var rows = new List<SampleRow>
        {
            new("R-000123", "لابتوب Lenovo ThinkPad", "SN-9F2K-001", "قيد الإصلاح"),
            new("R-000124", "طابعة HP LaserJet", "SN-77A-ZZ", "بانتظار الموافقة"),
            new("R-000125", "حاسوب مكتبي", "SN-0042", "تم التسليم"),
        };
        var antTable = new AntdUI.Table { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        antTable.Columns.Add(new AntdUI.Column(nameof(SampleRow.RepairNumber), "رقم الإصلاح"));
        antTable.Columns.Add(new AntdUI.Column(nameof(SampleRow.Device), "الجهاز"));
        antTable.Columns.Add(new AntdUI.Column(nameof(SampleRow.Serial), "الرقم التسلسلي"));
        antTable.Columns.Add(new AntdUI.Column(nameof(SampleRow.Status), "الحالة"));
        antTable.DataSource = rows;
        var nativeGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            RightToLeft = RightToLeft.Yes,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoGenerateColumns = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };
        nativeGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SampleRow.RepairNumber), HeaderText = "رقم الإصلاح" });
        nativeGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SampleRow.Device), HeaderText = "الجهاز" });
        nativeGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SampleRow.Serial), HeaderText = "الرقم التسلسلي" });
        nativeGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SampleRow.Status), HeaderText = "الحالة" });
        nativeGrid.DataSource = new BindingList<SampleRow>(rows);
        AddRow(grid, 6, "جدول", antTable, nativeGrid);
        grid.RowStyles[6] = new RowStyle(SizeType.Absolute, 170);

        // Menu (right-docked navigation)
        var antMenu = new AntdUI.Menu { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
        foreach (var text in new[] { "العملاء", "الأجهزة", "الفنيون", "المخزون" })
        {
            antMenu.Items.Add(new AntdUI.MenuItem(text));
        }

        var nativeMenu = new ListBox { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes, IntegralHeight = false };
        nativeMenu.Items.AddRange(["العملاء", "الأجهزة", "الفنيون", "المخزون"]);
        AddRow(grid, 7, "قائمة التنقل", antMenu, nativeMenu);
        grid.RowStyles[7] = new RowStyle(SizeType.Absolute, 130);

        Shown += async (_, _) => await RunAutoActionAsync();
    }

    private async Task RunAutoActionAsync()
    {
        await Task.Delay(700);
        switch (_autoAction)
        {
            case "typeant":
                if (_antInput is not null) { _antInput.Text = string.Empty; _antInput.Focus(); }
                break;
            case "typenative":
                if (_nativeInput is not null) { _nativeInput.Text = string.Empty; _nativeInput.Focus(); }
                break;
            case "message":
                AntdUI.Message.success(this, "تم الحفظ بنجاح: R-000123");
                AntdUI.Message.error(this, "تعذر الحفظ: SKU-8841");
                break;
            case "select":
                if (_select is not null) _select.ExpandDrop = true;
                break;
            case "date":
                if (_datePicker is not null) _datePicker.ExpandDrop = true;
                break;
            case "modal":
                AntdUI.Modal.open(this, "تأكيد الحذف", "هل تريد حذف الجهاز SN-9F2K-001؟");
                break;
        }
    }

    private static void AddHeader(TableLayoutPanel grid, int row, string antdui, string native)
    {
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        grid.Controls.Add(new Label { Text = "المكوّن", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) }, 0, row);
        grid.Controls.Add(new Label { Text = antdui, AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) }, 1, row);
        grid.Controls.Add(new Label { Text = native, AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold) }, 2, row);
    }

    private static void AddRow(TableLayoutPanel grid, int row, string caption, Control antdui, Control native)
    {
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        grid.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Right }, 0, row);
        antdui.Margin = new Padding(6);
        native.Margin = new Padding(6);
        grid.Controls.Add(antdui, 1, row);
        grid.Controls.Add(native, 2, row);
    }
}
#endif
