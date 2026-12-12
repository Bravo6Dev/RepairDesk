using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

/// <summary>Empty-state placeholder for a module that is not built yet.</summary>
internal sealed partial class ComingSoonPage : UserControl
{
    public ComingSoonPage()
    {
        InitializeComponent();
    }

    public ComingSoonPage(string moduleTitle) : this()
    {
        moduleLabel.Text = moduleTitle;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            soonLabel.Text = Strings.ComingSoon;
            detailLabel.Text = Strings.ComingSoonDetail;
        }
    }
}
