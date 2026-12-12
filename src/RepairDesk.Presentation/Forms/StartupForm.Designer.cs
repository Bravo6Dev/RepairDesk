namespace RepairDesk.Presentation.Forms
{
    partial class StartupForm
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
            statusLabel = new Label();
            progressBar = new ProgressBar();
            errorPanel = new TableLayoutPanel();
            errorTitleLabel = new Label();
            errorDetailLabel = new Label();
            buttonsPanel = new FlowLayoutPanel();
            retryButton = new AntdUI.Button();
            exitButton = new AntdUI.Button();
            errorPanel.SuspendLayout();
            buttonsPanel.SuspendLayout();
            SuspendLayout();
            //
            // statusLabel
            //
            statusLabel.Dock = DockStyle.Top;
            statusLabel.Height = 40;
            statusLabel.Name = "statusLabel";
            statusLabel.TextAlign = ContentAlignment.BottomCenter;
            //
            // progressBar
            //
            progressBar.Dock = DockStyle.Top;
            progressBar.MarqueeAnimationSpeed = 30;
            progressBar.Name = "progressBar";
            progressBar.Style = ProgressBarStyle.Marquee;
            //
            // errorPanel
            //
            errorPanel.ColumnCount = 1;
            errorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            errorPanel.Controls.Add(errorTitleLabel, 0, 0);
            errorPanel.Controls.Add(errorDetailLabel, 0, 1);
            errorPanel.Controls.Add(buttonsPanel, 0, 2);
            errorPanel.Dock = DockStyle.Fill;
            errorPanel.Name = "errorPanel";
            errorPanel.Padding = new Padding(24);
            errorPanel.RowCount = 3;
            errorPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            errorPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            errorPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            //
            // errorTitleLabel
            //
            errorTitleLabel.AutoSize = true;
            errorTitleLabel.Dock = DockStyle.Fill;
            errorTitleLabel.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            errorTitleLabel.ForeColor = Color.FromArgb(207, 19, 34);
            errorTitleLabel.Name = "errorTitleLabel";
            errorTitleLabel.Padding = new Padding(0, 0, 0, 12);
            //
            // errorDetailLabel
            //
            errorDetailLabel.Dock = DockStyle.Fill;
            errorDetailLabel.Name = "errorDetailLabel";
            //
            // buttonsPanel
            //
            buttonsPanel.AutoSize = true;
            buttonsPanel.Controls.Add(retryButton);
            buttonsPanel.Controls.Add(exitButton);
            buttonsPanel.Dock = DockStyle.Fill;
            buttonsPanel.Name = "buttonsPanel";
            //
            // retryButton
            //
            retryButton.Name = "retryButton";
            retryButton.Size = new Size(130, 38);
            retryButton.Type = AntdUI.TTypeMini.Primary;
            retryButton.Click += retryButton_Click;
            //
            // exitButton
            //
            exitButton.Name = "exitButton";
            exitButton.Size = new Size(100, 38);
            exitButton.Click += exitButton_Click;
            //
            // StartupForm
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 300);
            Controls.Add(errorPanel);
            Controls.Add(progressBar);
            Controls.Add(statusLabel);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "StartupForm";
            StartPosition = FormStartPosition.CenterScreen;
            errorPanel.ResumeLayout(false);
            errorPanel.PerformLayout();
            buttonsPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Label statusLabel;
        private ProgressBar progressBar;
        private TableLayoutPanel errorPanel;
        private Label errorTitleLabel;
        private Label errorDetailLabel;
        private FlowLayoutPanel buttonsPanel;
        private AntdUI.Button retryButton;
        private AntdUI.Button exitButton;
    }
}
