using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed class ChangePasswordDialog : AppDialog
{
    private readonly AuthService _auth;
    private readonly StaffSession _session;
    private readonly uint _version;
    private readonly TextField _current = PasswordField(Strings.CurrentPassword);
    private readonly TextField _new = PasswordField(Strings.NewPassword);
    private readonly TextField _confirmation = PasswordField(Strings.ConfirmPassword);

    public uint UpdatedVersion { get; private set; }

    public ChangePasswordDialog(AuthService auth, StaffSession session, uint version)
        : base(Strings.ChangePassword, Strings.Save)
    {
        _auth = auth;
        _session = session;
        _version = version;
        AddContent(_current);
        AddContent(_new);
        AddContent(_confirmation);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _current.Input.Focus();
    }

    protected override async Task ExecuteAsync()
    {
        try
        {
            UpdatedVersion = await _auth.ChangePasswordAsync(_session, _current.Value, _new.Value, _confirmation.Value, _version);
        }
        finally
        {
            ClearPasswords();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ClearPasswords();
        base.OnFormClosed(e);
    }

    private void ClearPasswords()
    {
        _current.Input.Clear();
        _new.Input.Clear();
        _confirmation.Input.Clear();
    }

    private static TextField PasswordField(string label)
    {
        // Let the service reject oversized pasted passwords instead of silently truncating them.
        var field = new TextField(label, null, int.MaxValue);
        field.Input.UseSystemPasswordChar = true;
        return field;
    }
}
