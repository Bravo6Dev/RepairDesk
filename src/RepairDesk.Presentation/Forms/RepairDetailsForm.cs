using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// One repair: data, technician, diagnosis and estimate, parts, labor, lifecycle actions, status history and approvals.
/// Every action sends the version it was shown with; a conflict reloads the repair (never a blind retry).
/// </summary>
internal sealed class RepairDetailsForm : AppForm
{
    private readonly RepairService _repairs;
    private readonly TechnicianService _technicians;
    private readonly InventoryService _inventory;
    private readonly BillingService _billing;
    private readonly int _repairId;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly Label _number = new() { AutoSize = true, Font = Theme.Type.PageTitle };
    private readonly Label _status = new() { AutoSize = true };
    private readonly Label _customer = new() { AutoSize = true };
    private readonly Label _device = new() { AutoSize = true };
    private readonly Label _issue = new() { AutoSize = false, Height = 40, AutoEllipsis = true };
    private readonly Label _cancelled = new() { AutoSize = true, ForeColor = Theme.Colors.Error };
    private readonly ComboBox _technician = new() { DropDownStyle = ComboBoxStyle.DropDownList, RightToLeft = RightToLeft.Yes };
    private readonly AntdUI.Button _assign = FormBuilder.ActionButton(Strings.AssignTechnician, width: 130);
    private readonly TextBox _diagnosis = FormBuilder.TextInput(RepairOrder.MaxDiagnosisLength, multiline: true);
    private readonly NumericUpDown _estimate = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly NumericUpDown _approved = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly TextBox _approvalNote = FormBuilder.TextInput(RepairApproval.MaxNoteLength);
    private readonly AntdUI.Button _start = FormBuilder.ActionButton(Strings.StartDiagnosis, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _saveDiagnosis = FormBuilder.ActionButton(Strings.SaveDiagnosis, width: 130);
    private readonly AntdUI.Button _send = FormBuilder.ActionButton(Strings.SendForApproval, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _approve = FormBuilder.ActionButton(Strings.ApproveEstimate, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _revise = FormBuilder.ActionButton(Strings.ReviseEstimate, width: 130);
    private readonly AntdUI.Button _cancelRepair = FormBuilder.ActionButton(Strings.CancelRepair, width: 130);
    private readonly AntdUI.Button _close = FormBuilder.ActionButton(Strings.Close);
    private readonly NumericUpDown _labor = FormBuilder.MoneyInput(999_999_999.999m);
    private readonly AntdUI.Button _saveLabor = FormBuilder.ActionButton(Strings.SaveLabor, width: 130);
    private readonly AntdUI.Button _addPart = FormBuilder.ActionButton(Strings.AddPart, width: 130);
    private readonly AntdUI.Button _returnPart = FormBuilder.ActionButton(Strings.ReturnPart, width: 130);
    private readonly AntdUI.Button _complete = FormBuilder.ActionButton(Strings.CompleteRepair, AntdUI.TTypeMini.Primary, 130);
    private readonly AntdUI.Button _reopen = FormBuilder.ActionButton(Strings.ReopenRepair, width: 130);
    private readonly AntdUI.Button _reapprove = FormBuilder.ActionButton(Strings.Reapprove, width: 130);
    private readonly AntdUI.Button _invoice = FormBuilder.ActionButton(Strings.OpenInvoice, AntdUI.TTypeMini.Primary, 130);
    private readonly DataGridView _parts = FormBuilder.ReadOnlyGrid();
    private readonly Label _summary = new() { AutoSize = false, Height = 24, RightToLeft = RightToLeft.Yes };
    private readonly Label _warning = new() { AutoSize = false, Height = 40, ForeColor = Theme.Colors.Error, RightToLeft = RightToLeft.Yes };
    private readonly DataGridView _history = FormBuilder.ReadOnlyGrid();
    private readonly DataGridView _approvals = FormBuilder.ReadOnlyGrid();
    private readonly TableLayoutPanel _approvalRows = FormBuilder.FieldTable();
    private RepairDetail? _detail;
    private bool _busy;

    public RepairDetailsForm(RepairService repairs, TechnicianService technicians, InventoryService inventory, BillingService billing, int repairId, int staffAccountId)
    {
        _repairs = repairs;
        _technicians = technicians;
        _inventory = inventory;
        _billing = billing;
        _repairId = repairId;
        _staffAccountId = staffAccountId;

        Text = Strings.RepairDetailsTitle;
        ClientSize = new Size(900, 940);
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var info = FormBuilder.FieldTable();
        FormBuilder.AddRow(info, Strings.RepairNumber, _number);
        FormBuilder.AddRow(info, Strings.Status, _status);
        FormBuilder.AddRow(info, Strings.Customer, _customer);
        FormBuilder.AddRow(info, Strings.Device, _device);
        FormBuilder.AddRow(info, Strings.ReportedIssue, _issue);
        var technicianRow = new TableLayoutPanel
        {
            ColumnCount = 2, Height = 40, RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 140) },
        };
        technicianRow.Controls.Add(_technician, 0, 0);
        technicianRow.Controls.Add(_assign, 1, 0);
        FormBuilder.AddRow(info, Strings.Technician, technicianRow);
        FormBuilder.AddRow(info, Strings.Diagnosis, _diagnosis);
        FormBuilder.AddRow(info, Strings.EstimatedCost, _estimate);
        var laborRow = new TableLayoutPanel
        {
            ColumnCount = 2, Height = 40, RightToLeft = RightToLeft.Yes,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, 140) },
        };
        laborRow.Controls.Add(_labor, 0, 0);
        laborRow.Controls.Add(_saveLabor, 1, 0);
        FormBuilder.AddRow(info, Strings.LaborCost, laborRow);
        FormBuilder.AddRow(info, string.Empty, _summary);
        FormBuilder.AddRow(info, string.Empty, _warning);
        FormBuilder.AddRow(info, string.Empty, _cancelled);

