using System.Diagnostics;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>Staff login. Credential checking lives in <see cref="AuthService"/>.</summary>
internal sealed partial class LoginForm : AppForm
{
    private readonly AuthService? _auth;
    private readonly CancellationTokenSource _cts = new();
    private bool _busy;

    public LoginForm()
    {
        InitializeComponent();
        titleLabel.Font = Theme.Type.PageTitle;
        errorLabel.ForeColor = Theme.Colors.Error;
        submitButton.Font = Theme.Type.Button;
    }

    public LoginForm(AuthService auth) : this()
    {
        _auth = auth;
    }

    public StaffSession? Session { get; private set; }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (!DesignMode)
        {
            Text = Strings.AppTitle;
            titleLabel.Text = Strings.LoginTitle;
            usernameLabel.Text = Strings.Username;
            passwordLabel.Text = Strings.Password;
            submitButton.Text = Strings.LoginSubmit;
            errorLabel.Text = string.Empty;
            AcceptButton = submitButton; // AntdUI.Button implements IButtonControl
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_busy)
        {
            e.Cancel = true; // never abandon a request in flight
            return;
        }

        _cts.Cancel();
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _cts.Dispose();
        base.OnFormClosed(e);
    }

    private async void submitButton_Click(object? sender, EventArgs e)
    {
        Debug.Assert(_auth is not null, "LoginForm must be created with an AuthService.");
        if (_auth is null || _busy)
        {
            return;
        }

        if (usernameBox.Text.Trim().Length == 0 || passwordBox.Text.Length == 0)
        {
            errorLabel.Text = Strings.FieldsRequired;
            return;
        }

        SetBusy(true);
        StaffSession? session = null;
        string? error = null;
        try
        {
            session = await _auth.LoginAsync(usernameBox.Text, passwordBox.Text, _cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (BusinessRuleException ex)
        {
            error = ex.Message;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("login", ex);
            error = FailureLog.IsDatabaseFailure(ex) ? Strings.DatabaseError : Strings.UnexpectedError;
        }

        if (IsDisposed)
        {
            return;
        }

        passwordBox.Clear();
        SetBusy(false);
        if (session is not null)
        {
            Session = session;
            DialogResult = DialogResult.OK;
            return;
        }

        errorLabel.Text = error ?? string.Empty;
        passwordBox.Focus();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ControlBox = !busy;
        usernameBox.Enabled = !busy;
        passwordBox.Enabled = !busy;
        submitButton.Enabled = !busy;
        submitButton.Loading = busy;
        if (busy)
        {
            errorLabel.Text = string.Empty;
        }
    }
}
