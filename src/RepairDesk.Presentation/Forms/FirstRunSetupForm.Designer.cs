namespace RepairDesk.Presentation.Forms
{
    partial class FirstRunSetupForm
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
            layout = new TableLayoutPanel();
            titleLabel = new Label();
            introLabel = new Label();
            usernameLabel = new Label();
            usernameBox = new TextBox();
            passwordLabel = new Label();
            passwordBox = new TextBox();
            confirmLabel = new Label();
            confirmBox = new TextBox();
            errorLabel = new Label();
            submitButton = new AntdUI.Button();
            layout.SuspendLayout();
            SuspendLayout();
            //
            // layout
            //
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(titleLabel, 0, 0);
            layout.Controls.Add(introLabel, 0, 1);
            layout.Controls.Add(usernameLabel, 0, 2);
            layout.Controls.Add(usernameBox, 0, 3);
            layout.Controls.Add(passwordLabel, 0, 4);
            layout.Controls.Add(passwordBox, 0, 5);
            layout.Controls.Add(confirmLabel, 0, 6);
            layout.Controls.Add(confirmBox, 0, 7);
            layout.Controls.Add(errorLabel, 0, 8);
            layout.Controls.Add(submitButton, 0, 9);
            layout.Dock = DockStyle.Fill;
            layout.Name = "layout";
            layout.Padding = new Padding(32, 24, 32, 24);
            layout.RowCount = 10;
            for (int i = 0; i < 10; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            layout.RowStyles[9] = new RowStyle(SizeType.Absolute, 46F);
            //
            // titleLabel
            //
            titleLabel.AutoSize = true;
            titleLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            titleLabel.Name = "titleLabel";
            titleLabel.Margin = new Padding(3, 3, 3, 6);
            //
            // introLabel
            //
            introLabel.AutoSize = true;
            introLabel.ForeColor = Color.FromArgb(110, 118, 130);
            introLabel.Margin = new Padding(3, 0, 3, 14);
            introLabel.Name = "introLabel";
            //
            // usernameLabel / usernameBox
            //
            usernameLabel.AutoSize = true;
            usernameLabel.Name = "usernameLabel";
            usernameBox.Dock = DockStyle.Fill;
            usernameBox.MaxLength = 50;
            usernameBox.Name = "usernameBox";
            usernameBox.TabIndex = 0;
            //
            // passwordLabel / passwordBox
            //
            passwordLabel.AutoSize = true;
            passwordLabel.Name = "passwordLabel";
            passwordBox.Dock = DockStyle.Fill;
            passwordBox.Name = "passwordBox";
            passwordBox.TabIndex = 1;
            passwordBox.UseSystemPasswordChar = true;
            //
            // confirmLabel / confirmBox
            //
            confirmLabel.AutoSize = true;
            confirmLabel.Name = "confirmLabel";
            confirmBox.Dock = DockStyle.Fill;
            confirmBox.Name = "confirmBox";
            confirmBox.TabIndex = 2;
            confirmBox.UseSystemPasswordChar = true;
            //
            // errorLabel
            //
            errorLabel.AutoSize = true;
            errorLabel.ForeColor = Color.FromArgb(207, 19, 34);
            errorLabel.Margin = new Padding(3, 10, 3, 10);
            errorLabel.MaximumSize = new Size(380, 0);
            errorLabel.MinimumSize = new Size(0, 20);
            errorLabel.Name = "errorLabel";
            //
            // submitButton
            //
            submitButton.Dock = DockStyle.Top;
            submitButton.Name = "submitButton";
            submitButton.Size = new Size(380, 40);
            submitButton.MinimumSize = new Size(0, 40);
            submitButton.MaximumSize = new Size(0, 40);
            submitButton.TabIndex = 3;
            submitButton.Type = AntdUI.TTypeMini.Primary;
            submitButton.Click += submitButton_Click;
            //
            // FirstRunSetupForm
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(460, 470);
            Controls.Add(layout);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FirstRunSetupForm";
            StartPosition = FormStartPosition.CenterScreen;
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel layout;
        private Label titleLabel;
        private Label introLabel;
        private Label usernameLabel;
        private TextBox usernameBox;
        private Label passwordLabel;
        private TextBox passwordBox;
        private Label confirmLabel;
        private TextBox confirmBox;
        private Label errorLabel;
        private AntdUI.Button submitButton;
    }
}
