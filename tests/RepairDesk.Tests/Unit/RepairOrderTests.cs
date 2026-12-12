using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class RepairOrderTests
{
    private static readonly DateTime Received = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Receive_StartsUnassigned()
    {
        var repair = RepairOrder.Receive(1, "لا يعمل", Received);

        Assert.Null(repair.TechnicianId);
    }

    [Fact]
    public void AssignTechnician_SetsTheTechnician_AndTouchesUpdatedAt()
    {
        var repair = RepairOrder.Receive(1, "لا يعمل", Received);
        var later = Received.AddHours(2);

        repair.AssignTechnician(7, later);
        Assert.Equal(7, repair.TechnicianId);
        Assert.Equal(later, repair.UpdatedAt);

        repair.AssignTechnician(8, later.AddHours(1));
        Assert.Equal(8, repair.TechnicianId);
    }

    [Fact]
    public void AssignTechnician_RejectsNonUtcTimestamp()
    {
        var repair = RepairOrder.Receive(1, "لا يعمل", Received);

        Assert.Throws<ArgumentException>(() => repair.AssignTechnician(7, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
        Assert.Null(repair.TechnicianId);
    }
}
