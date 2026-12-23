using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class ReceptionDraftTests
{
    [Theory]
    [InlineData(false, "", "", "", "", "", "", false)]
    [InlineData(false, "", "", "", "", "", "لا يعمل", true)]
    [InlineData(false, "أحمد", "", "", "", "", "", true)]
    [InlineData(false, "", "", "", "", "DEMO-42", "", true)]
    [InlineData(true, "", "", "", "", "", "", true)]
    public void Cancel_warns_for_staff_input_but_not_for_automatic_selections(bool changedSelection,
        string name, string phone, string brand, string model, string serial, string issue, bool warns)
    {
        var draft = new ReceptionDraft(changedSelection, name, phone, brand, model, serial, issue);

        Assert.Equal(warns, draft.HasUnsavedInput);
    }
}
