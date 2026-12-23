namespace RepairDesk.Presentation.Infrastructure;

internal class AppForm : Form
{
    public AppForm()
    {
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = Theme.Type.Body;
        ForeColor = Theme.Colors.TextPrimary;
        BackColor = Theme.Colors.AppBackground;
    }
}
