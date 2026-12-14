using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

partial class CredentialsForm
{
    private TextField username;
    private TextField password;
    private Label capsLock;
    private CheckBox reveal;
    private AntdUI.Button submit;

    private void InitializeComponent(bool setup)
    {
        username = new TextField(Strings.Username, null, StaffAccount.MaxUsernameLength);
        password = new TextField(Strings.Password, null, StaffAccount.MaxPasswordLength);
        password.Input.UseSystemPasswordChar = true;
        capsLock = new Label
        {
            Text = Strings.CapsLockWarning, AutoSize = true, Visible = false,
            ForeColor = Theme.Colors.Warning, Font = Theme.Type.Caption,
            Margin = new Padding(0, Theme.Space.Xs, 0, Theme.Space.Xs),
        };
        KeyPreview = true;
        reveal = new CheckBox();
        reveal.AutoSize = true;
        reveal.Text = Strings.ShowPassword;
        reveal.CheckedChanged += RevealChanged;
        submit = Buttons.Primary(setup ? Strings.SetupSubmit : Strings.LoginSubmit);
        submit.Click += SubmitAsync;
        SetTitle(setup ? Strings.SetupTitle : Strings.LoginTitle);
        if (setup)
        {
            AddContent(new Label
            {
                Text = Strings.SetupIntro, AutoSize = true, ForeColor = Theme.Colors.TextSecondary,
                Margin = new Padding(0, 0, 0, Theme.Space.Lg),
            });
        }
        AddContent(username);
        AddContent(password);
        if (setup)
        {
            confirmation = new TextField(Strings.ConfirmPassword, null, StaffAccount.MaxPasswordLength);
            confirmation.Input.UseSystemPasswordChar = true;
            AddContent(confirmation);
        }
        AddContent(reveal);
        AddContent(capsLock);
        SetPrimary(submit);
    }
}
