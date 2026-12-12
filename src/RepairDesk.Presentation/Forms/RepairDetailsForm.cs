using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// One repair: data, technician, diagnosis and estimate, lifecycle actions, status history and approvals.
/// Every action sends the version it was shown with; a conflict reloads the repair (never a blind retry).
/// </summary>
internal sealed class RepairDetailsForm : AppForm
{
    private readonly RepairService _repairs;
    private readonly TechnicianService _technicians;
    private readonly int _repairId;
    private readonly int _staffAccountId;
    private readonly CancellationTokenSource _cts = new();
    private readonly Label _number = new() { AutoSize = true, Font = Ui.Heading };
    private readonly Label _status = new() { AutoSize = true };
    private readonly Label _customer = new() { AutoSize = true };
    private readonly Label _device = new() { AutoSize = true };
    private readonly Label _issue = new() { AutoSize = false, Height = 40, AutoEllipsis = true };
    private readonly Label _cancelled = new() { AutoSize = true, ForeColor = Color.Firebrick };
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
    private readonly DataGridView _history = FormBuilder.ReadOnlyGrid();
    private readonly DataGridView _approvals = FormBuilder.ReadOnlyGrid();
    private readonly TableLayoutPanel _approvalRows = FormBuilder.FieldTable();
    private RepairDetail? _detail;
    private bool _busy;

    public RepairDetailsForm(RepairService repairs, TechnicianService technicians, int repairId, int staffAccountId)
    {
        _repairs = repairs;
        _technicians = technicians;
        _repairId = repairId;
        _staffAccountId = staffAccountId;

        Text = Strings.RepairDetailsTitle;
        ClientSize = new Size(860, 760);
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
            FormBuilder.Column("amount", Strings.Amount),
            FormBuilder.Column("note", Strings.Note, 2f),
            FormBuilder.Column("by", Strings.ByStaff));
        _history.Height = 130;
        _history.Dock = DockStyle.Top;
        _approvals.Height = 90;
        _approvals.Dock = DockStyle.Top;

        var actions = FormBuilder.ButtonBar();
        actions.Controls.AddRange([_start, _saveDiagnosis, _send, _approve, _revise, _cancelRepair, _close]);

        var lower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Ui.Gap) };
        lower.Controls.Add(_approvals);
        lower.Controls.Add(new Label { Text = Strings.ApprovalsTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });
        lower.Controls.Add(_history);
        lower.Controls.Add(new Label { Text = Strings.StatusHistoryTitle, Dock = DockStyle.Top, Height = 24, RightToLeft = RightToLeft.Yes });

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
        _cancelRepair.Click += async (_, _) => await WithReasonAsync(Strings.CancelReasonTitle, (d, reason) => _repairs.CancelAsync(d.Id, reason, _staffAccountId, d.Version, _cts.Token), Strings.CancelRepairConfirm);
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

        _history.Rows.Clear();
        foreach (var h in detail.History)
        {
            _history.Rows.Add(
                h.ChangedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                h.FromStatus is { } from ? Strings.RepairStatusName(from) : "-",
                Strings.RepairStatusName(h.ToStatus), h.Note ?? string.Empty, h.StaffUsername);
        }

        _approvals.Rows.Clear();
        foreach (var a in detail.Approvals)
        {
            _approvals.Rows.Add(a.ApprovedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), a.Amount.ToString("0.000"), a.Note ?? string.Empty, a.StaffUsername);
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
        foreach (var button in new[] { _start, _saveDiagnosis, _send, _approve, _revise, _cancelRepair })
        {
            button.Enabled = idle;
        }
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
