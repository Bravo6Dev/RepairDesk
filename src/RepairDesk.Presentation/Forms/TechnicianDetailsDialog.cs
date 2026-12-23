using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class TechnicianDetailsDialog : AppForm
{
    public TechnicianDetailsDialog(TechnicianListItem item)
    {
        Text = Strings.TechnicianDetails;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = MinimizeBox = MaximizeBox = false;
        ClientSize = new Size(Theme.Sizes.DialogMedium, 288);
        BackColor = Theme.Colors.Surface;

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2,
            Padding = new Padding(Theme.Space.Xl), RightToLeft = RightToLeft.Yes,
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddField(Strings.TechnicianName, item.FullName);
        AddField(Strings.Phone, item.Phone);
        AddField(Strings.Specialization, item.Specialization);
        AddField(Strings.ActiveRepairsCard, item.ActiveCount.ToString());
        AddField(Strings.TechnicianMonthlyCompletions, item.CompletedThisMonth.ToString());

        var close = Buttons.Primary(Strings.Close);
        close.Anchor = AnchorStyles.None;
        close.DialogResult = DialogResult.OK;
        CancelButton = AcceptButton = close;
        var footer = ListControls.Row(Theme.Sizes.ControlHeight + Theme.Space.Lg,
            new Panel { Dock = DockStyle.Fill }, close);
        footer.Dock = DockStyle.Bottom;
        footer.Padding = new Padding(Theme.Space.Lg, 0, Theme.Space.Lg, 0);
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        body.Controls.Add(fields);
        Controls.AddRange([body, footer]);

        void AddField(string label, string value)
        {
            var row = fields.RowCount++;
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(new Label
            {
                Text = label, Font = Theme.Type.Emphasis, AutoSize = true, UseMnemonic = false,
                Margin = new Padding(Theme.Space.Md, Theme.Space.Xs, 0, Theme.Space.Xs),
            }, 0, row);
            fields.Controls.Add(new Label
            {
                Text = value, AutoSize = true, UseMnemonic = false,
                Margin = new Padding(0, Theme.Space.Xs, Theme.Space.Sm, Theme.Space.Xs),
            }, 1, row);
        }
    }
}
