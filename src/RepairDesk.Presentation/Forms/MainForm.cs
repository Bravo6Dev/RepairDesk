using RepairDesk.Business;
using RepairDesk.Presentation.Controls;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed partial class MainForm : AppForm
{
    private readonly Stack<(string Title, ShellPage Page)> _history = new();
    private readonly LinkLabel _location = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
        LinkColor = Theme.Colors.Primary, ActiveLinkColor = Theme.Colors.PrimaryHover,
        Font = Theme.Type.Emphasis, UseMnemonic = false, Margin = Padding.Empty, TabStop = false,
    };
    private readonly Label _date = new()
    {
        AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
        Font = Theme.Type.Caption, ForeColor = Theme.Colors.TextSecondary, Margin = Padding.Empty,
    };
    private readonly PictureBox _calendar = new()
    {
        Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.CenterImage, Margin = Padding.Empty,
    };
    private readonly Label _success = new()
    {
        Dock = DockStyle.Top, Visible = false, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
        ForeColor = Theme.Colors.Success, BackColor = Theme.Colors.SuccessTint, Font = Theme.Type.Emphasis,
    };
    private readonly System.Windows.Forms.Timer _hideSuccess = new() { Interval = 4000 };
    private readonly System.Windows.Forms.Timer _refreshDate = new() { Interval = 30000 };
    private StaffSession _session;
    private bool _leaving;
    private bool _closeApproved;
    private SidebarButton? _selected;
    private readonly SidebarButton _receptionNav;
    private Rectangle _workingArea;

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
        _location.LinkClicked += async (_, _) => await BackAsync();
        header.Controls.Add(_location, 0, 0);
        header.Controls.Add(_calendar, 1, 0);
        header.Controls.Add(_date, 2, 0);
        _refreshDate.Tick += (_, _) => UpdateDate();
        contentPanel.Controls.Add(_success);

        sidebar.AddCaption(Strings.Workspace);
        var home = AddModule(Strings.Dashboard, OutlineIcons.Dashboard);
        _receptionNav = sidebar.AddModule(Strings.Reception, OutlineIcons.Add);
        _receptionNav.Click += (_, _) => Receive();
        var repairNav = AddModule(Strings.Repairs, OutlineIcons.Repair,
            () => new RepairsPage(repairs, OpenRepair, () => Receive()));
        sidebar.AddCaption(Strings.Management);
        AddModule(Strings.Customers, OutlineIcons.Customers, () => new CustomersPage(customers, item =>
            OpenCustomer(item.Id, item.FullName)));
        AddModule(Strings.Inventory, OutlineIcons.Stock, () => new InventoryPage(this, inventory, _session.StaffAccountId));
        AddModule(Strings.Technicians, OutlineIcons.Person, () => new TechniciansPage(technicians, async item =>
            await PushAsync(Strings.TechnicianDetails, () => new TechnicianPage(this, technicians, item.Id, OpenRepair))));
        AddModule(Strings.Reports, OutlineIcons.Reports, () => new ReportsPage(reportQueries));

        home.Click += async (_, _) => await SwitchModuleAsync(home, CreateDashboard);
        sidebar.LogoutRequested += (_, _) => DialogResult = DialogResult.Retry;
        sidebar.SettingsRequested += async (_, _) => await SwitchModuleAsync(sidebar.SettingsButton,
            () => new SettingsPage(this, auth, _session, UpdateProfile));
        sidebar.ShowProfile(_session.DisplayName);
        Load += async (_, _) =>
        {
            ArrangeHeader();
            sidebar.Arrange();
            UpdateDate();
            _refreshDate.Start();
            home.PerformClick();
            try
            {
                var profile = await auth.GetProfileAsync(session);
                if (!IsDisposed && ReferenceEquals(_session, session)) UpdateProfile(profile);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                FailureLog.Write("sidebar profile", ex);
            }
        };
        ClientSizeChanged += (_, _) => ArrangeHeader();

        void UpdateProfile(StaffProfile profile)
        {
            _session = profile.Session;
            sidebar.ShowProfile(_session.DisplayName, profile.Photo);
        }

        ShellPage CreateDashboard() => new DashboardPage(dashboard, _session.DisplayName,
            filter => SwitchModuleAsync(repairNav, () => new RepairsPage(repairs, OpenRepair, () => Receive(), filter), reuseCurrent: false),
            OpenRepair, () => Receive());

        async void Receive(CustomerDetail? customer = null, DeviceSummary? device = null)
        {
            if (!_history.TryPeek(out var current) || current.Page is ReceptionPage) return;
            await PushAsync(Strings.Reception, () => new ReceptionPage(repairs, customers, devices, _session.StaffAccountId,
                () => _ = BackAsync(), OpenReceivedRepair, () => ShowSuccess(Strings.ReceiveSucceeded), customer, device));
        }

        async void OpenReceivedRepair(int id)
        {
            await BackAsync();
            OpenRepair(id);
        }

        Task OpenCustomer(int id, string name) =>
            PushAsync(name, () => new CustomerPage(this, customers, devices, id, OpenRepair, Receive));

        async void OpenRepair(int repairId) =>
            await PushAsync(Strings.RepairDetailsTitle, () => new RepairPage(this, repairs, technicians, devices,
                inventory, billing, reportQueries, repairId, _session.StaffAccountId, OpenCustomer, _history.Peek().Title));
    }

    private void UpdateDate() => _date.Text = Format.ShellDate(DateTime.UtcNow);

    private void ArrangeHeader()
    {
        var inset = Theme.Scale(this, Theme.Space.Xl);
        header.Height = Theme.Scale(this, ClientSize.Height < Theme.Scale(this, 600)
            ? Theme.Sizes.ControlHeight : Theme.Sizes.ShellHeader);
        header.Padding = new Padding(inset, 0, inset, Theme.Scale(this, Theme.Sizes.Border));
        _success.Padding = new Padding(inset, 0, inset, 0);
        _success.Height = Theme.Scale(this, Theme.Sizes.NavItem);
        header.ColumnStyles[1].Width = Theme.Scale(this, Theme.Space.Xl);
        var iconSize = Theme.Scale(this, 16);
        if (_calendar.Image?.Width != iconSize)
        {
            var previous = _calendar.Image;
            _calendar.Image = OutlineIcons.Render(OutlineIcons.Calendar, iconSize, Theme.Colors.TextSecondary);
            previous?.Dispose();
        }
    }

    private SidebarButton AddModule(string title, string icon, Func<ShellPage>? create = null)
    {
        var button = sidebar.AddModule(title, icon);
        if (create != null) button.Click += async (_, _) => await SwitchModuleAsync(button, create);
        return button;
    }

    private async Task SwitchModuleAsync(SidebarButton button, Func<ShellPage> create, bool reuseCurrent = true)
    {
        if (reuseCurrent && button == _selected)
        {
            await ReturnToAsync(1);
            return;
        }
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
        pagePanel.Controls.Add(page);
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

    public Task BackAsync() => ReturnToAsync(_history.Count - 1);

    private async Task ReturnToAsync(int depth)
    {
        if (depth < 1 || _history.Count <= depth || !await CanLeaveAsync()) return;
        while (_history.Count > depth) _history.Pop().Page.Dispose();
        UpdateBreadcrumb();
        var previous = _history.Peek().Page;
        previous.Show();
        previous.Select();
        previous.OnReturned();
    }

    private void UpdateBreadcrumb()
    {
        var receiving = _history.Peek().Page is ReceptionPage;
        _receptionNav.SetSelected(receiving);
        _selected?.SetSelected(!receiving);
        var prefix = $"{Strings.CenterLocation}  /  ";
        var parent = _history.Count > 1 ? _history.ElementAt(1).Title : null;
        _location.Text = parent == null ? prefix + _history.Peek().Title : $"{prefix}{parent}  /  {_history.Peek().Title}";
        _location.LinkArea = new LinkArea(prefix.Length, parent?.Length ?? 0);
        _location.TabStop = parent != null;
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
        BeginInvoke(ArrangeHeader);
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
