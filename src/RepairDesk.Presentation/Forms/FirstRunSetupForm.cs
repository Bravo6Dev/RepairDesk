using System.Diagnostics;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Forms;

/// <summary>
/// Creates the first staff account. Validation and rules live in <see cref="AuthService"/>.
/// Closes with <see cref="DialogResult.Retry"/> when an account already exists, so the flow can show the login instead.
/// </summary>
internal sealed partial class FirstRunSetupForm : AppForm
{
    private readonly AuthService? _auth;
    private readonly CancellationTokenSource _cts = new();
    private bool _busy;

    public FirstRunSetupForm()
    {
        InitializeComponent();
        titleLabel.Font = Theme.Type.PageTitle;
        errorLabel.ForeColor = Theme.Colors.Error;
        submitButton.Font = Theme.Type.Button;
        introLabel.ForeColor = Theme.Colors.TextSecondary;
    }

    public FirstRunSetupForm(AuthService auth) : this()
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
            titleLabel.Text = Strings.SetupTitle;
            introLabel.Text = Strings.SetupIntro;
            usernameLabel.Text = Strings.Username;
            passwordLabel.Text = Strings.Password;
            confirmLabel.Text = Strings.ConfirmPassword;
            submitButton.Text = Strings.SetupSubmit;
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
        Debug.Assert(_auth is not null, "FirstRunSetupForm must be created with an AuthService.");
        if (_auth is null || _busy)
        {
            return;
        }

        if (usernameBox.Text.Trim().Length == 0 || passwordBox.Text.Length == 0 || confirmBox.Text.Length == 0)
        {
            errorLabel.Text = Strings.FieldsRequired;
            return;
        }

        SetBusy(true);
        StaffSession? session = null;
        string? error = null;
        var accountExists = false;
        try
        {
            session = await _auth.CreateFirstAccountAsync(usernameBox.Text, passwordBox.Text, confirmBox.Text, _cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (BusinessRuleException ex)
        {
            error = ex.Message;
            accountExists = ex.Code == BusinessRuleCode.AccountAlreadyExists;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("first-run setup", ex);
            error = FailureLog.IsDatabaseFailure(ex) ? Strings.DatabaseError : Strings.UnexpectedError;
        }

        if (IsDisposed)
        {
            return;
        }

        passwordBox.Clear();
        confirmBox.Clear();
        SetBusy(false);
        if (session is not null)
        {
            Session = session;
            DialogResult = DialogResult.OK;
        }
        else if (accountExists)
        {
            DialogResult = DialogResult.Retry; // someone else created it meanwhile: go to login
        }
        else
        {
            errorLabel.Text = error ?? string.Empty;
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ControlBox = !busy;
        usernameBox.Enabled = !busy;
        passwordBox.Enabled = !busy;
        confirmBox.Enabled = !busy;
        submitButton.Enabled = !busy;
        submitButton.Loading = busy;
        if (busy)
        {
            errorLabel.Text = string.Empty;
        }
    }
}
