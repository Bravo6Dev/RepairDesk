namespace RepairDesk.Presentation.Forms
{
    partial class LoginForm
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
            usernameLabel = new Label();
            usernameBox = new TextBox();
            passwordLabel = new Label();
            passwordBox = new TextBox();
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
            layout.Controls.Add(usernameLabel, 0, 1);
            layout.Controls.Add(usernameBox, 0, 2);
            layout.Controls.Add(passwordLabel, 0, 3);
            layout.Controls.Add(passwordBox, 0, 4);
            layout.Controls.Add(errorLabel, 0, 5);
            layout.Controls.Add(submitButton, 0, 6);
            layout.Dock = DockStyle.Fill;
            layout.Name = "layout";
            layout.Padding = new Padding(32, 24, 32, 24);
            layout.RowCount = 7;
            for (int i = 0; i < 7; i++)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            layout.RowStyles[6] = new RowStyle(SizeType.Absolute, 46F);
            //
            // titleLabel
            //
            titleLabel.AutoSize = true;
            titleLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            titleLabel.Margin = new Padding(3, 3, 3, 14);
            titleLabel.Name = "titleLabel";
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
            submitButton.TabIndex = 2;
            submitButton.Type = AntdUI.TTypeMini.Primary;
            submitButton.Click += submitButton_Click;
            //
            // LoginForm
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(460, 340);
            Controls.Add(layout);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "LoginForm";
            StartPosition = FormStartPosition.CenterScreen;
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private TableLayoutPanel layout;
        private Label titleLabel;
        private Label usernameLabel;
        private TextBox usernameBox;
        private Label passwordLabel;
        private TextBox passwordBox;
        private Label errorLabel;
        private AntdUI.Button submitButton;
    }
}