        FormBuilder.AddRow(_approvalRows, Strings.ApprovedAmount, _approved);
        FormBuilder.AddRow(_approvalRows, Strings.ApprovalNote, _approvalNote);

        _history.Columns.AddRange(
            FormBuilder.Column("at", Strings.ChangedAt, 1.3f),
            FormBuilder.Column("from", Strings.FromStatus),
            FormBuilder.Column("to", Strings.ToStatus),
            FormBuilder.Column("note", Strings.Note, 2f),
            FormBuilder.Column("by", Strings.ByStaff));
        _approvals.Columns.AddRange(
            FormBuilder.Column("at", Strings.ChangedAt, 1.3f),
            FormBuilder.Column("amount", Format.MoneyHeader(Strings.Amount)),
            FormBuilder.Column("note", Strings.Note, 2f),
            FormBuilder.Column("by", Strings.ByStaff));
        _parts.Columns.AddRange(
            FormBuilder.Column("name", Strings.PartName, 2f),
            FormBuilder.Column("sku", Strings.Sku),
            FormBuilder.Column("consumed", Strings.Consumed),
            FormBuilder.Column("returned", Strings.Returned),
            FormBuilder.Column("net", Strings.NetQuantity),
            FormBuilder.Column("price", Strings.UnitPrice),
            FormBuilder.Column("total", Strings.LineTotal));
        _parts.Height = 110;
        _parts.Dock = DockStyle.Top;
        _history.Height = 130;
        _history.Dock = DockStyle.Top;
        _approvals.Height = 90;
        _approvals.Dock = DockStyle.Top;

        var actions = FormBuilder.ButtonBar();
        actions.Controls.AddRange([_start, _saveDiagnosis, _send, _approve, _revise, _addPart, _returnPart, _complete, _reopen, _reapprove, _invoice, _cancelRepair, _close]);

