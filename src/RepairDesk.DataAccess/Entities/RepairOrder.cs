namespace RepairDesk.DataAccess.Entities;

public class RepairOrder
{
    public const int MaxReportedIssueLength = 2000;
    public const int MaxDiagnosisLength = 4000;
    public const int MaxReasonLength = 500;

    private readonly List<RepairStatusHistory> _statusHistory = [];
    private readonly List<RepairApproval> _approvals = [];
    private readonly List<RepairPart> _parts = [];

    private RepairOrder()
    {
        ReportedIssue = string.Empty;
        Device = null!;
    }

    public int Id { get; private set; }

    public string RepairNumber { get; private set; } = null!;

    public int DeviceId { get; private set; }

    public int? TechnicianId { get; private set; }
    public Device Device { get; private set; }
    public string ReportedIssue { get; private set; }
    public string? Diagnosis { get; private set; }

    public decimal? EstimatedCost { get; private set; }
    public RepairStatus Status { get; private set; }
    public DateTime ReceivedAt { get; private set; }

    public decimal LaborCost { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public DateTime? InvoicedAt { get; private set; }

    public DateTime? DeliveredAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<RepairStatusHistory> StatusHistory => _statusHistory.AsReadOnly();
    public IReadOnlyCollection<RepairApproval> Approvals => _approvals.AsReadOnly();
    public IReadOnlyCollection<RepairPart> Parts => _parts.AsReadOnly();

    public decimal PartsTotal => _parts.Sum(p => p.LineTotal);

    public decimal ActualCostBeforeDiscount => LaborCost + PartsTotal;

    public static RepairOrder Receive(int deviceId, string reportedIssue, int staffAccountId, DateTime receivedAtUtc)
    {
        RequireUtc(receivedAtUtc, nameof(receivedAtUtc));

        var repair = new RepairOrder
        {
            DeviceId = deviceId,
            ReportedIssue = Field.Required(reportedIssue, MaxReportedIssueLength, nameof(reportedIssue)),
            Status = RepairStatus.Received,
            ReceivedAt = receivedAtUtc,
            UpdatedAt = receivedAtUtc,
        };
        repair._statusHistory.Add(RepairStatusHistory.Create(null, RepairStatus.Received, null, staffAccountId, receivedAtUtc));
        return repair;
    }

    public void AssignTechnician(int technicianId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        if (IsClosed)
        {
            throw InvalidTransition(Status, Status);
        }

        TechnicianId = technicianId;
        UpdatedAt = atUtc;
    }

    public void StartDiagnosis(int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        RequireStatus(RepairStatus.Diagnosing, RepairStatus.Received);

        ChangeStatus(RepairStatus.Diagnosing, null, staffAccountId, atUtc);
    }

    public void RecordDiagnosis(string diagnosis, decimal estimatedCost, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validDiagnosis = Field.Required(diagnosis, MaxDiagnosisLength, nameof(diagnosis));
        var validEstimate = Field.Money(estimatedCost, nameof(estimatedCost));
        RequireStatus(RepairStatus.Diagnosing, RepairStatus.Diagnosing);

        Diagnosis = validDiagnosis;
        EstimatedCost = validEstimate;
        UpdatedAt = atUtc;
    }

    public void SendForApproval(int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        RequireStatus(RepairStatus.AwaitingApproval, RepairStatus.Diagnosing);
        if (string.IsNullOrWhiteSpace(Diagnosis) || EstimatedCost is null)
        {
            throw new RepairRuleException(RepairRule.DiagnosisRequired, "A diagnosis and an estimate are required first.");
        }

        ChangeStatus(RepairStatus.AwaitingApproval, null, staffAccountId, atUtc);
    }

    public void ApproveEstimate(string? note, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validNote = Field.Optional(note, RepairApproval.MaxNoteLength, nameof(note));
        RequireStatus(RepairStatus.InProgress, RepairStatus.AwaitingApproval);
        if (TechnicianId is null)
        {
            throw new RepairRuleException(RepairRule.TechnicianRequired, "A technician must be assigned first.");
        }

        if (EstimatedCost is not { } estimate)
        {
            throw new RepairRuleException(RepairRule.DiagnosisRequired, "An estimate is required before approval.");
        }

        _approvals.Add(RepairApproval.Create(estimate, validNote, staffAccountId, atUtc));
        ChangeStatus(RepairStatus.InProgress, null, staffAccountId, atUtc);
    }

    public void Revise(string reason, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validReason = Field.Required(reason, MaxReasonLength, nameof(reason));
        RequireStatus(RepairStatus.Diagnosing, RepairStatus.AwaitingApproval);

        ChangeStatus(RepairStatus.Diagnosing, validReason, staffAccountId, atUtc);
    }

    public void Cancel(string reason, int staffAccountId, DateTime atUtc) =>
        Cancel(reason, [], staffAccountId, atUtc);

    public void Cancel(string reason, IReadOnlyCollection<PartReturn> returns, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        ArgumentNullException.ThrowIfNull(returns);
        var validReason = Field.Required(reason, MaxReasonLength, nameof(reason));
        if (Status is not (RepairStatus.Received or RepairStatus.Diagnosing or RepairStatus.AwaitingApproval or RepairStatus.InProgress))
        {
            throw InvalidTransition(Status, RepairStatus.Cancelled);
        }

        var lines = new List<(RepairPart Line, PartReturn Return)>();
        foreach (var item in returns)
        {
            if (item.Quantity <= 0 || lines.Any(l => l.Return.Part == item.Part))
            {
                throw new ArgumentException("Each part once, with a positive quantity.", nameof(returns));
            }

            var line = FindLine(item.Part);
            if (item.Quantity > line.Returnable)
            {
                throw new RepairRuleException(RepairRule.ReturnExceedsConsumed, "Cannot return more than was consumed.");
            }

            lines.Add((line, item));
        }

        foreach (var (line, item) in lines)
        {
            ApplyReturn(line, item.Part, item.Quantity, staffAccountId, atUtc);
        }

        CancellationReason = validReason;
        CancelledAt = atUtc;
        ChangeStatus(RepairStatus.Cancelled, validReason, staffAccountId, atUtc);
    }

    public decimal? LatestApprovedAmount =>
        _approvals.AsEnumerable().Reverse().OrderByDescending(a => a.ApprovedAt).ThenByDescending(a => a.Id)
            .Select(a => (decimal?)a.Amount).FirstOrDefault();

    public bool RequiresReapproval => LatestApprovedAmount is { } approved && ActualCostBeforeDiscount > approved;

    public void RecordReapproval(decimal amount, string? note, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validAmount = Field.Money(amount, nameof(amount));
        var validNote = Field.Optional(note, RepairApproval.MaxNoteLength, nameof(note));
        if (Status is not (RepairStatus.InProgress or RepairStatus.Completed))
        {
            throw InvalidTransition(Status, Status);
        }

        RequireUninvoiced();

        _approvals.Add(RepairApproval.Create(validAmount, validNote, staffAccountId, atUtc));
        UpdatedAt = atUtc;
    }

    public void ConsumePart(SparePart part, int quantity, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        ArgumentNullException.ThrowIfNull(part);
        if (quantity <= 0)
        {
            throw new ArgumentException("Must be positive.", nameof(quantity));
        }

        RequireStatus(RepairStatus.InProgress, RepairStatus.InProgress);

        var line = _parts.FirstOrDefault(p => p.SparePart == part);
        var isNew = line is null;
        line ??= RepairPart.Create(part);

        part.Consume(quantity, Id, line, staffAccountId, atUtc);
        line.Consume(quantity);
        if (isNew)
        {
            _parts.Add(line);
        }

        UpdatedAt = atUtc;
    }

    public void ReturnPart(SparePart part, int quantity, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        ArgumentNullException.ThrowIfNull(part);
        if (quantity <= 0)
        {
            throw new ArgumentException("Must be positive.", nameof(quantity));
        }

        RequireStatus(RepairStatus.InProgress, RepairStatus.InProgress);
        var line = FindLine(part);
        if (quantity > line.Returnable)
        {
            throw new RepairRuleException(RepairRule.ReturnExceedsConsumed, "Cannot return more than was consumed.");
        }

        ApplyReturn(line, part, quantity, staffAccountId, atUtc);
        UpdatedAt = atUtc;
    }

    public void SetLaborCost(decimal laborCost, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var valid = Field.Money(laborCost, nameof(laborCost));
        RequireStatus(RepairStatus.InProgress, RepairStatus.InProgress);

        LaborCost = valid;
        UpdatedAt = atUtc;
    }

    public void Complete(int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        RequireStatus(RepairStatus.Completed, RepairStatus.InProgress);

        CompletedAt = atUtc;
        ChangeStatus(RepairStatus.Completed, null, staffAccountId, atUtc);
    }

    public void Reopen(string reason, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validReason = Field.Required(reason, MaxReasonLength, nameof(reason));
        RequireStatus(RepairStatus.InProgress, RepairStatus.Completed);
        RequireUninvoiced();

        CompletedAt = null;
        ChangeStatus(RepairStatus.InProgress, validReason, staffAccountId, atUtc);
    }

    internal void RequireInvoiceable()
    {
        RequireStatus(RepairStatus.Completed, RepairStatus.Completed);
        RequireUninvoiced();
    }

    public void Deliver(Invoice? invoice, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        RequireStatus(RepairStatus.Delivered, RepairStatus.Completed);
        if (invoice is null || InvoicedAt is null || !ReferenceEquals(invoice.RepairOrder, this))
        {
            throw new RepairRuleException(RepairRule.InvoiceRequired, "An invoice is required before delivery.");
        }

        if (invoice.Outstanding != 0)
        {
            throw new RepairRuleException(RepairRule.InvoiceNotPaid, "The invoice must be paid in full before delivery.");
        }

        invoice.Touch(atUtc);
        DeliveredAt = atUtc;
        ChangeStatus(RepairStatus.Delivered, null, staffAccountId, atUtc);
    }

    public void MarkInvoiced(DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        RequireStatus(RepairStatus.Completed, RepairStatus.Completed);
        RequireUninvoiced();

        InvoicedAt = atUtc;
        UpdatedAt = atUtc;
    }

    private RepairPart FindLine(SparePart part) =>
        _parts.FirstOrDefault(p => p.SparePart == part)
        ?? throw new RepairRuleException(RepairRule.PartNotUsed, "This repair did not use that part.");

    private void ApplyReturn(RepairPart line, SparePart part, int quantity, int staffAccountId, DateTime atUtc)
    {
        part.Return(quantity, Id, line, staffAccountId, atUtc);
        line.Return(quantity);
    }

    private void RequireUninvoiced()
    {
        if (InvoicedAt is not null)
        {
            throw new RepairRuleException(RepairRule.AlreadyInvoiced, "The repair is already invoiced.");
        }
    }

    private bool IsClosed => Status is RepairStatus.Delivered or RepairStatus.Cancelled;

    private void RequireStatus(RepairStatus target, RepairStatus required)
    {
        if (Status != required)
        {
            throw InvalidTransition(Status, target);
        }
    }

    private void ChangeStatus(RepairStatus to, string? note, int staffAccountId, DateTime atUtc)
    {
        _statusHistory.Add(RepairStatusHistory.Create(Status, to, note, staffAccountId, atUtc));
        Status = to;
        UpdatedAt = atUtc;
    }

    private static RepairRuleException InvalidTransition(RepairStatus from, RepairStatus to) =>
        new(RepairRule.InvalidTransition, $"Operation to {to} is not allowed while the repair is {from}.");

    private static void RequireUtc(DateTime value, string parameter)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", parameter);
        }
    }
}
