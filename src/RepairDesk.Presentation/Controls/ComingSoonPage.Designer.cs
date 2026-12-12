namespace RepairDesk.Presentation.Controls
{
    partial class ComingSoonPage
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

        #region Component Designer generated code

        private void InitializeComponent()
        {
            layout = new TableLayoutPanel();
            moduleLabel = new Label();
            soonLabel = new Label();
            detailLabel = new Label();
            layout.SuspendLayout();
            SuspendLayout();
            //
            // layout
            //
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(moduleLabel, 0, 1);
            layout.Controls.Add(soonLabel, 0, 2);
            layout.Controls.Add(detailLabel, 0, 3);
            layout.Dock = DockStyle.Fill;
            layout.Name = "layout";
            layout.RowCount = 5;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
            //
            // moduleLabel
            //
            moduleLabel.Dock = DockStyle.Fill;
            moduleLabel.Font = new Font("Segoe UI", 12F);
            moduleLabel.ForeColor = Color.FromArgb(110, 118, 130);
            moduleLabel.Name = "moduleLabel";
            moduleLabel.Size = new Size(200, 32);
            moduleLabel.TextAlign = ContentAlignment.MiddleCenter;
            //
            // soonLabel
            //
            soonLabel.Dock = DockStyle.Fill;
            soonLabel.Font = new Font("Segoe UI", 28F, FontStyle.Bold);
            soonLabel.Name = "soonLabel";
            soonLabel.Size = new Size(200, 64);
            soonLabel.TextAlign = ContentAlignment.MiddleCenter;
            //
            // detailLabel
            //
            detailLabel.Dock = DockStyle.Fill;
            detailLabel.ForeColor = Color.FromArgb(110, 118, 130);
            detailLabel.Name = "detailLabel";
            detailLabel.Size = new Size(200, 32);
            detailLabel.TextAlign = ContentAlignment.MiddleCenter;
            //
            // ComingSoonPage
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Controls.Add(layout);
            Name = "ComingSoonPage";
            Size = new Size(640, 400);
            layout.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel layout;
        private Label moduleLabel;
        private Label soonLabel;
        private Label detailLabel;
    }
}