        var lower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Theme.Space.Md) };
        lower.Controls.Add(_approvals);
        lower.Controls.Add(new Label { Text = Strings.ApprovalsTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });
        lower.Controls.Add(_history);
        lower.Controls.Add(new Label { Text = Strings.StatusHistoryTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });
        lower.Controls.Add(_parts);
        lower.Controls.Add(new Label { Text = Strings.UsedPartsTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });

        Controls.Add(lower);
        Controls.Add(actions);
        Controls.Add(_approvalRows);
        Controls.Add(info);

        CancelButton = _close;
        _close.Click += (_, _) => Close();
        _assign.Click += async (_, _) => await RunAsync(d => _repairs.AssignTechnicianAsync(d.Id, ((TechnicianListItem)_technician.SelectedItem!).Id, d.Version, _cts.Token));
        _start.Click += async (_, _) => await RunAsync(d => _repairs.StartDiagnosisAsync(d.Id, _staffAccountId, d.Version, _cts.Token));
        _saveDiagnosis.Click += async (_, _) => await RunAsync(d => _repairs.RecordDiagnosisAsync(d.Id, _diagnosis.Text, _estimate.Value, d.Version, _cts.Token));
        _send.Click += async (_, _) => await SendAsync();
        _approve.Click += async (_, _) => await RunAsync(d => _repairs.ApproveAsync(d.Id, _approved.Value, _approvalNote.Text, _staffAccountId, d.Version, _cts.Token));
        _revise.Click += async (_, _) => await WithReasonAsync(Strings.ReviseReasonTitle, (d, reason) => _repairs.ReviseAsync(d.Id, reason, _staffAccountId, d.Version, _cts.Token));
        _cancelRepair.Click += async (_, _) => await CancelAsync();
        _saveLabor.Click += async (_, _) => await RunAsync(d => _repairs.SetLaborCostAsync(d.Id, _labor.Value, d.Version, _cts.Token));
        _addPart.Click += async (_, _) => await PartDialogAsync(returning: null);
        _returnPart.Click += async (_, _) => await ReturnSelectedAsync();
        _parts.SelectionChanged += (_, _) => UpdateButtons();
        _complete.Click += async (_, _) => await CompleteAsync();
        _reopen.Click += async (_, _) => await WithReasonAsync(Strings.ReopenReasonTitle, (d, reason) => _repairs.ReopenAsync(d.Id, reason, _staffAccountId, d.Version, _cts.Token), Strings.ReopenConfirm);
        _reapprove.Click += async (_, _) => await ReapproveAsync();
        _invoice.Click += async (_, _) => await OpenInvoiceAsync();
        UpdateButtons();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadAsync();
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

    private async Task LoadAsync()
    {
        RepairDetail? detail = null;
        IReadOnlyList<TechnicianListItem>? technicians = null;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            detail = await _repairs.GetAsync(_repairId, _cts.Token);
            technicians = await _technicians.ListAsync(null, _cts.Token);
        });
        if (IsDisposed)
        {
            return;
        }

        if (outcome != ActionOutcome.Succeeded || detail is null || technicians is null)
        {
            DialogResult = DialogResult.Retry; // repair vanished or database failed: let the list reload
            return;
        }

        _detail = detail;
        _number.Text = detail.RepairNumber;
        _status.Text = Strings.RepairStatusName(detail.Status);
        _customer.Text = detail.CustomerName;
        _device.Text = detail.DeviceName;
        _issue.Text = detail.ReportedIssue;
        _cancelled.Text = detail.CancellationReason is null ? string.Empty : Strings.CancelledReason + detail.CancellationReason;

        _technician.DisplayMember = nameof(TechnicianListItem.FullName);
        _technician.DataSource = technicians.ToList();
        _technician.SelectedItem = technicians.FirstOrDefault(t => t.Id == detail.TechnicianId);
        if (detail.TechnicianId is null)
        {
            _technician.SelectedIndex = -1;
        }

        _diagnosis.Text = detail.Diagnosis ?? string.Empty;
        _estimate.Value = detail.EstimatedCost ?? 0m;
        _approved.Value = detail.EstimatedCost ?? 0m;
        _approvalNote.Text = string.Empty;
        _labor.Value = detail.LaborCost;
        _summary.Text =
            $"{Strings.PartsTotal}: {Format.Total(detail.PartsTotal)}   {Strings.ActualCost}: {Format.Total(detail.ActualCost)}   " +
            $"{Strings.LatestApproved}: {(detail.LatestApprovedAmount is { } latest ? Format.Total(latest) : "-")}" +
            (detail.CompletedAtUtc is { } completed ? $"   {Strings.CompletedAtLabel}{Format.Date(completed.ToLocalTime(), includeTime: true)}" : string.Empty) +
            (detail.DeliveredAtUtc is { } delivered ? $"   {Strings.DeliveredAtLabel}{Format.Date(delivered.ToLocalTime(), includeTime: true)}" : string.Empty);
        _warning.Text = detail.RequiresReapproval && detail.Status is RepairStatus.InProgress or RepairStatus.Completed
            ? Strings.ReapprovalNeeded
            : string.Empty;

        _parts.Rows.Clear();
        foreach (var part in detail.Parts)
        {
            _parts.Rows.Add(part.Name, part.Sku, part.QuantityConsumed, part.QuantityReturned, part.NetQuantity,
                Format.Money(part.UnitSellingPrice), Format.Money(part.LineTotal));
        }

        _parts.ClearSelection();

        _history.Rows.Clear();
        foreach (var h in detail.History)
        {
            _history.Rows.Add(
                Format.Date(h.ChangedAtUtc.ToLocalTime(), includeTime: true),
                h.FromStatus is { } from ? Strings.RepairStatusName(from) : "-",
                Strings.RepairStatusName(h.ToStatus), h.Note ?? string.Empty, h.StaffUsername);
        }

        _approvals.Rows.Clear();
        foreach (var a in detail.Approvals)
        {
            _approvals.Rows.Add(Format.Date(a.ApprovedAtUtc.ToLocalTime(), includeTime: true), Format.Money(a.Amount), a.Note ?? string.Empty, a.StaffUsername);
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var status = _detail?.Status;
        var idle = !_busy && _detail is not null;
        var active = status is RepairStatus.Received or RepairStatus.Diagnosing or RepairStatus.AwaitingApproval or RepairStatus.InProgress;
        _assign.Enabled = idle && active && _technician.SelectedItem is not null;
        _start.Visible = status == RepairStatus.Received;
        _saveDiagnosis.Visible = status == RepairStatus.Diagnosing;
        _send.Visible = status == RepairStatus.Diagnosing;
        _approve.Visible = status == RepairStatus.AwaitingApproval;
        _revise.Visible = status == RepairStatus.AwaitingApproval;
        _approvalRows.Visible = status == RepairStatus.AwaitingApproval;
        _cancelRepair.Visible = active;
        _diagnosis.ReadOnly = status != RepairStatus.Diagnosing;
        _estimate.Enabled = status == RepairStatus.Diagnosing;
        var invoiced = _detail?.InvoicedAtUtc is not null;
        var working = status == RepairStatus.InProgress;
        _labor.Enabled = idle && working;
        _saveLabor.Visible = working;
        _addPart.Visible = working;
        _returnPart.Visible = working;
        _complete.Visible = working;
        _reopen.Visible = status == RepairStatus.Completed && !invoiced;
        _reapprove.Visible = status is RepairStatus.InProgress or RepairStatus.Completed && !invoiced;
        _invoice.Visible = status == RepairStatus.Completed || (status == RepairStatus.Delivered && invoiced);
        foreach (var button in new[] { _start, _saveDiagnosis, _send, _approve, _revise, _cancelRepair, _saveLabor, _addPart, _complete, _reopen, _reapprove, _invoice })
        {
            button.Enabled = idle;
        }

        _returnPart.Enabled = idle && SelectedPart() is not null;
    }

    /// <summary>Runs one lifecycle action with the loaded version, then reloads whatever the outcome was.</summary>
    private async Task RunAsync(Func<RepairDetail, Task> action)
    {
        if (_busy || _detail is not { } detail)
        {
            return;
        }

        SetBusy(true);
        await Dialogs.RunAsync(this, () => action(detail));
        if (IsDisposed)
        {
            return;
        }

        SetBusy(false);
        await LoadAsync(); // success, refusal and conflict alike: show the current truth
    }

    private async Task SendAsync()
    {
        // Save the on-screen diagnosis first so what is sent is what the user sees.
        await RunAsync(async d =>
        {
            await _repairs.RecordDiagnosisAsync(d.Id, _diagnosis.Text, _estimate.Value, d.Version, _cts.Token);
            var fresh = await _repairs.GetAsync(d.Id, _cts.Token);
            await _repairs.SendForApprovalAsync(d.Id, _staffAccountId, fresh.Version, _cts.Token);
        });
    }

    private RepairPartItem? SelectedPart() =>
        _detail is { } detail && _parts.SelectedRows.Count == 1 && _parts.SelectedRows[0].Index is var i && i >= 0 && i < detail.Parts.Count
            ? detail.Parts[i] is { NetQuantity: > 0 } part ? part : null
            : null;

    private async Task ReturnSelectedAsync()
    {
        if (SelectedPart() is { } part)
        {
            await PartDialogAsync(part);
        }
    }

    /// <summary>Consume (<paramref name="returning"/> null) or return a part; reloads when the dialog changed or staled the data.</summary>
    private async Task PartDialogAsync(RepairPartItem? returning)
    {
        if (_busy || _detail is not { } detail)
        {
            return;
        }

        IReadOnlyList<SparePartListItem> stock = [];
        if (returning is null)
        {
            var outcome = await Dialogs.RunAsync(this, async () => stock = await _inventory.ListAsync(null, false, _cts.Token));
            if (IsDisposed || outcome != ActionOutcome.Succeeded)
            {
                return;
            }

            if (!stock.Any(p => p.Quantity > 0))
            {
                Dialogs.Info(this, Strings.NoPartsInStock);
                return;
            }
        }

        using var form = new PartQuantityForm(_repairs, detail, _staffAccountId, stock, returning);
        if (form.ShowDialog(this) != DialogResult.Cancel && !IsDisposed)
        {
            await LoadAsync();
        }
    }

    private async Task CompleteAsync()
    {
        // Save the on-screen labor first so the completed repair carries what the user sees.
        await RunAsync(async d =>
        {
            var version = d.Version;
            if (_labor.Value != d.LaborCost)
            {
                await _repairs.SetLaborCostAsync(d.Id, _labor.Value, version, _cts.Token);
                version = (await _repairs.GetAsync(d.Id, _cts.Token)).Version;
            }

            await _repairs.CompleteAsync(d.Id, _staffAccountId, version, _cts.Token);
        });
    }

    private async Task ReapproveAsync()
    {
        if (_busy || _detail is not { } detail)
        {
            return;
        }

        using var form = new ReapprovalForm(detail.ActualCost);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var (amount, note) = (form.Amount, form.Note);
        await RunAsync(d => _repairs.ReapproveAsync(d.Id, amount, note, _staffAccountId, d.Version, _cts.Token));
    }

    /// <summary>Opens the invoice dialog (preview, create, payments, delivery) and reloads whatever it changed.</summary>
    private async Task OpenInvoiceAsync()
    {
        if (_busy || _detail is null)
        {
            return;
        }

        using var form = new InvoiceForm(_billing, _repairId, _staffAccountId);
        form.ShowDialog(this);
        if (!IsDisposed)
        {
            await LoadAsync();
        }
    }

    /// <summary>Cancels; when parts are still consumed, asks how many of each physically go back to stock.</summary>
    private async Task CancelAsync()
    {
        if (_busy || _detail is not { } detail)
        {
            return;
        }

        if (detail.Parts.All(p => p.NetQuantity == 0))
        {
            await WithReasonAsync(Strings.CancelReasonTitle, (d, reason) => _repairs.CancelAsync(d.Id, reason, _staffAccountId, d.Version, _cts.Token), Strings.CancelRepairConfirm);
            return;
        }

        if (!Dialogs.Confirm(this, Strings.CancelRepairConfirm))
        {
            return;
        }

        using var form = new CancelRepairForm(detail.Parts);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var (reason, returns) = (form.Reason, form.Returns);
        await RunAsync(d => _repairs.CancelAsync(d.Id, reason, returns, _staffAccountId, d.Version, _cts.Token));
    }

    private async Task WithReasonAsync(string title, Func<RepairDetail, string, Task> action, string? confirm = null)
    {
        if (_busy || _detail is null)
        {
            return;
        }

        if (confirm is not null && !Dialogs.Confirm(this, confirm))
        {
            return;
        }

        using var form = new ReasonForm(title);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var reason = form.Reason;
        await RunAsync(d => action(d, reason));
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ControlBox = !busy;
        _technician.Enabled = !busy;
        _close.Enabled = !busy;
        UpdateButtons();
    }
}
