using RepairDesk.Business;
using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed partial class MainForm : AppForm
{
    private readonly Stack<(string Title, ShellPage Page)> _history = new();
    private readonly LinkLabel _back = new()
    {
        Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleLeft,
        LinkColor = Theme.Colors.Primary, ActiveLinkColor = Theme.Colors.PrimaryHover,
        Font = Theme.Type.Emphasis, Visible = false, UseMnemonic = false,
    };
    private readonly Label _success = new()
    {
        Dock = DockStyle.Top, Visible = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
        ForeColor = Theme.Colors.Success, BackColor = Theme.Colors.SuccessTint, Font = Theme.Type.Emphasis,
    };
    private readonly System.Windows.Forms.Timer _hideSuccess = new() { Interval = 4000 };
    private StaffSession _session;
    private bool _leaving;
    private bool _closeApproved;
    private SidebarButton? _selected;
    private Rectangle _workingArea;
    private bool _collapsed;

    public MainForm(StaffSession session, AuthService auth, CustomerService customers, DeviceService devices,
        TechnicianService technicians, InventoryService inventory, RepairService repairs,
        BillingService billing, DashboardService dashboard, ReportQueries reportQueries)
    {
        _session = session;
        InitializeComponent();
        Text = Strings.AppTitle;
        _hideSuccess.Tick += (_, _) =>
        {
            _hideSuccess.Stop();
            _success.Hide();
        };
        _back.LinkClicked += async (_, _) => await BackAsync();
        contentPanel.Controls.Add(_back);
        contentPanel.Controls.Add(_success);
        var toggle = new SidebarButton(Strings.AppName, OutlineIcons.Menu)
        {
            Font = Theme.Type.SectionTitle,
        };
        navPanel.Controls.Add(toggle);
        var home = AddModule(Strings.Dashboard, OutlineIcons.Dashboard);
        var repairNav = AddModule(Strings.Repairs, OutlineIcons.Repair,
            () => new RepairsPage(repairs, OpenRepair, () => Receive()));
        AddModule(Strings.Customers, OutlineIcons.Customers, () => new CustomersPage(customers, item =>
            OpenCustomer(item.Id, item.FullName)));
        var stockNav = AddModule(Strings.Inventory, OutlineIcons.Stock, () => new InventoryPage(this, inventory, _session.StaffAccountId));
        AddModule(Strings.Technicians, OutlineIcons.Person, () => new TechniciansPage(technicians));
        var reportNav = AddModule(Strings.Reports, OutlineIcons.Reports, () => new ReportsPage(reportQueries, repairs, customers));

        home.Click += async (_, _) => await SwitchModuleAsync(home, CreateDashboard);

        var logout = new SidebarButton(Strings.Logout, OutlineIcons.Logout)
        {
            Dock = DockStyle.Bottom, ForeColor = Theme.Colors.SidebarText,
        };
        logout.Click += (_, _) => DialogResult = DialogResult.Retry;
        navPanel.Controls.Add(logout);
        var user = new Label
        {
            Text = _session.DisplayName, Dock = DockStyle.Bottom, ForeColor = Theme.Colors.SidebarText,
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true, UseMnemonic = false,
        };
        navPanel.Controls.Add(user);
        user.BringToFront();
        AddModule(Strings.Settings, OutlineIcons.Settings, () => new SettingsPage(this, auth, _session, UpdateSession));
        logout.TabIndex = navPanel.Controls.Count;
        toggle.Click += (_, _) =>
        {
            _collapsed = !_collapsed;
            UpdateSidebar();
        };
        Load += (_, _) =>
        {
            UpdateSidebar();
            home.PerformClick();
        };
        DpiChanged += (_, _) => BeginInvoke(UpdateSidebar);
        ClientSizeChanged += (_, _) => UpdateSidebar();

        void UpdateSession(StaffSession updated)
        {
            _session = updated;
            user.Text = updated.DisplayName;
        }

        ShellPage CreateDashboard() => new DashboardPage(dashboard,
            (month, status) => SwitchModuleAsync(repairNav, () => new RepairsPage(repairs, OpenRepair, () => Receive(), month, status)),
            period => SwitchModuleAsync(reportNav, () => new ReportsPage(reportQueries, repairs, customers, ReportsPage.Kind.Revenue, period)),
            () => SwitchModuleAsync(stockNav, () => new InventoryPage(this, inventory, _session.StaffAccountId, lowOnly: true)));

        void Receive(CustomerDetail? customer = null, DeviceSummary? device = null)
        {
            using var dialog = new ReceptionDialog(repairs, customers, devices, _session.StaffAccountId, customer, device);
            if (dialog.ShowDialog(this) == DialogResult.OK) OpenRepair(dialog.CreatedId);
        }

        Task OpenCustomer(int id, string name) =>
            PushAsync(name, () => new CustomerPage(this, customers, devices, id, OpenRepair, Receive));

        async void OpenRepair(int repairId) =>
            await PushAsync(Strings.RepairDetailsTitle, () => new RepairPage(this, repairs, technicians, devices,
                inventory, billing, repairId, _session.StaffAccountId, OpenCustomer));

        void UpdateSidebar()
        {
            var inset = Theme.Scale(this, Theme.Space.Lg);
            _back.Padding = _success.Padding = new Padding(inset, 0, inset, 0);
            navPanel.Width = Theme.Scale(this, _collapsed ? Theme.Sizes.Rail : Theme.Sizes.Sidebar);
            toggle.Height = Theme.Scale(this, Theme.Sizes.Rail);
            user.Height = Theme.Scale(this, Theme.Sizes.ControlHeight);
            _back.Height = Theme.Scale(this, Theme.Sizes.ControlHeight);
            _success.Height = Theme.Scale(this, Theme.Sizes.NavItem);
            toggle.AccessibleName = _collapsed ? Strings.Expand : Strings.Collapse;
            var buttons = navPanel.Controls.OfType<SidebarButton>().ToArray();
            var availableHeight = navPanel.ClientSize.Height - toggle.Height - user.Height;
            var buttonHeight = Math.Clamp(availableHeight / (buttons.Length - 1),
                Theme.Scale(this, Theme.Sizes.CompactButtonHeight), Theme.Scale(this, Theme.Sizes.NavItem));
            foreach (var button in buttons)
            {
                if (button != toggle) button.Height = buttonHeight;
                tips.SetToolTip(button, button == toggle ? toggle.AccessibleName : _collapsed ? button.Text : null);
            }
        }
    }

    private SidebarButton AddModule(string title, string icon, Func<ShellPage>? create = null)
    {
        var button = new SidebarButton(title, icon) { Font = Theme.Type.Emphasis, TabIndex = navPanel.Controls.Count };
        navPanel.Controls.Add(button);
        button.BringToFront();
        if (create != null) button.Click += async (_, _) => await SwitchModuleAsync(button, create);
        return button;
    }

    private async Task SwitchModuleAsync(SidebarButton button, Func<ShellPage> create)
    {
        if (button == _selected && _history.Count == 1) return;
        if (!await CanLeaveAsync()) return;

        ShellPage next;
        try
        {
            next = create();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportNavigationFailure(ex);
            return;
        }
        while (_history.TryPop(out var entry)) entry.Page.Dispose();
        ShowPage(button.Text, next);
        _selected?.SetSelected(false);
        _selected = button;
        button.SetSelected(true);
    }

    // Pages are built before the shell is touched, so a failed construction leaves history, breadcrumb and sidebar as they were.
    private void ReportNavigationFailure(Exception ex)
    {
        FailureLog.Write("navigation", ex);
        Dialogs.Error(this, Strings.UnexpectedError);
    }

    public void ShowSuccess(string message)
    {
        _hideSuccess.Stop();
        _success.Text = message;
        _success.Show();
        _hideSuccess.Start();
    }

    public async Task PushAsync(string title, Func<ShellPage> create)
    {
        if (!await CanLeaveAsync()) return;
        ShellPage next;
        try
        {
            next = create();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportNavigationFailure(ex);
            return;
        }
        _history.Peek().Page.Hide();
        ShowPage(title, next);
    }

    private void ShowPage(string title, ShellPage page)
    {
        page.Dock = DockStyle.Fill;
        contentPanel.Controls.Add(page);
        page.BringToFront();
        _history.Push((title, page));
        UpdateBreadcrumb();
        page.Select();
    }

    public void UpdateTitle(ShellPage page, string title)
    {
        if (_history.Count < 2 || _history.Peek().Page != page) return;
        _history.Pop();
        _history.Push((title, page));
        UpdateBreadcrumb();
    }

    public async Task BackAsync()
    {
        if (_history.Count < 2 || !await CanLeaveAsync()) return;
        _history.Pop().Page.Dispose();
        UpdateBreadcrumb();
        var previous = _history.Peek().Page;
        previous.Show();
        previous.Select();
        previous.OnReturned();
    }

    private void UpdateBreadcrumb()
    {
        _back.Visible = _history.Count > 1;
        if (!_back.Visible) return;

        var parent = _history.ElementAt(1).Title;
        _back.Text = $"{parent}  ›  {_history.Peek().Title}";
        _back.LinkArea = new LinkArea(0, parent.Length);
    }

    private async Task<bool> CanLeaveAsync()
    {
        if (_leaving) return false;
        _leaving = true;
        try
        {
            return !_history.TryPeek(out var current) || await current.Page.CanLeaveAsync();
        }
        finally
        {
            _leaving = false;
        }
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (_closeApproved || e.Cancel) return;

        var leave = CanLeaveAsync();
        if (leave.IsCompletedSuccessfully)
        {
            e.Cancel = !leave.Result;
            return;
        }

        // The modal loop resets DialogResult when closing is cancelled. Preserve logout across an async save.
        var result = DialogResult;
        e.Cancel = true;
        if (await leave && !IsDisposed)
        {
            _closeApproved = true;
            DialogResult = result;
            Close();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData is (Keys.Control | Keys.F) or (Keys.Control | Keys.N) or Keys.Enter or Keys.Delete or Keys.Escape or Keys.F5
            && _history.TryPeek(out var current) && current.Page.HandleShortcut(keyData))
        {
            return true;
        }

        if (keyData == Keys.Escape && _history.Count > 1)
        {
            _ = BackAsync();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);
        if (IsHandleCreated && Screen.FromControl(this).WorkingArea != _workingArea)
            UpdateMinimumSize();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        UpdateMinimumSize();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        UpdateMinimumSize();
    }

    private void UpdateMinimumSize()
    {
        _workingArea = Screen.FromControl(this).WorkingArea;
        var desired = SizeFromClientSize(LogicalToDeviceUnits(new Size(900, 480)));
        MinimumSize = new Size(Math.Min(desired.Width, _workingArea.Width), Math.Min(desired.Height, _workingArea.Height));
    }
}
