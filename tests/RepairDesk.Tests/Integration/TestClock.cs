namespace RepairDesk.Tests.Integration;

internal sealed class TestClock(DateTime startUtc) : TimeProvider
{
    private DateTime _now = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);

    public void Set(DateTime utc) => _now = DateTime.SpecifyKind(utc, DateTimeKind.Utc);

    public override DateTimeOffset GetUtcNow() => new(_now, TimeSpan.Zero);
}
