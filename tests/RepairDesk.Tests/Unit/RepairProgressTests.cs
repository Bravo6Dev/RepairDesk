using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class RepairProgressTests
{
    [Theory]
    [InlineData(RepairStatus.Received, "Current Muted Muted Muted Muted Muted")]
    [InlineData(RepairStatus.Diagnosing, "Done Current Muted Muted Muted Muted")]
    [InlineData(RepairStatus.AwaitingApproval, "Done Done Current Muted Muted Muted")]
    [InlineData(RepairStatus.InProgress, "Done Done Done Current Muted Muted")]
    [InlineData(RepairStatus.Completed, "Done Done Done Done Current Muted")]
    [InlineData(RepairStatus.Delivered, "Done Done Done Done Done Done")]
    public void ShowsProgressThroughTheSixStages(RepairStatus status, string expected) =>
        Assert.Equal(expected, string.Join(' ', RepairProgress.States(status, [])));

    [Theory]
    [InlineData(RepairStatus.Received, "Cancelled Muted Muted Muted Muted Muted")]
    [InlineData(RepairStatus.Diagnosing, "Done Cancelled Muted Muted Muted Muted")]
    [InlineData(RepairStatus.AwaitingApproval, "Done Done Cancelled Muted Muted Muted")]
    [InlineData(RepairStatus.InProgress, "Done Done Done Cancelled Muted Muted")]
    [InlineData(null, "Muted Muted Muted Muted Muted Muted")]
    public void CancellationMarksOnlyTheRecordedStageAndItsPredecessors(RepairStatus? from, string expected)
    {
        RepairHistoryItem[] history = [new(from, RepairStatus.Cancelled, DateTime.UnixEpoch, "رفض العميل", "محمد")];

        Assert.Equal(expected, string.Join(' ', RepairProgress.States(RepairStatus.Cancelled, history)));
    }

    [Fact]
    public void ReopeningMakesInProgressCurrentAndCompletedMuted()
    {
        RepairHistoryItem[] history =
        [
            new(RepairStatus.InProgress, RepairStatus.Completed, DateTime.UnixEpoch, null, "محمد"),
            new(RepairStatus.Completed, RepairStatus.InProgress, DateTime.UnixEpoch.AddHours(1), "عاد العطل", "علي"),
        ];

        Assert.Equal("Done Done Done Current Muted Muted",
            string.Join(' ', RepairProgress.States(RepairStatus.InProgress, history)));
    }
}
