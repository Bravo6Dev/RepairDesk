using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class PaymentDraftTests
{
    [Theory]
    [InlineData("12.")]
    [InlineData("")]
    [InlineData("520.000")]
    public void RefreshPreservesUnsubmittedTextUntilReset(string amount)
    {
        var draft = new PaymentDraft();
        draft.Refresh(580m);
        Assert.Equal("580.000", draft.Text);
        Assert.False(draft.HasChanges);

        draft.Text = amount;
        draft.Refresh(520m);

        Assert.Equal(amount, draft.Text);
        Assert.True(draft.HasChanges);

        draft.Refresh(500m);
        Assert.Equal(amount, draft.Text);

        draft.Reset();
        Assert.Equal("500.000", draft.Text);
        Assert.False(draft.HasChanges);
    }
}
