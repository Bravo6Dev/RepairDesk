namespace RepairDesk.Presentation.Forms;

partial class AuthForm
{
    private Card card;
    private Panel scroll;
    private TableLayoutPanel body;
    private FlowLayoutPanel brand;
    private PictureBox icon;
    private Label nameLabel;
    private Label subtitle;
    private Label title;
    private Label alert;

    private void InitializeComponent()
    {
        card = new Card();
        scroll = new Panel();
        body = new TableLayoutPanel();
        brand = new FlowLayoutPanel();
        icon = new PictureBox();
        nameLabel = new Label();
        subtitle = new Label();
        title = new Label();
        alert = new Label();
        SuspendLayout();
        card.Controls.Add(scroll);
        scroll.AutoScroll = true;
        scroll.Dock = DockStyle.Fill;
        scroll.Controls.Add(body);
        body.AutoSize = true;
        body.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        body.Dock = DockStyle.Top;
        body.ColumnCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        brand.AutoSize = true;
        brand.Anchor = AnchorStyles.None;
        brand.WrapContents = false;
        brand.Controls.Add(icon);
        brand.Controls.Add(nameLabel);
        icon.SizeMode = PictureBoxSizeMode.CenterImage;
        nameLabel.AutoSize = true;
        nameLabel.Anchor = AnchorStyles.None;
        subtitle.AutoSize = true;
        subtitle.Anchor = AnchorStyles.None;
        title.AutoSize = true;
        title.Anchor = AnchorStyles.None;
        alert.AutoSize = true;
        alert.Dock = DockStyle.Fill;
        alert.UseMnemonic = false;
        alert.Visible = false;
        body.Controls.Add(brand);
        body.Controls.Add(subtitle);
        body.Controls.Add(title);
        body.Controls.Add(alert);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Controls.Add(card);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ResumeLayout(false);
    }
}
