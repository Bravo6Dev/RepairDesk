namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Small helpers that build the label/input rows and button bars shared by the data forms.</summary>
internal static class FormBuilder
{
    public static TableLayoutPanel FieldTable() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        ColumnCount = 2,
        ColumnStyles = { new ColumnStyle(SizeType.Absolute, 140), new ColumnStyle(SizeType.Percent, 100) },
        Padding = new Padding(Ui.Gap),
        RightToLeft = RightToLeft.Yes,
    };

    public static void AddRow(TableLayoutPanel table, string label, Control input)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(3, 8, 3, 3) }, 0, row);
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(3, 3, 3, 8);
        table.Controls.Add(input, 1, row);
    }

    public static TextBox TextInput(int maxLength, bool multiline = false) => new()
    {
        MaxLength = maxLength,
        Multiline = multiline,
        Height = multiline ? 70 : 28,
        RightToLeft = RightToLeft.Yes,
    };

    /// <summary>Native money input: 3 decimals (LYD), no thousands separator.</summary>
    public static NumericUpDown MoneyInput(decimal maximum) => new()
    {
        DecimalPlaces = 3,
        Minimum = 0,
        Maximum = maximum,
        ThousandsSeparator = false,
        RightToLeft = RightToLeft.Yes,
        TextAlign = HorizontalAlignment.Right,
    };

    public static NumericUpDown WholeNumberInput(int minimum, int maximum) => new()
    {
        DecimalPlaces = 0,
        Minimum = minimum,
        Maximum = maximum,
        ThousandsSeparator = false,
        RightToLeft = RightToLeft.Yes,
        TextAlign = HorizontalAlignment.Right,
    };

    public static AntdUI.Button ActionButton(string text, AntdUI.TTypeMini type = AntdUI.TTypeMini.Default, int width = 110) => new()
    {
        Text = text,
        Type = type,
        Size = new Size(width, 36),
        Margin = new Padding(Ui.Gap / 2),
    };

    public static FlowLayoutPanel ButtonBar() => new()
    {
        Dock = DockStyle.Bottom,
        AutoSize = true,
        FlowDirection = FlowDirection.LeftToRight,
        RightToLeft = RightToLeft.Yes,
        Padding = new Padding(Ui.Gap / 2),
    };

    public static DataGridView ReadOnlyGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Ui.Card,
        BorderStyle = BorderStyle.None,
        RightToLeft = RightToLeft.Yes,
        EnableHeadersVisualStyles = true,
    };

    public static DataGridViewTextBoxColumn Column(string name, string header, float weight = 1f) => new()
    {
        Name = name,
        HeaderText = header,
        FillWeight = weight * 100,
        SortMode = DataGridViewColumnSortMode.NotSortable,
    };
}
