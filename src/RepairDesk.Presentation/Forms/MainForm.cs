using RepairDesk.Business;
using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Application shell: navigation on the right (the form is mirrored, so a Left-docked panel appears on the right)
/// and the selected module page in the content area. Closes with <see cref="DialogResult.Retry"/> on logout.
/// </summary>
internal sealed partial class MainForm : AppForm
{
    private readonly StaffSession? _session;
    private readonly CustomerService? _customers;
    private readonly DeviceService? _devices;
    private readonly TechnicianService? _technicians;
    private readonly InventoryService? _inventory;
    private readonly RepairService? _repairs;
    private readonly BillingService? _billing;
    private readonly DashboardService? _dashboard;
    private readonly ReportQueries? _reportQueries;

    public MainForm()
    {
        InitializeComponent();
        navPanel.BackColor = navList.BackColor = Theme.Colors.Sidebar;
        appNameLabel.Font = Theme.Type.BrandMark;
        appNameLabel.ForeColor = Theme.Colors.Surface;
        userLabel.ForeColor = Theme.Colors.Selected;
        logoutButton.Font = Theme.Type.Button;
    }

    /// <summary>Without services every module shows the empty "coming soon" page (debug previews only).</summary>
    public MainForm(StaffSession session) : this()
    {
        _session = session;
    }

    public MainForm(StaffSession session, CustomerService customers, DeviceService devices, TechnicianService technicians, InventoryService inventory, RepairService repairs, BillingService billing, DashboardService dashboard, ReportQueries reportQueries)
        : this(session)
    {
        _customers = customers;
        _devices = devices;
        _technicians = technicians;
        _inventory = inventory;
        _repairs = repairs;
        _billing = billing;
        _dashboard = dashboard;
        _reportQueries = reportQueries;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (DesignMode)
        {
            return;
        }

        Text = Strings.AppTitle;
        appNameLabel.Text = Strings.AppName;
        logoutButton.Text = Strings.Logout;
        userLabel.Text = Strings.SignedInAs + _session?.Username;

        navList.ItemHeight = Theme.Scale(navList, Theme.Sizes.NavItem);
        navList.Items.AddRange([.. Strings.Modules]);
        navList.SelectedIndex = 0;

#if DEBUG
        var spikeButton = new Button { Text = Strings.RtlSpike, Dock = DockStyle.Bottom, Height = 32 };
        spikeButton.Click += (_, _) => new RtlSpikeForm().Show(this);
        navPanel.Controls.Add(spikeButton);
#endif
    }

    private void navList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (navList.SelectedItem is not string title)
        {
            return;
        }

        var previous = contentPanel.Controls.Cast<Control>().ToList();
        Control page = title switch
        {
            Strings.Dashboard when _dashboard is not null =>
                new DashboardPage(_dashboard) { Dock = DockStyle.Fill },
            Strings.Reports when _reportQueries is not null && _repairs is not null && _customers is not null =>
                new ReportsPage(_reportQueries, _repairs, _customers) { Dock = DockStyle.Fill },
            Strings.Customers when _customers is not null && _devices is not null =>
                new CustomersPage(_customers, _devices) { Dock = DockStyle.Fill },
            Strings.Technicians when _technicians is not null =>
                new TechniciansPage(_technicians) { Dock = DockStyle.Fill },
            Strings.Inventory when _inventory is not null && _session is not null =>
                new InventoryPage(_inventory, _session.StaffAccountId) { Dock = DockStyle.Fill },
            Strings.Repairs when _repairs is not null && _customers is not null && _technicians is not null && _inventory is not null && _billing is not null && _session is not null =>
                new RepairsPage(_repairs, _customers, _technicians, _inventory, _billing, _session.StaffAccountId) { Dock = DockStyle.Fill },
            _ => new ComingSoonPage(title) { Dock = DockStyle.Fill },
        };
        contentPanel.Controls.Add(page);
        foreach (var control in previous)
        {
            contentPanel.Controls.Remove(control);
            control.Dispose();
        }
    }

    private void navList_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(selected ? Theme.Colors.SidebarSelected : Theme.Colors.Sidebar);
        e.Graphics.FillRectangle(back, e.Bounds);

        var textBounds = Rectangle.Inflate(e.Bounds, -Theme.Scale(navList, Theme.Space.Lg), 0);
        TextRenderer.DrawText(
            e.Graphics,
            navList.Items[e.Index]?.ToString(),
            e.Font,
            textBounds,
            Theme.Colors.Surface,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
    }

    private void logoutButton_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Retry;
    }
}
