using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

internal sealed partial class CredentialsForm : AuthForm
{
    private readonly AuthService _auth;
    private TextField? displayName;
    private TextField? confirmation;
    private bool _busy;

    public CredentialsForm(AuthService auth, bool setup)
    {
        _auth = auth;
        InitializeComponent(setup);
    }

    public StaffSession? Session { get; private set; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        (displayName ?? phoneNumber).Input.Focus();
        FitCard();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        UpdateCapsLock();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.CapsLock) UpdateCapsLock();
    }

    private void UpdateCapsLock()
    {
        var locked = IsKeyLocked(Keys.CapsLock);
        if (capsLock.Visible == locked) return;
        capsLock.Visible = locked;
        FitCard();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true;
            return;
        }
        base.OnFormClosing(e);
    }

    private void RevealChanged(object? sender, EventArgs e)
    {
        password.Input.UseSystemPasswordChar = !reveal.Checked;
        if (confirmation != null) confirmation.Input.UseSystemPasswordChar = !reveal.Checked;
    }

    private async void SubmitAsync(object? sender, EventArgs e)
    {
        if (_busy) return;
        reveal.Checked = false;
        ShowAlert(null);
        var valid = phoneNumber.ValidateRequired();
        if (displayName != null) valid &= displayName.ValidateRequired();
        valid &= password.ValidateRequired(allowWhitespace: true);
        if (confirmation != null) valid &= confirmation.ValidateRequired(allowWhitespace: true);
        if (!valid)
        {
            FitCard();
            return;
        }

        SetBusy(true);
        try
        {
            Session = confirmation == null
                ? await _auth.LoginAsync(phoneNumber.Value, password.Value)
                : await _auth.CreateFirstAccountAsync(displayName!.Value, phoneNumber.Value, password.Value, confirmation.Value);
            DialogResult = DialogResult.OK;
        }
        catch (BusinessRuleException ex) when (ex.Code == BusinessRuleCode.AccountAlreadyExists)
        {
            DialogResult = DialogResult.Retry;
        }
        catch (BusinessRuleException ex)
        {
            ShowAlert(ex.Message);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write(confirmation == null ? "login" : "first-run setup", ex);
            ShowAlert(FailureLog.IsDatabaseFailure(ex) ? Strings.DatabaseError : Strings.UnexpectedError);
        }
        finally
        {
            password.Input.Clear();
            confirmation?.Input.Clear();
            SetBusy(false);
            password.Input.Focus();
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = submit.Loading = busy;
        phoneNumber.Enabled = password.Enabled = reveal.Enabled = submit.Enabled = !busy;
        if (displayName != null) displayName.Enabled = !busy;
        if (confirmation != null) confirmation.Enabled = !busy;
    }
}
