using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using RepairDesk.Presentation.Reporting;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairPage : ShellPage
{
    private readonly MainForm _shell;
    private readonly RepairService _repairs;
    private readonly InventoryService _inventory;
    private readonly BillingService _billing;
    private readonly ReportQueries _reports;
    private readonly BillingTab _billingTab = new();
    private readonly int _id;
    private readonly int _staff;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly EmptyState _failure = new();
    private readonly LoadingOverlay _loading = new();
    private readonly Label _number = Caption("");
    private readonly Panel _badge = new() { Width = Theme.Sizes.BadgeWidth, Dock = DockStyle.None, Height = Theme.Sizes.ControlHeight };
    private readonly LinkLabel _customer = new()
    {
        Dock = DockStyle.Fill, LinkColor = Theme.Colors.Primary, UseMnemonic = false,
        Font = Theme.Type.Emphasis, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
    };
    private readonly Label _device = Caption("");
    private readonly Label _technician = Caption("");
    private readonly Label _received = Caption("");
    private readonly Button _change = Buttons.Default(Strings.AssignTechnician, Theme.Sizes.ButtonCompact);
    private readonly Button _primary = Buttons.Primary("");
    private readonly Button _revise = Buttons.Default(Strings.ReviseEstimate, Theme.Sizes.ButtonCompact);
    private readonly Button _reopen = Buttons.Default(Strings.ReopenRepair, Theme.Sizes.ButtonCompact);
    private readonly Button _cancel = Buttons.Danger(Strings.CancelRepair);
    private TableLayoutPanel _headerActions = null!;
    private readonly Label _hint = Caption(Strings.AssignFirst);
    private readonly InlineAlert _error = new();
    private readonly RepairStepper _steps = new();
    private readonly TableLayoutPanel _reasons = Stack();
    private readonly CheckBox _diagnosisTab;
    private readonly CheckBox _partsTab;
    private readonly CheckBox _billingTabButton;
    private readonly CheckBox _historyTab;
    private readonly Panel _diagnosisPanel = ScrollPanel();
    private readonly Panel _partsPanel = ScrollPanel();
    private readonly Panel _historyPanel = ScrollPanel();
    private readonly TextField _issue = new(Strings.ReportedIssue, null, RepairOrder.MaxReportedIssueLength, false, true);
    private readonly TextField _diagnosis = new(Strings.Diagnosis, null, RepairOrder.MaxDiagnosisLength, multiline: true);
    private readonly TextField _estimate = TextField.Number(Strings.EstimatedCost, null);
    private readonly Button _save = Buttons.Default(Strings.SaveDiagnosis, Theme.Sizes.ButtonAction);
    private readonly DataGridView _parts = Grids.Create();
    private readonly Label _noParts = Caption(Strings.NoPartsUsed);
    private readonly Button _addPart = Buttons.Default(Strings.AddPart, Theme.Sizes.ButtonCompact);
    private readonly Button _returnPart = Buttons.Default(Strings.ReturnPart, Theme.Sizes.ButtonCompact);
    private readonly TextField _labor = TextField.Number(Strings.LaborCost, null);
    private readonly Button _saveLabor = Buttons.Default(Strings.SaveLabor, Theme.Sizes.ButtonAction);
    private readonly Label[] _summary = [Caption(""), Caption(""), Caption(""), Caption("")];
    private readonly DataGridView _history = Grids.Create();
    private readonly DataGridView _approvals = Grids.Create();
    private readonly Label _empty = Caption(Strings.NoApprovals);
    private RepairDetail? _detail;
    private InvoicePreview? _invoicePreview;
    private InvoiceDetail? _invoice;
    private RepairStatus? _shownStatus;
    private RepairTab _view = RepairTab.Diagnosis;
    private bool _busy;
    private bool _reading;

    public RepairPage(MainForm shell, RepairService repairs, TechnicianService technicians, DeviceService devices,
        InventoryService inventory, BillingService billing, ReportQueries reports, int id, int staff,
        Func<int, string, Task> openCustomer, string previousPage)
    {
        _shell = shell;
        _repairs = repairs;
        _inventory = inventory;
        _billing = billing;
        _reports = reports;
        _id = id;
        _staff = staff;
        _diagnosisTab = Tab(Strings.Diagnosis, RepairTab.Diagnosis);
        _partsTab = Tab(Strings.PartsTab, RepairTab.Parts);
        _billingTabButton = Tab(Strings.BillingTab, RepairTab.Billing);
        _historyTab = Tab(Strings.HistoryTab, RepairTab.History);
        BuildLayout(previousPage);
        _customer.LinkClicked += async (_, _) =>
        {
            if (!await CanLeaveAsync() || _detail is not { } d) return;
            DeviceDetail? device = null;
            var result = await RunAsync(async () => device = await devices.GetAsync(d.DeviceId));
            if (result == ActionOutcome.Stale) await ReloadAsync();
            else if (result == ActionOutcome.Succeeded && device != null) await openCustomer(device.CustomerId, d.CustomerName);
        };
        _billingTab.DiscountChanged += () => { if (_detail != null) UpdatePrimary(_detail); };
        _billingTab.ReapproveRequested += async () => await ReapproveAsync();
        _billingTab.PaymentRequested += async amount => await PayAsync(amount);
        _billingTab.DeliverRequested += async () => await DeliverAsync();
        _billingTab.PrintRequested += async () => await OutputInvoiceAsync(PreviewInvoiceAsync);
        _billingTab.ExportRequested += async () => await OutputInvoiceAsync(document => ReportPreview.SavePdfAsync(_shell, document));
        _diagnosis.Input.TextChanged += (_, _) => UpdateMarker();
        _estimate.Input.TextChanged += (_, _) => UpdateMarker();
        _labor.Input.TextChanged += (_, _) => UpdateMarker();
        _save.Click += async (_, _) => await SaveDiagnosisAsync(send: false);
        _saveLabor.Click += async (_, _) => await SaveLaborAsync();
        _parts.SelectionChanged += (_, _) => UpdateReturnButton();
        _addPart.Click += async (_, _) => await AddPartAsync();
        _returnPart.Click += async (_, _) => await ReturnPartAsync();
        _reopen.Click += async (_, _) =>
        {
            if (_detail is not { } d) return;
            var reason = new TextField(Strings.Reason, null, RepairOrder.MaxReasonLength, multiline: true);
            await ShowActionAsync(new ConfirmDialog(Strings.ReopenReasonTitle, Strings.ReopenConfirm,
                Strings.ReopenRepair, () => _repairs.ReopenAsync(_id, reason.Value, _staff, d.Version), field: reason));
        };
        _change.Click += async (_, _) =>
        {
            if (!await CanLeaveAsync() || _detail is not { } d) return;
            IReadOnlyList<TechnicianListItem> choices = [];
            var outcome = await RunAsync(async () => choices = await technicians.ListAsync(null));
            if (outcome != ActionOutcome.Succeeded) return;
            if (choices.Count == 0)
            {
                ShowError(Strings.NoTechnicians);
                return;
            }
            await ShowActionAsync(new AssignTechnicianDialog(_repairs, d, choices));
        };
        _cancel.Click += async (_, _) =>
        {
            if (!await CanLeaveAsync() || _detail is not { } d) return;
            if (d.Parts.Any(p => p.NetQuantity > 0))
            {
                await ShowActionAsync(new CancelWithReturnsDialog(_repairs, d, _staff), Strings.RepairCancelled);
                return;
            }
            var reason = new TextField(Strings.Reason, null, RepairOrder.MaxReasonLength, multiline: true);
            await ShowActionAsync(new ConfirmDialog(Strings.CancelReasonTitle, Strings.CancelRepairConfirm,
                Strings.CancelRepair, () => _repairs.CancelAsync(_id, reason.Value, _staff, d.Version),
                danger: true, field: reason), Strings.RepairCancelled);
        };
        _revise.Click += async (_, _) =>
        {
            if (_detail is not { } d) return;
            var reason = new TextField(Strings.Reason, null, RepairOrder.MaxReasonLength, multiline: true);
            await ShowActionAsync(new ConfirmDialog(Strings.ReviseEstimate, Strings.ReviseReasonTitle,
                Strings.ReviseEstimate, () => _repairs.ReviseAsync(_id, reason.Value, _staff, d.Version), field: reason));
        };
        _primary.Click += async (_, _) =>
        {
            if (_detail is not { } d) return;
            if (d.Status == RepairStatus.Received)
            {
                await WriteAsync(_primary, () => _repairs.StartDiagnosisAsync(_id, _staff, d.Version));
                return;
            }
            if (d.Status == RepairStatus.Diagnosing)
            {
                await SaveDiagnosisAsync(send: true);
                return;
            }
            if (d.Status == RepairStatus.AwaitingApproval)
            {
                var note = new TextField(Strings.ApprovalNote, null, RepairApproval.MaxNoteLength, required: false);
                var message = string.Format(Strings.ApprovalPrompt, Format.Total(d.EstimatedCost!.Value));
                await ShowActionAsync(new ConfirmDialog(Strings.ApproveEstimate, message, Strings.ApproveEstimate,
                    () => _repairs.ApproveAsync(_id, note.Value, _staff, d.Version), field: note));
                return;
            }
            if (d.Status == RepairStatus.InProgress)
            {
                await CompleteAsync();
                return;
            }
            await BillingActionAsync(d);
        };
        Resize += (_, _) => FitHeader();
        Load += async (_, _) => await ReloadAsync();
    }

    private void BuildLayout(string previousPage)
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        _number.Font = Theme.Type.PageTitle;
        _number.AutoSize = true;
        _number.Dock = DockStyle.None;
        _number.Anchor = AnchorStyles.Right;
        _number.RightToLeft = RightToLeft.No;
        _number.TextAlign = ContentAlignment.MiddleRight;
        _badge.Paint += (_, e) =>
        {
            if (_detail != null) StatusBadge.Repair(_detail.Status).Paint(_badge, e.Graphics, _badge.ClientRectangle);
        };
        _cancel.Width = Theme.Sizes.ButtonCompact;
        _hint.ForeColor = Theme.Colors.Warning;
        _error.Dock = DockStyle.Top;
        var orderTitle = Caption(Strings.RepairOrderHeading);
        orderTitle.AutoSize = true;
        orderTitle.Dock = DockStyle.None;
        orderTitle.Anchor = AnchorStyles.Right;
        orderTitle.Font = Theme.Type.PageTitle;
        var title = ListControls.Row(Theme.Sizes.ControlHeight, orderTitle, _number, _badge, Caption(""));
        var facts = ListControls.Row(Theme.Sizes.NavItem,
            Fact(Strings.Customer, _customer), Fact(Strings.Device, _device),
            Fact(Strings.Technician, _technician), Fact(Strings.ReceivedAt, _received));
        _headerActions = ListControls.Row(Theme.Sizes.ControlHeight, _primary, _revise, _reopen, _cancel, _change, _hint);
        var header = new Card { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        header.Controls.AddRange([_headerActions, facts, title]);
        var gap = new Panel { Dock = DockStyle.Top, Height = Theme.Space.Md };
        var tabs = ListControls.Row(Theme.Sizes.ControlHeight, _diagnosisTab, _partsTab, _billingTabButton, _historyTab, Caption(""));
        tabs.Padding = new Padding(Theme.Space.Lg, 0, Theme.Space.Lg, 0);
        tabs.Paint += (_, e) =>
        {
            using var divider = new Pen(Theme.Colors.Divider);
            var bottom = tabs.ClientSize.Height - 1;
            e.Graphics.DrawLine(divider, 0, bottom, tabs.ClientSize.Width, bottom);
        };

        _issue.Input.ReadOnly = true;
        _diagnosisPanel.Controls.Add(Stack(_issue, _diagnosis, _estimate, _save));
        _history.Columns.AddRange(Grids.Column("status", Strings.RepairStatusColumn, 1.5f),
            Grids.Column("staff", Strings.ByStaff, 1.3f), Grids.Column("date", Strings.ChangedAt),
            Grids.Column("time", Strings.ChangedTime, 0.75f));
        _parts.Columns.AddRange(Grids.Column("name", Strings.PartName, 2f), Grids.Column("sku", Strings.Sku, priority: 1),
            Grids.Number("consumed", Strings.Consumed, priority: 2), Grids.Number("returned", Strings.Returned, priority: 2),
            Grids.Number("net", Strings.NetQuantity), Grids.Number("price", Strings.UnitPrice), Grids.Number("total", Strings.LineTotal));
        _parts.Dock = _noParts.Dock = DockStyle.Top;
        _noParts.Height = Theme.Sizes.ControlHeight;
        var partActions = ListControls.Row(Theme.Sizes.NavItem, _addPart, _returnPart);
        var summary = ListControls.Row(Theme.Sizes.NavItem * 2, _summary);
        _approvals.Columns.AddRange(Grids.Column("date", Strings.ChangedAt, 1.6f),
            Grids.Number("amount", Strings.ApprovedAmount, 1.6f), Grids.Column("note", Strings.Note, 2),
            Grids.Column("staff", Strings.ByStaff));
        _history.Dock = _approvals.Dock = _empty.Dock = DockStyle.Top;
        _approvals.Height = Theme.Sizes.GridHeader + 3 * Theme.Sizes.GridRow + 2;
        _empty.Height = Theme.Sizes.ControlHeight;
        _partsPanel.Controls.Add(Stack(Title(Strings.UsedPartsTitle), partActions, _parts, _noParts, _labor, _saveLabor, summary,
            Title(Strings.ApprovalsTitle), _approvals, _empty));
        _reasons.Padding = Padding.Empty;
        _historyPanel.Controls.Add(Stack(Title(Strings.TrackRepairStatus), _steps, Title(Strings.StatusHistoryTitle), _history, _reasons));
        var tabCard = new Card { Padding = new Padding(Theme.Space.Xs) };
        tabCard.Controls.AddRange([_diagnosisPanel, _partsPanel, _billingTab, _historyPanel, tabs]);
        _content.Controls.AddRange([tabCard, _error, gap, header]);
        var back = Buttons.Default("→  " + string.Format(Strings.BackToPage, previousPage));
        back.AutoSizeMode = AntdUI.TAutoSize.Width;
        back.AccessibleName = string.Format(Strings.BackToPage, previousPage);
        back.Anchor = AnchorStyles.None;
        back.TabStop = true;
        back.Click += async (_, _) => await _shell.BackAsync();
        var navigation = ListControls.Row(Theme.Sizes.PageHeader, back, new Panel { Dock = DockStyle.Fill });
        _content.TabIndex = 1;
        Controls.AddRange([_content, _failure, _loading, navigation]);
    }

    private static Control Fact(string title, Control value)
    {
        var caption = Caption(title);
        caption.Font = Theme.Type.Caption;
        caption.ForeColor = Theme.Colors.TextSecondary;
        value.Font = Theme.Type.Emphasis;
        var fact = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            RowStyles = { new RowStyle(SizeType.Percent, 45), new RowStyle(SizeType.Percent, 55) },
        };
        fact.Controls.Add(caption, 0, 0);
        fact.Controls.Add(value, 0, 1);
        return fact;
    }

    private static Label Caption(string text) => new()
    {
        Text = text, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false, ForeColor = Theme.Colors.TextPrimary,
    };

    private static Label Title(string text) => new()
    {
        Text = text, Dock = DockStyle.Top, Height = Theme.Sizes.ControlHeight,
        Font = Theme.Type.SectionTitle, TextAlign = ContentAlignment.MiddleLeft,
    };

    private static Panel ScrollPanel() => new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Colors.Surface };

    private static TableLayoutPanel Stack(params Control[] controls)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
            Padding = new Padding(Theme.Space.Lg),
        };
        foreach (var control in controls)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(control, 0, table.RowCount++);
        }
        return table;
    }

    private CheckBox Tab(string title, RepairTab view)
    {
        var button = new CheckBox
        {
            Text = title, Font = Theme.Type.Button, UseMnemonic = false, AutoCheck = false, TabStop = true,
            AccessibleRole = AccessibleRole.PageTab,
            AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Bottom, Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(Theme.Space.Sm, 0, Theme.Space.Sm, 0),
            MinimumSize = new Size(TextRenderer.MeasureText(title, Theme.Type.Button).Width + 2 * Theme.Space.Lg, 0),
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.CheckedBackColor = Theme.Colors.Surface;
        button.FlatAppearance.MouseOverBackColor = Theme.Colors.Selected;
        button.Click += async (_, _) => await SwitchTabAsync(view);
        button.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Enter) e.IsInputKey = true;
        };
        button.KeyDown += async (_, e) =>
        {
            if (e.KeyData != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await SwitchTabAsync(view);
        };
        button.Paint += (_, e) =>
        {
            if (!button.Checked) return;
            var height = Theme.Scale(button, 3);
            using var ink = new SolidBrush(Theme.Colors.Primary);
            e.Graphics.FillRectangle(ink, 0, button.ClientSize.Height - height, button.ClientSize.Width, height);
        };
        return button;
    }

    private async Task SwitchTabAsync(RepairTab view)
    {
        if (view == _view) return;
        if (await CanLeaveAsync() && !IsDisposed) SelectTab(view);
    }

    private void SelectTab(RepairTab view)
    {
        _view = view;
        _diagnosisPanel.Visible = view == RepairTab.Diagnosis;
        _partsPanel.Visible = view == RepairTab.Parts;
        _billingTab.Visible = view == RepairTab.Billing;
        _historyPanel.Visible = view == RepairTab.History;
        foreach (var (tab, owner) in new[] { (_diagnosisTab, RepairTab.Diagnosis), (_partsTab, RepairTab.Parts), (_billingTabButton, RepairTab.Billing), (_historyTab, RepairTab.History) })
        {
            tab.Checked = view == owner;
            tab.ForeColor = tab.Checked ? Theme.Colors.Primary : Theme.Colors.TextSecondary;
        }
        if (_detail is { } detail) UpdatePrimary(detail);
    }

    private void FitHeader()
    {
        var inset = Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding);
        Padding = new Padding(inset, 0, inset, Theme.Scale(this, Theme.Space.Sm));
    }

    private void Display(RepairDetail d, InvoicePreview? preview, InvoiceDetail? invoice)
    {
        _detail = d;
        _invoicePreview = preview;
        _invoice = invoice;
        _number.Text = $"#{d.RepairNumber}";
        _badge.AccessibleName = Strings.RepairStatusName(d.Status);
        _badge.Invalidate();
        _customer.Text = d.CustomerName;
        _device.Text = d.DeviceName;
        _technician.Text = d.TechnicianName ?? Strings.NoTechnicianAssigned;
        _received.Text = Format.Date(ReportingCalendar.LocalDate(d.ReceivedAtUtc));
        DisplayHistory(d);
        _approvals.Rows.Clear();
        foreach (var a in d.Approvals)
            _approvals.Rows.Add(Format.Date(a.ApprovedAtUtc.ToLocalTime(), true), Format.Money(a.Amount), a.Note ?? "", a.StaffDisplayName);
        _approvals.Visible = d.Approvals.Count > 0;
        _empty.Visible = d.Approvals.Count == 0;
        _issue.Input.Text = d.ReportedIssue;
        ResetRepairFields();
        var editing = d.Status == RepairStatus.Diagnosing;
        _diagnosis.Input.ReadOnly = _estimate.Input.ReadOnly = !editing;
        _save.Visible = editing;
        _change.Visible = RepairStatusRules.IsActive(d.Status);
        _cancel.Visible = d.Status is RepairStatus.Received or RepairStatus.Diagnosing or RepairStatus.AwaitingApproval
            or RepairStatus.InProgress;
        _revise.Visible = d.Status == RepairStatus.AwaitingApproval;
        _reopen.Visible = d.Status == RepairStatus.Completed && d.InvoicedAtUtc == null;
        DisplayParts(d);
        var needsTechnician = d.Status == RepairStatus.AwaitingApproval && d.TechnicianId == null;
        _hint.Visible = needsTechnician;
        _billingTab.Show(d.Status, preview, invoice);
        UpdatePrimary(d);
        // Pick the tab on first load or a status change only, so a reload keeps the user's choice.
        if (_shownStatus != d.Status)
            SelectTab(RepairTabs.ForStatus(d.Status));
        _shownStatus = d.Status;
        FitHeader();
    }

    private void DisplayHistory(RepairDetail detail)
    {
        _steps.Display(RepairProgress.States(detail.Status, detail.History));
        _history.Rows.Clear();
        while (_reasons.Controls.Count > 0) _reasons.Controls[0].Dispose();
        _reasons.RowStyles.Clear();
        _reasons.RowCount = 0;

        // The query orders by timestamp and history ID ascending. Reversing also puts the latest write first on ties.
        var hasCancellationReason = false;
        foreach (var entry in detail.History.Reverse())
        {
            var local = ReportingCalendar.ToLocal(entry.ChangedAtUtc);
            _history.Rows.Add(StatusBadge.Repair(entry.ToStatus), entry.StaffDisplayName, Format.Date(local), Format.Time(local));

            if (string.IsNullOrWhiteSpace(entry.Note)) continue;
            var title = (entry.FromStatus, entry.ToStatus) switch
            {
                (_, RepairStatus.Cancelled) => Strings.CancelledReason,
                (RepairStatus.AwaitingApproval, RepairStatus.Diagnosing) => Strings.ReviseReasonTitle,
                (RepairStatus.Completed, RepairStatus.InProgress) => Strings.ReopenReasonTitle,
                _ => null,
            };
            if (title == null) continue;
            AddHistoryReason(title, entry.Note);
            hasCancellationReason |= entry.ToStatus == RepairStatus.Cancelled;
        }
        if (!hasCancellationReason && !string.IsNullOrWhiteSpace(detail.CancellationReason))
            AddHistoryReason(Strings.CancelledReason, detail.CancellationReason);

        _reasons.Visible = _reasons.Controls.Count > 0;
        _history.Height = Theme.Scale(this, Theme.Sizes.GridHeader + Math.Min(detail.History.Count, 6) * Theme.Sizes.GridRow + 2);
        _history.ClearSelection();
    }

    private void AddHistoryReason(string title, string reason)
    {
        _reasons.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _reasons.Controls.Add(new Label
        {
            AutoSize = true, Dock = DockStyle.Top, UseMnemonic = false,
            Text = $"{title}\n{reason}", ForeColor = Theme.Colors.TextPrimary,
            BackColor = Theme.Colors.TableHeader, Padding = new Padding(Theme.Scale(this, Theme.Space.Md)),
        }, 0, _reasons.RowCount++);
    }

    private void UpdatePrimary(RepairDetail d)
    {
        var needsTechnician = d.Status == RepairStatus.AwaitingApproval && d.TechnicianId == null;
        _primary.Enabled = !needsTechnician;
        var billing = BillingFlow.Next(d.Status, _invoice);
        _primary.Text = d.Status switch
        {
            RepairStatus.Received => Strings.StartDiagnosis,
            RepairStatus.Diagnosing => Strings.SendForApproval,
            RepairStatus.AwaitingApproval => Strings.ApproveEstimate,
            RepairStatus.InProgress => Strings.CompleteRepair,
            _ => billing switch
            {
                BillingAction.CreateInvoice => Strings.CreateInvoice,
                BillingAction.RecordPayment => Strings.RecordPayment,
                _ => Strings.DeliverDevice,
            },
        };
        if (billing == BillingAction.CreateInvoice)
            _primary.Enabled = _billingTab.Discount != null && !_billingTab.NeedsReapproval;
        _primary.Visible = RepairStatusRules.IsActive(d.Status) &&
            (_view != RepairTab.Billing || billing is not (BillingAction.RecordPayment or BillingAction.Deliver));
        _headerActions.Visible = RepairStatusRules.IsActive(d.Status);
    }

    private async Task BillingActionAsync(RepairDetail d)
    {
        switch (BillingFlow.Next(d.Status, _invoice))
        {
            case BillingAction.CreateInvoice: await CreateInvoiceAsync(); break;
            case BillingAction.RecordPayment:
                SelectTab(RepairTab.Billing);
                _billingTab.FocusPayment();
                break;
            case BillingAction.Deliver:
                SelectTab(RepairTab.Billing);
                await DeliverAsync();
                break;
        }
    }

    private async Task CreateInvoiceAsync()
    {
        if (_invoicePreview is not { } preview || _billingTab.Discount is not { } discount || _billingTab.NeedsReapproval) return;
        SelectTab(RepairTab.Billing);
        await ShowActionAsync(new ConfirmDialog(Strings.CreateInvoice, Strings.CreateInvoiceConfirm, Strings.CreateInvoice,
            () => _billing.CreateInvoiceAsync(_id, discount, preview.RepairVersion)), Strings.InvoiceCreated);
    }

    private async Task ReapproveAsync()
    {
        if (_detail is not { } d || _invoicePreview is not { } preview || _billingTab.Discount is not { } discount) return;
        await ShowActionAsync(new ReapprovalDialog(_repairs, _id, preview.TotalAfter(discount), _staff, d.Version),
            Strings.ReapprovalRecorded);
    }

    private async Task PayAsync(decimal amount)
    {
        if (_busy || _detail?.Status != RepairStatus.Completed || _invoice is not { Outstanding: > 0 } invoice) return;
        var outcome = await RunAsync(() => _billing.RecordPaymentAsync(invoice.Id, amount, _staff, invoice.Version),
            ex =>
            {
                if (ex.Code != BusinessRuleCode.PaymentExceedsOutstanding) return false;
                _billingTab.ShowPaymentError(ex.Message);
                return true;
            });
        if (outcome == ActionOutcome.Succeeded)
        {
            _billingTab.ResetPaymentDraft();
            _shell.ShowSuccess(Strings.PaymentRecorded);
        }
        if (outcome != ActionOutcome.Rejected) await ReloadAsync();
    }

    private async Task DeliverAsync()
    {
        if (_invoicePreview is not { } preview || _invoice is not { Outstanding: 0 }) return;
        await ShowActionAsync(new ConfirmDialog(Strings.DeliverDevice, Strings.DeliverConfirm, Strings.DeliverDevice,
            () => _billing.DeliverAsync(_id, _staff, preview.RepairVersion)), Strings.DeviceDelivered);
    }

    private string EstimateText => _detail?.EstimatedCost is not decimal amount ? "" :
        _detail.Status == RepairStatus.Diagnosing ? Format.Input(amount) : Format.Money(amount);

    private string LaborText => _detail == null ? "" : Format.Input(_detail.LaborCost);

    private bool DiagnosisDirty => _detail?.Status == RepairStatus.Diagnosing &&
        (_diagnosis.Value != (_detail.Diagnosis ?? "") || _estimate.Value != EstimateText);

    private bool LaborDirty => _detail?.Status == RepairStatus.InProgress &&
        !(Format.TryParseMoney(_labor.Value, out var labor) && labor == _detail.LaborCost);

    protected override bool HasUnsavedChanges => DiagnosisDirty || LaborDirty || _billingTab.HasPaymentDraft;

    private void UpdateMarker()
    {
        _diagnosisTab.Text = DiagnosisDirty ? $"{Strings.Diagnosis} · {Strings.Unsaved}" : Strings.Diagnosis;
        _partsTab.Text = LaborDirty ? $"{Strings.PartsTab} · {Strings.Unsaved}" : Strings.PartsTab;
    }

    protected override void DiscardChanges()
    {
        ResetRepairFields();
        _billingTab.ResetPaymentDraft();
    }

    private void ResetRepairFields()
    {
        _diagnosis.Input.Text = _detail?.Diagnosis;
        _estimate.Input.Text = EstimateText;
        _labor.Input.Text = LaborText;
        _diagnosis.SetError(null);
        _estimate.SetError(null);
        _labor.SetError(null);
        UpdateMarker();
    }

    // A payment is recorded only by its own button, never by the leave prompt.
    protected override bool CanSaveChanges => !_billingTab.HasPaymentDraft;

    protected override Task<bool> SaveChangesAsync() => _detail?.Status == RepairStatus.InProgress
        ? SaveLaborAsync() : SaveDiagnosisAsync(send: false);

    private async Task<bool> SaveLaborAsync()
    {
        if (_detail is not { Status: RepairStatus.InProgress } d) return false;
        SelectTab(RepairTab.Parts);
        if (!_labor.ValidateMoney(out var amount))
        {
            _labor.Input.Focus();
            return false;
        }
        return await WriteAsync(_saveLabor, () => _repairs.SetLaborCostAsync(_id, amount, d.Version));
    }

    // Completion carries the on-screen Labor Cost and the shown version in one atomic write.
    private async Task CompleteAsync()
    {
        if (_detail is not { Status: RepairStatus.InProgress } d) return;
        SelectTab(RepairTab.Parts);
        if (!_labor.ValidateMoney(out var amount))
        {
            _labor.Input.Focus();
            return;
        }
        await WriteAsync(_primary, () => _repairs.CompleteAsync(_id, amount, _staff, d.Version));
    }

    private void DisplayParts(RepairDetail d)
    {
        _parts.Rows.Clear();
        foreach (var p in d.Parts)
            _parts.Rows.Add(p.Name, p.Sku, p.QuantityConsumed, p.QuantityReturned, p.NetQuantity,
                Format.Money(p.UnitSellingPrice), Format.Money(p.LineTotal));
        _parts.ClearSelection();
        _parts.Visible = d.Parts.Count > 0;
        _noParts.Visible = d.Parts.Count == 0;
        _parts.Height = Theme.Scale(this, Theme.Sizes.GridHeader + Math.Clamp(d.Parts.Count, 1, 8) * Theme.Sizes.GridRow + 2);
        var working = d.Status == RepairStatus.InProgress;
        _addPart.Visible = _returnPart.Visible = _saveLabor.Visible = working;
        _labor.Input.ReadOnly = !working;
        _summary[0].Text = $"{Strings.PartsTotal}\n{Format.Total(d.PartsTotal)}";
        _summary[1].Text = $"{Strings.LaborSummary}\n{Format.Total(d.LaborCost)}";
        _summary[2].Text = $"{Strings.PreDiscountTotal}\n{Format.Total(d.ActualCost)}";
        _summary[3].Text = $"{Strings.LatestApproved}\n{(d.LatestApprovedAmount is { } latest ? Format.Total(latest) : "-")}";
        UpdateReturnButton();
    }

    private RepairPartItem? SelectedPart() =>
        _detail is { } d && _parts.SelectedRows.Count == 1 && _parts.SelectedRows[0].Index is var i && i >= 0 && i < d.Parts.Count
            && d.Parts[i] is { NetQuantity: > 0 } part ? part : null;

    private void UpdateReturnButton() => _returnPart.Enabled = SelectedPart() != null;

    private async Task AddPartAsync()
    {
        if (!await CanLeaveAsync() || _detail is not { } d) return;
        IReadOnlyList<SparePartListItem> stock = [];
        var outcome = await RunAsync(async () => stock = await _inventory.ListAsync(null, false));
        if (outcome != ActionOutcome.Succeeded) return;
        var available = stock.Where(p => p.Quantity > 0).ToList();
        if (available.Count == 0)
        {
            ShowError(Strings.NoPartsInStock);
            return;
        }
        await ShowActionAsync(new AddPartDialog(_repairs, d, _staff, available));
    }

    private async Task ReturnPartAsync()
    {
        if (!await CanLeaveAsync() || _detail is not { } d || SelectedPart() is not { } part) return;
        await ShowActionAsync(new ReturnPartDialog(_repairs, d, part, _staff));
    }

    private async Task<bool> SaveDiagnosisAsync(bool send)
    {
        if (_detail is not { Status: RepairStatus.Diagnosing } d) return false;
        SelectTab(RepairTab.Diagnosis);
        var validDiagnosis = _diagnosis.ValidateRequired();
        var validEstimate = _estimate.ValidateMoney(out var amount);
        if (!validDiagnosis || !validEstimate)
        {
            var field = validDiagnosis ? _estimate : _diagnosis;
            field.Input.Focus();
            _diagnosisPanel.ScrollControlIntoView(field);
            return false;
        }
        return await WriteAsync(send ? _primary : _save, () => send
            ? _repairs.SendForApprovalAsync(_id, _diagnosis.Value, amount, _staff, d.Version)
            : _repairs.RecordDiagnosisAsync(_id, _diagnosis.Value, amount, d.Version));
    }

    private async Task<bool> WriteAsync(Button button, Func<Task> write)
    {
        button.Loading = true;
        var outcome = await RunAsync(write);
        button.Loading = false;
        if (outcome != ActionOutcome.Rejected) await ReloadAsync(keepTypedInput: outcome == ActionOutcome.Stale);
        return outcome == ActionOutcome.Succeeded && !IsDisposed;
    }

    public override bool HandleShortcut(Keys keys)
    {
        if (keys != Keys.F5) return base.HandleShortcut(keys);
        _ = RefreshAsync();
        return true;
    }

    private async Task RefreshAsync()
    {
        if (!_reading && !_busy && (!(DiagnosisDirty || LaborDirty) || await CanLeaveAsync()) && !IsDisposed)
            await ReloadAsync();
    }

    public override bool IsWriting => _busy;
    public override void OnReturned() => _ = ReloadAsync();

    private async Task ShowActionAsync(AppDialog dialog, string? success = null)
    {
        using (dialog)
        {
            var result = dialog.ShowDialog(_shell);
            if (result == DialogResult.OK && success != null) _shell.ShowSuccess(success);
            if (result is DialogResult.OK or DialogResult.Retry) await ReloadAsync();
        }
    }

    private void ShowError(string message)
    {
        _error.Display(message);
    }

    private async Task OutputInvoiceAsync(Func<ReportDocument, Task> output)
    {
        if (_busy || _reading || _invoice is null) return;

        await RunAsync(async () =>
        {
            var invoice = await _reports.RepairInvoiceAsync(_id);
            if (IsDisposed) return;

            if (invoice is null)
                ShowError(Strings.ReportNoInvoice);
            else
                await output(RepairInvoiceLayout.Create(invoice));
        });
    }

    private async Task PreviewInvoiceAsync(ReportDocument document)
    {
        using var preview = new ReportPreview(document);
        await preview.PrepareAsync();
        if (!IsDisposed && preview.ShowDialog(_shell) == DialogResult.Abort)
            ShowError(Strings.ReportPreviewFailed);
    }

    private async Task<ActionOutcome> RunAsync(Func<Task> action, Func<BusinessRuleException, bool>? fieldError = null)
    {
        _busy = true;
        _content.Enabled = false;
        _error.Hide();
        try
        {
            return await Dialogs.RunAsync(this, action, ShowError, fieldError);
        }
        finally
        {
            _busy = false;
            _content.Enabled = true;
        }
    }

    private async Task ReloadAsync(bool keepTypedInput = false)
    {
        // After a conflict the record is refreshed but unsaved typing is carried over so the user can retry the save.
        var typedDiagnosis = keepTypedInput && DiagnosisDirty ? (_diagnosis.Input.Text, _estimate.Input.Text) : ((string, string)?)null;
        var typedLabor = keepTypedInput && LaborDirty ? _labor.Input.Text : null;
        _reading = true;
        _detail = null;
        _failure.Hide();
        _loading.Begin();
        RepairDetail? detail = null;
        InvoicePreview? preview = null;
        InvoiceDetail? invoice = null;
        var error = Strings.DatabaseError;
        _content.Enabled = false;
        var result = await Dialogs.RunAsync(this, async () =>
        {
            detail = await _repairs.GetAsync(_id);
            if (detail.Status is RepairStatus.Completed or RepairStatus.Delivered)
            {
                preview = await _billing.PreviewAsync(_id);
                invoice = await _billing.GetByRepairAsync(_id);
            }
        }, message => error = message);
        if (IsDisposed) return;
        _reading = false;
        _loading.End();
        _error.Hide();
        _content.Enabled = true;
        if (result != ActionOutcome.Succeeded || detail == null)
        {
            _content.Hide();
            _failure.Display(error, Strings.StartupRetry, async () => await ReloadAsync(keepTypedInput));
            return;
        }
        Display(detail, preview, invoice);
        if (typedDiagnosis is var (text, cost) && detail.Status == RepairStatus.Diagnosing)
        {
            _diagnosis.Input.Text = text;
            _estimate.Input.Text = cost;
        }
        if (typedLabor != null && detail.Status == RepairStatus.InProgress) _labor.Input.Text = typedLabor;
        _content.Show();
    }
}
