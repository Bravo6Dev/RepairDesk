using System.Globalization;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class RepairPage : ShellPage
{
    private readonly MainForm _shell;
    private enum View { Diagnosis, Parts, History }

    private readonly RepairService _repairs;
    private readonly InventoryService _inventory;
    private readonly int _id;
    private readonly int _staff;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly EmptyState _failure = new();
    private readonly Label _loading = Caption(Strings.Loading);
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 300 };
    private readonly Label _number = Caption("");
    private readonly Panel _badge = new() { Width = 132, Dock = DockStyle.None, Height = Theme.Sizes.ControlHeight };
    private readonly LinkLabel _customer = new()
    {
        Dock = DockStyle.Fill, LinkColor = Theme.Colors.Primary, UseMnemonic = false,
        Font = Theme.Type.Emphasis, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
    };
    private readonly Label _device = Caption("");
    private readonly Label _technician = Caption("");
    private readonly Button _change = Buttons.Default(Strings.Change, 76);
    private readonly Button _primary = Buttons.Primary("");
    private readonly Button _revise = Buttons.Default(Strings.ReviseEstimate, 116);
    private readonly Button _reopen = Buttons.Default(Strings.ReopenRepair, 116);
    private readonly Button _cancel = Buttons.DangerText(Strings.CancelRepair);
    private readonly Label _hint = Caption(Strings.AssignFirst);
    private readonly Label _error = Caption("");
    private readonly TableLayoutPanel _steps = ListControls.Row(Theme.Sizes.PageHeader, Strings.RepairSteps.Select(Caption).ToArray());
    private bool _compact;
    private readonly Label _stepSummary = Caption("");
    private readonly TextBox _cancelled = new()
    {
        Dock = DockStyle.Top, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        BorderStyle = BorderStyle.None, BackColor = Theme.Colors.ErrorTint, ForeColor = Theme.Colors.Error,
        Height = Theme.Space.Xxxl,
    };
    private readonly Button _diagnosisTab = Tab(Strings.Diagnosis);
    private readonly Button _partsTab = Tab(Strings.PartsTab);
    private readonly Button _historyTab = Tab(Strings.HistoryTab);
    private readonly Panel _diagnosisPanel = ScrollPanel();
    private readonly Panel _partsPanel = ScrollPanel();
    private readonly Panel _historyPanel = ScrollPanel();
    private readonly TextField _issue = new(Strings.ReportedIssue, null, RepairOrder.MaxReportedIssueLength, false, true);
    private readonly TextField _diagnosis = new(Strings.Diagnosis, null, RepairOrder.MaxDiagnosisLength, multiline: true);
    private readonly TextField _estimate = TextField.Number(Strings.EstimatedCost, null);
    private readonly Button _save = Buttons.Default(Strings.SaveDiagnosis, 144);
    private readonly DataGridView _parts = Grids.Create();
    private readonly Label _noParts = Caption(Strings.NoPartsUsed);
    private readonly Button _addPart = Buttons.Default(Strings.AddPart, 116);
    private readonly Button _returnPart = Buttons.Default(Strings.ReturnPart, 116);
    private readonly TextField _labor = TextField.Number(Strings.LaborCost, null);
    private readonly Button _saveLabor = Buttons.Default(Strings.SaveLabor, 144);
    private readonly Label[] _summary = [Caption(""), Caption(""), Caption(""), Caption("")];
    private readonly DataGridView _history = Grids.Create();
    private readonly DataGridView _approvals = Grids.Create();
    private readonly Label _empty = Caption(Strings.NoApprovals);
    private RepairDetail? _detail;
    private RepairStatus? _shownStatus;
    private View _view = View.Diagnosis;
    private bool _busy;
    private bool _reading;

    public RepairPage(MainForm shell, RepairService repairs, TechnicianService technicians, DeviceService devices,
        InventoryService inventory, int id, int staff, Func<int, string, Task> openCustomer, Action<int> openInvoice)
    {
        _shell = shell;
        _repairs = repairs;
        _inventory = inventory;
        _id = id;
        _staff = staff;
        BuildLayout();
        _customer.LinkClicked += async (_, _) =>
        {
            if (!await CanLeaveAsync() || _detail is not { } d) return;
            DeviceDetail? device = null;
            var result = await RunAsync(async () => device = await devices.GetAsync(d.DeviceId));
            if (result == ActionOutcome.Stale) await ReloadAsync();
            else if (result == ActionOutcome.Succeeded && device != null) await openCustomer(device.CustomerId, d.CustomerName);
        };
        _historyTab.Click += async (_, _) => await SwitchTabAsync(View.History);
        _partsTab.Click += async (_, _) => await SwitchTabAsync(View.Parts);
        _diagnosisTab.Click += async (_, _) => await SwitchTabAsync(View.Diagnosis);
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
            openInvoice(_id);
            await ReloadAsync();
        };
        Resize += (_, _) => FitHeader();
        Load += async (_, _) => await ReloadAsync();
    }

    private void BuildLayout()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        RightToLeft = RightToLeft.Yes;
        _number.Font = Theme.Type.PageTitle;
        _number.RightToLeft = RightToLeft.No;
        _number.TextAlign = ContentAlignment.MiddleRight;
        _badge.Paint += (_, e) =>
        {
            if (_detail != null) StatusBadge.Repair(_detail.Status).Paint(_badge, e.Graphics, _badge.ClientRectangle);
        };
        _cancel.Width = 112;
        _hint.ForeColor = Theme.Colors.Warning;
        _error.ForeColor = Theme.Colors.Error;
        _error.BackColor = Theme.Colors.ErrorTint;
        _error.Dock = DockStyle.Top;
        _error.Height = Theme.Sizes.ControlHeight;
        _error.Hide();
        var actions = ListControls.Row(Theme.Sizes.NavItem, _number, _badge, _cancel, _revise, _reopen, _primary);
        var context = ListControls.Row(Theme.Sizes.NavItem, _customer, _device, _technician, _change);
        var tabs = ListControls.Row(Theme.Sizes.NavItem, _diagnosisTab, _partsTab, _historyTab, _hint);

        _issue.Input.ReadOnly = true;
        _diagnosisPanel.Controls.Add(Stack(_issue, _diagnosis, _estimate, _save));
        _history.Columns.AddRange(Grids.Column("date", Strings.ChangedAt, 1.6f),
            Grids.Column("from", Strings.FromStatus, 1.4f), Grids.Column("to", Strings.ToStatus, 1.4f),
            Grids.Column("note", Strings.Note, 2), Grids.Column("staff", Strings.ByStaff));
        _parts.Columns.AddRange(Grids.Column("name", Strings.PartName, 2f), Grids.Column("sku", Strings.Sku, priority: 1),
            Grids.Number("consumed", Strings.Consumed, priority: 2), Grids.Number("returned", Strings.Returned, priority: 2),
            Grids.Number("net", Strings.NetQuantity), Grids.Number("price", Strings.UnitPrice), Grids.Number("total", Strings.LineTotal));
        _parts.Dock = _noParts.Dock = DockStyle.Top;
        _noParts.Height = Theme.Sizes.ControlHeight;
        var partActions = ListControls.Row(Theme.Sizes.NavItem, _addPart, _returnPart);
        var summary = ListControls.Row(Theme.Sizes.NavItem * 2, _summary);
        _partsPanel.Controls.Add(Stack(Title(Strings.UsedPartsTitle), partActions, _parts, _noParts, _labor, _saveLabor, summary));
        _approvals.Columns.AddRange(Grids.Column("date", Strings.ChangedAt, 1.6f),
            Grids.Number("amount", Strings.ApprovedAmount, 1.6f), Grids.Column("note", Strings.Note, 2),
            Grids.Column("staff", Strings.ByStaff));
        _history.Dock = _approvals.Dock = _empty.Dock = DockStyle.Top;
        _history.Height = _approvals.Height = Theme.Sizes.GridHeader + 3 * Theme.Sizes.GridRow;
        _empty.Height = Theme.Sizes.ControlHeight;
        _historyPanel.Controls.Add(Stack(Title(Strings.StatusHistoryTitle), _history,
            Title(Strings.ApprovalsTitle), _approvals, _empty));
        _stepSummary.Dock = DockStyle.Top;
        _stepSummary.Height = Theme.Sizes.NavItem;
        _content.Controls.AddRange([_diagnosisPanel, _partsPanel, _historyPanel, _error, tabs, _steps, _stepSummary, _cancelled, context, actions]);
        _loading.Visible = false;
        _loading.TextAlign = ContentAlignment.MiddleCenter;
        Controls.AddRange([_content, _failure, _loading]);
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _loading.Show();
            _loading.BringToFront();
        };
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

    private static Button Tab(string title)
    {
        var button = Buttons.Default(title, 164);
        button.Ghost = true;
        button.BorderWidth = 0;
        return button;
    }

    private async Task SwitchTabAsync(View view)
    {
        if (view == _view) return;
        if (await CanLeaveAsync() && !IsDisposed) SelectTab(view);
    }

    private void SelectTab(View view)
    {
        _view = view;
        _diagnosisPanel.Visible = view == View.Diagnosis;
        _partsPanel.Visible = view == View.Parts;
        _historyPanel.Visible = view == View.History;
        foreach (var (tab, owner) in new[] { (_diagnosisTab, View.Diagnosis), (_partsTab, View.Parts), (_historyTab, View.History) })
        {
            tab.BorderWidth = view == owner ? 2 : 0;
            tab.ForeColor = view == owner ? Theme.Colors.Primary : Theme.Colors.TextSecondary;
        }
    }

    private void FitHeader()
    {
        var inset = Theme.Scale(this, Width < Theme.Scale(this, Theme.Sizes.NarrowWidth)
            ? Theme.Sizes.NarrowPagePadding : Theme.Sizes.PagePadding);
        Padding = new Padding(inset, 0, inset, Theme.Scale(this, Theme.Space.Sm));
        _compact = Height < Theme.Scale(this, 560);
        _steps.Height = Theme.Scale(this, Theme.Sizes.PageHeader);
        ShowStepper();
    }

    // Below 560px the six-step row collapses to one line: current step and "n of 6".
    private void ShowStepper()
    {
        var shown = _detail is { Status: not RepairStatus.Cancelled };
        _steps.Visible = shown && !_compact;
        _stepSummary.Visible = shown && _compact;
        if (_stepSummary.Visible) _stepSummary.Height = Theme.Scale(this, Theme.Sizes.NavItem);
        if (_detail is { } d)
            _stepSummary.Text = Strings.StepSummary(Strings.RepairSteps[(int)d.Status], (int)d.Status + 1, Strings.RepairSteps.Length);
    }

    private void Display(RepairDetail d)
    {
        _detail = d;
        _shell.UpdateTitle(this, d.RepairNumber);
        _number.Text = d.RepairNumber;
        _badge.AccessibleName = Strings.RepairStatusName(d.Status);
        _badge.Invalidate();
        _customer.Text = d.CustomerName;
        _device.Text = d.DeviceName;
        _technician.Text = $"{Strings.Technician} · {d.TechnicianName ?? Strings.NoTechnicianAssigned}";
        _cancelled.Visible = d.Status == RepairStatus.Cancelled;
        _cancelled.Text = Strings.CancelledReason + d.CancellationReason;
        for (int i = 0; i < _steps.Controls.Count; i++)
        {
            var step = (Label)_steps.Controls[i];
            step.TextAlign = ContentAlignment.MiddleCenter;
            step.Font = Theme.Type.Emphasis;
            step.BackColor = i == (int)d.Status ? Theme.Colors.Primary :
                i < (int)d.Status ? Theme.Colors.SuccessTint : Theme.Colors.Divider;
            step.ForeColor = i == (int)d.Status ? Theme.Colors.Surface :
                i < (int)d.Status ? Theme.Colors.Success : Theme.Colors.TextSecondary;
        }
        _history.Rows.Clear();
        foreach (var h in d.History)
            _history.Rows.Add(Format.Date(h.ChangedAtUtc.ToLocalTime(), true),
                h.FromStatus is { } from ? StatusBadge.Repair(from) : "", StatusBadge.Repair(h.ToStatus), h.Note ?? "", h.StaffUsername);
        _approvals.Rows.Clear();
        foreach (var a in d.Approvals)
            _approvals.Rows.Add(Format.Date(a.ApprovedAtUtc.ToLocalTime(), true), Format.Money(a.Amount), a.Note ?? "", a.StaffUsername);
        _approvals.Visible = d.Approvals.Count > 0;
        _empty.Visible = d.Approvals.Count == 0;
        _issue.Input.Text = d.ReportedIssue;
        DiscardChanges();
        var editing = d.Status == RepairStatus.Diagnosing;
        _diagnosis.Input.ReadOnly = _estimate.Input.ReadOnly = !editing;
        _save.Visible = editing;
        _change.Visible = d.Status is not (RepairStatus.Cancelled or RepairStatus.Delivered);
        _cancel.Visible = d.Status is RepairStatus.Received or RepairStatus.Diagnosing or RepairStatus.AwaitingApproval
            or RepairStatus.InProgress;
        _revise.Visible = d.Status == RepairStatus.AwaitingApproval;
        _reopen.Visible = d.Status == RepairStatus.Completed && d.InvoicedAtUtc == null;
        DisplayParts(d);
        var needsTechnician = d.Status == RepairStatus.AwaitingApproval && d.TechnicianId == null;
        _hint.Visible = needsTechnician;
        _primary.Enabled = !needsTechnician;
        _primary.Text = d.Status switch
        {
            RepairStatus.Received => Strings.StartDiagnosis,
            RepairStatus.Diagnosing => Strings.SendForApproval,
            RepairStatus.AwaitingApproval => Strings.ApproveEstimate,
            RepairStatus.InProgress => Strings.CompleteRepair,
            _ => Strings.OpenInvoice,
        };
        _primary.Visible = d.Status != RepairStatus.Cancelled;
        // Pick the tab on first load or a status change only, so a reload keeps the user's choice.
        if (_shownStatus != d.Status)
            SelectTab(d.Status switch
            {
                RepairStatus.InProgress or RepairStatus.Completed or RepairStatus.Delivered => View.Parts,
                RepairStatus.Cancelled => View.History,
                _ => View.Diagnosis,
            });
        _shownStatus = d.Status;
        FitHeader();
    }

    private string EstimateText => _detail?.EstimatedCost is not decimal amount ? "" :
        _detail.Status == RepairStatus.Diagnosing ? amount.ToString("F3", CultureInfo.InvariantCulture) : Format.Money(amount);

    private string LaborText => _detail == null ? "" : _detail.LaborCost.ToString("F3", CultureInfo.InvariantCulture);

    private bool DiagnosisDirty => _detail?.Status == RepairStatus.Diagnosing &&
        (_diagnosis.Value != (_detail.Diagnosis ?? "") || _estimate.Value != EstimateText);

    private bool LaborDirty => _detail?.Status == RepairStatus.InProgress &&
        !(decimal.TryParse(_labor.Value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var labor)
            && labor == _detail.LaborCost);

    protected override bool HasUnsavedChanges => DiagnosisDirty || LaborDirty;

    private void UpdateMarker()
    {
        _diagnosisTab.Text = DiagnosisDirty ? $"{Strings.Diagnosis} · {Strings.Unsaved}" : Strings.Diagnosis;
        _partsTab.Text = LaborDirty ? $"{Strings.PartsTab} · {Strings.Unsaved}" : Strings.PartsTab;
    }

    protected override void DiscardChanges()
    {
        _diagnosis.Input.Text = _detail?.Diagnosis;
        _estimate.Input.Text = EstimateText;
        _labor.Input.Text = LaborText;
        _diagnosis.SetError(null);
        _estimate.SetError(null);
        _labor.SetError(null);
        UpdateMarker();
    }

    protected override Task<bool> SaveChangesAsync() => _detail?.Status == RepairStatus.InProgress
        ? SaveLaborAsync() : SaveDiagnosisAsync(send: false);

    private async Task<bool> SaveLaborAsync()
    {
        if (_detail is not { Status: RepairStatus.InProgress } d) return false;
        SelectTab(View.Parts);
        if (!_labor.ValidateMoney(out var amount))
        {
            _labor.Input.Focus();
            return false;
        }
        return await WriteAsync(_saveLabor, () => _repairs.SetLaborCostAsync(_id, amount, d.Version));
    }

    // Completion saves the on-screen Labor Cost first, so the completed repair carries what the user sees.
    private async Task CompleteAsync()
    {
        if (_detail is not { Status: RepairStatus.InProgress } d) return;
        SelectTab(View.Parts);
        if (!_labor.ValidateMoney(out var amount))
        {
            _labor.Input.Focus();
            return;
        }
        var saved = false;
        var done = await WriteAsync(_primary, async () =>
        {
            var version = d.Version;
            if (amount != d.LaborCost)
            {
                await _repairs.SetLaborCostAsync(_id, amount, version);
                saved = true;
                version = (await _repairs.GetAsync(_id)).Version;
            }
            await _repairs.CompleteAsync(_id, _staff, version);
        });
        if (!done && saved && !IsDisposed) await ReloadAsync(); // labor was written; refresh the version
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
        SelectTab(View.Diagnosis);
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
        if (outcome != ActionOutcome.Rejected) await ReloadAsync();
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
        if (!_reading && await CanLeaveAsync() && !IsDisposed) await ReloadAsync();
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
        _error.Text = message;
        _error.Show();
    }

    private async Task<ActionOutcome> RunAsync(Func<Task> action)
    {
        _busy = true;
        _content.Enabled = false;
        _error.Hide();
        try
        {
            return await Dialogs.RunAsync(this, action, ShowError);
        }
        finally
        {
            _busy = false;
            _content.Enabled = true;
        }
    }

    private async Task ReloadAsync()
    {
        _reading = true;
        _detail = null;
        _failure.Hide();
        _delay.Start();
        RepairDetail? detail = null;
        var error = Strings.DatabaseError;
        _content.Enabled = false;
        await Dialogs.RunAsync(this, async () => detail = await _repairs.GetAsync(_id), message => error = message);
        if (IsDisposed) return;
        _reading = false;
        _delay.Stop();
        _loading.Hide();
        _error.Hide();
        _content.Enabled = true;
        if (detail == null)
        {
            _content.Hide();
            _failure.Display(error, Strings.StartupRetry, async () => await ReloadAsync());
            return;
        }
        Display(detail);
        _content.Show();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _delay.Dispose();
        base.Dispose(disposing);
    }
}
