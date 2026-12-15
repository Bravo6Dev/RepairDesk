using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;
using Button = AntdUI.Button;

namespace RepairDesk.Presentation.Controls;

internal sealed class TechniciansPage : ListPage<TechnicianListItem>
{
    private readonly TechnicianService _technicians;

    public TechniciansPage(TechnicianService technicians)
        : this(technicians, Buttons.Default(Strings.Edit), Buttons.DangerText(Strings.Delete)) { }

    private TechniciansPage(TechnicianService technicians, Button edit, Button delete)
        : base(Strings.TechniciansTitle, Strings.TechnicianSearchHint, Strings.TechnicianNew, Strings.NoTechnicians, edit, delete)
    {
        _technicians = technicians;
        Grid.Columns.AddRange(
            Grids.Column("name", Strings.FullName, 2),
            Grids.Column("phone", Strings.Phone, 1.4f),
            Grids.Column("specialization", Strings.Specialization, 1.6f, priority: 1),
            Grids.Number("active", Strings.ActiveCount),
            Grids.Number("completed", Strings.CompletedCount),
            Grids.Number("average", Strings.AverageDuration, 1.8f));
        Bind(Keys.Delete, delete);
        CreateButton.Click += (_, _) => Edit(null);
        edit.Click += (_, _) => Edit(Selected);
        delete.Click += (_, _) => Delete();
    }

    protected override Task<IReadOnlyList<TechnicianListItem>> LoadItemsAsync(string term, CancellationToken token)
        => _technicians.ListAsync(term, token);

    protected override int Id(TechnicianListItem item) => item.Id;
    protected override object[] Cells(TechnicianListItem item) =>
        [item.FullName, item.Phone, item.Specialization, item.ActiveCount, item.CompletedCount,
            Strings.AverageDurationText(item.AverageDuration)];

    private void Edit(TechnicianListItem? item)
    {
        using var form = new TechnicianEditForm(_technicians, item);
        if (form.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
    }

    private void Delete()
    {
        if (Selected is not { } item) return;
        using var dialog = new ConfirmDialog(Strings.DeleteTechnicianTitle, string.Format(Strings.TechnicianDeleteConfirm, item.FullName),
            Strings.Delete, () => _technicians.DeleteAsync(item.Id, item.Version), danger: true);
        if (dialog.ShowDialog(FindForm()) != DialogResult.Cancel) RefreshList();
    }
}
