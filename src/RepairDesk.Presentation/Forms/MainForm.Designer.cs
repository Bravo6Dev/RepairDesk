namespace RepairDesk.Presentation.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            navPanel = new Panel();
            navList = new ListBox();
            appNameLabel = new Label();
            bottomPanel = new Panel();
            userLabel = new Label();
            logoutButton = new AntdUI.Button();
            contentPanel = new Panel();
            navPanel.SuspendLayout();
            bottomPanel.SuspendLayout();
            SuspendLayout();
            //
            // navPanel (Dock.Left is the right-hand side because the form is mirrored)
            //
            navPanel.BackColor = Color.FromArgb(31, 41, 55);
            navPanel.Controls.Add(navList);
            navPanel.Controls.Add(bottomPanel);
            navPanel.Controls.Add(appNameLabel);
            navPanel.Dock = DockStyle.Left;
            navPanel.Name = "navPanel";
            navPanel.Size = new Size(220, 700);
            //
            // appNameLabel
            //
            appNameLabel.BackColor = Color.FromArgb(31, 41, 55);
            appNameLabel.Dock = DockStyle.Top;
            appNameLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            appNameLabel.ForeColor = Color.White;
            appNameLabel.Height = 64;
            appNameLabel.Name = "appNameLabel";
            appNameLabel.TextAlign = ContentAlignment.MiddleCenter;
            //
            // navList
            //
            navList.BackColor = Color.FromArgb(31, 41, 55);
            navList.BorderStyle = BorderStyle.None;
            navList.Dock = DockStyle.Fill;
            navList.DrawMode = DrawMode.OwnerDrawFixed;
            navList.IntegralHeight = false;
            navList.ItemHeight = 44;
            navList.Name = "navList";
            navList.DrawItem += navList_DrawItem;
            navList.SelectedIndexChanged += navList_SelectedIndexChanged;
            //
            // bottomPanel
            //
            bottomPanel.Controls.Add(logoutButton);
            bottomPanel.Controls.Add(userLabel);
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 96;
            bottomPanel.Name = "bottomPanel";
            bottomPanel.Padding = new Padding(12);
            //
            // userLabel
            //
            userLabel.Dock = DockStyle.Top;
            userLabel.ForeColor = Color.FromArgb(209, 213, 219);
            userLabel.Height = 30;
            userLabel.Name = "userLabel";
            userLabel.TextAlign = ContentAlignment.MiddleRight;
            //
            // logoutButton
            //
            logoutButton.Dock = DockStyle.Bottom;
            logoutButton.Height = 38;
            logoutButton.Name = "logoutButton";
            logoutButton.Click += logoutButton_Click;
            //
            // contentPanel
            //
            contentPanel.BackColor = Color.White;
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Name = "contentPanel";
            //
            // MainForm
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1100, 700);
            Controls.Add(contentPanel);
            Controls.Add(navPanel);
            MinimumSize = new Size(800, 500);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            navPanel.ResumeLayout(false);
            bottomPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel navPanel;
        private ListBox navList;
        private Label appNameLabel;
        private Panel bottomPanel;
        private Label userLabel;
        private AntdUI.Button logoutButton;
        private Panel contentPanel;
    }
}
