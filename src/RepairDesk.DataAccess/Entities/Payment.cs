namespace RepairDesk.DataAccess.Entities;

public class Payment
{
    private Payment()
    {
    }

    public int Id { get; private set; }
    public int InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTime PaidAt { get; private set; }
    public int StaffAccountId { get; private set; }

    internal static Payment Create(decimal amount, int staffAccountId, DateTime paidAtUtc) =>
        new() { Amount = amount, StaffAccountId = staffAccountId, PaidAt = paidAtUtc };
}
