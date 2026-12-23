namespace RepairDesk.Presentation.Controls;

internal readonly record struct ReceptionDraft(bool ChangedSelection, string Name, string Phone, string Brand,
    string Model, string SerialNumber, string ReportedIssue)
{
    public bool HasUnsavedInput => ChangedSelection || Name.Length != 0 || Phone.Length != 0 || Brand.Length != 0
        || Model.Length != 0 || SerialNumber.Length != 0 || ReportedIssue.Length != 0;
}
