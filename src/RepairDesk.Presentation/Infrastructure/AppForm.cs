namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Base for all forms: Arabic RTL (mirrored layout), shared font and surface color.</summary>
internal class AppForm : Form
{
    public AppForm()
    {
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        Font = Ui.Body;
        BackColor = Ui.Surface;
    }
}
