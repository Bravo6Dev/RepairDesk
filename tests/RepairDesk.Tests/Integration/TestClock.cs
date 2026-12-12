namespace RepairDesk.Tests.Integration;

/// <summary>A settable clock, so a test can stamp records at exact instants (for example around a month boundary).</summary>
internal sealed class TestClock(DateTime startUtc) : TimeProvider
{
    private DateTime _now = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);

    public void Set(DateTime utc) => _now = DateTime.SpecifyKind(utc, DateTimeKind.Utc);

    public override DateTimeOffset GetUtcNow() => new(_now, TimeSpan.Zero);
}
