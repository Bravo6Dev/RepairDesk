namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Base for all forms: Arabic RTL (mirrored layout), shared font and surface color.</summary>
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
