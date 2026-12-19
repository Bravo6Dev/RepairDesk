using RepairDesk.Business;
using RepairDesk.Presentation.Forms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class SettingsPage : ShellPage
{
    private readonly MainForm _shell;
    private readonly AuthService _auth;
    private readonly StaffSession _session;
    private readonly Action<StaffSession> _updateSession;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextField _name = new(Strings.FullName, null, int.MaxValue);
    private readonly TextField _phone = TextField.Number(Strings.SignInPhone, null);
    private readonly TextField _currentPassword = new(Strings.ConfirmSignInPhonePassword, null, int.MaxValue)
    {
        Visible = false,
    };
    private readonly TextField _createdAt = ReadOnlyField(Strings.AccountCreatedAt);
    private readonly ProfilePhotoField _photo = new();
    private readonly AntdUI.Button _save = Buttons.Primary(Strings.Save);
    private readonly FlowLayoutPanel _draftReview = new()
    {
        Dock = DockStyle.Top, AutoSize = true, Visible = false,
    };
    private readonly Card _card = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Visible = false,
    };
    private readonly LoadingOverlay _loading = new();
    private readonly EmptyState _unavailable = new();
    private readonly Card _security = new()
    {
        Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Visible = false,
    };
    private StaffProfile? _profile;
    private ProfileDraft? _pendingDraft;
    private bool _writing;
    private bool _loadingProfile;

    public SettingsPage(MainForm shell, AuthService auth, StaffSession session, Action<StaffSession> updateSession)
    {
        _shell = shell;
        _auth = auth;
        _session = session;
        _updateSession = updateSession;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Colors.AppBackground;
        Padding = new Padding(Theme.Space.Lg);
        _currentPassword.Input.UseSystemPasswordChar = true;

        var fields = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.Controls.Add(new Label
        {
            Text = Strings.PersonalInformation, Font = Theme.Type.SectionTitle, AutoSize = true,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        fields.Controls.Add(_photo);
        fields.Controls.Add(_name);
        fields.Controls.Add(_phone);
        fields.Controls.Add(_currentPassword);
        fields.Controls.Add(_createdAt);
        var reviewMessage = new Label { Text = Strings.ReviewProfileDraft, AutoSize = true };
        var reapply = Buttons.Default(Strings.ReapplyProfileDraft, Theme.Sizes.ButtonWide);
        var discard = Buttons.Default(Strings.Discard, Theme.Sizes.ButtonWide);
        reapply.Click += (_, _) => ResolveDraft(reapply: true);
        discard.Click += (_, _) => ResolveDraft(reapply: false);
        _draftReview.Controls.AddRange([reviewMessage, reapply, discard]);
        _draftReview.SetFlowBreak(reviewMessage, true);
        fields.Controls.Add(_draftReview);
        fields.Controls.Add(_save);
        _card.Controls.Add(fields);
        var securityFields = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1,
        };
        securityFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        securityFields.Controls.Add(new Label
        {
            Text = Strings.Security, Font = Theme.Type.SectionTitle, AutoSize = true,
            Margin = new Padding(0, 0, 0, Theme.Space.Lg),
        });
        var changePassword = Buttons.Default(Strings.ChangePassword, Theme.Sizes.ButtonLong);
        changePassword.Click += async (_, _) => await OpenPasswordDialogAsync();
        securityFields.Controls.Add(changePassword);
        _security.Controls.Add(securityFields);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        scroll.Controls.Add(_security);
        scroll.Controls.Add(_card);
        Controls.AddRange([scroll, _unavailable, _loading]);

        _name.Input.TextChanged += (_, _) =>
        {
            _photo.DisplayInitials(_name.Value);
            UpdateSaveButton();
        };
        _photo.Changed += (_, _) => UpdateSaveButton();
        _phone.Input.TextChanged += (_, _) => UpdatePhoneFields();
        _save.Click += async (_, _) => await SaveChangesAsync();
        Load += (_, _) => LoadProfile();
    }

    public override bool IsWriting => _writing || _loadingProfile || _photo.IsSelecting;

    protected override bool HasUnsavedChanges =>
        _pendingDraft is not null || _profile is { } profile &&
        (_name.Value != profile.Session.DisplayName || _phone.Value != profile.PhoneNumber || _photo.Change is not null);

    protected override void DiscardChanges()
    {
        ResolveDraft(reapply: false);
        if (_profile is { } profile) Display(profile);
    }

    protected override async Task<bool> SaveChangesAsync()
    {
        if (IsWriting || _pendingDraft is not null || _profile is not { } profile) return false;
        if (!HasUnsavedChanges) return true;

        _writing = true;
        UpdateProfileEditing();
        var password = profile.RequiresCurrentPassword(_phone.Value) ? _currentPassword.Value : null;
        _currentPassword.Input.Clear();
        var focusField = _name;
        try
        {
            var outcome = await Dialogs.RunAsync(this, async () =>
            {
                var saved = await _auth.SaveProfileAsync(profile.Session, _name.Value, _photo.Change,
                    profile.Version, _phone.Value, password, _lifetime.Token);
                if (IsDisposed) return;
                Display(saved);
                _shell.ShowSuccess(Strings.ProfileSaved);
            }, message =>
            {
                if (!IsDisposed) _name.SetError(message);
            }, fieldError: error =>
            {
                if (IsDisposed) return true;
                var field = error.Code switch
                {
                    BusinessRuleCode.InvalidPhoneNumber or BusinessRuleCode.PhoneNumberTaken => _phone,
                    BusinessRuleCode.IncorrectCurrentPassword => _currentPassword,
                    _ => null,
                };
                if (field is null) return false;
                focusField = field;
                field.SetError(error.Message);
                return true;
            });
            if (IsDisposed) return false;
            if (outcome == ActionOutcome.Stale) await LoadProfileAsync();
            return outcome == ActionOutcome.Succeeded;
        }
        finally
        {
            _writing = false;
            if (!IsDisposed)
            {
                UpdateProfileEditing();
                if (_card.Visible) focusField.Input.Focus();
            }
        }
    }

    private async void LoadProfile() => await LoadProfileAsync();

    private async Task OpenPasswordDialogAsync()
    {
        if (IsWriting || _profile is not { } profile) return;

        using var dialog = new ChangePasswordDialog(_auth, profile.Session, profile.Version);
        switch (dialog.ShowDialog(_shell))
        {
            case DialogResult.OK:
                _profile = profile with { Version = dialog.UpdatedVersion };
                _currentPassword.Input.Clear();
                _shell.ShowSuccess(Strings.PasswordChanged);
                break;
            case DialogResult.Retry:
                if (_pendingDraft is null && HasUnsavedChanges)
                {
                    _pendingDraft = ProfileDraft.Capture(profile.Session.DisplayName, profile.PhoneNumber,
                        _name.Value, _phone.Value, _photo.Change);
                }
                _currentPassword.Input.Clear();
                _currentPassword.SetError(null);
                await LoadProfileAsync();
                break;
        }
    }

    private async Task LoadProfileAsync()
    {
        _loadingProfile = true;
        _profile = null;
        _card.Hide();
        _security.Hide();
        _unavailable.Hide();
        _loading.Begin();
        var error = Strings.DatabaseError;
        var outcome = await Dialogs.RunAsync(this, async () =>
        {
            var profile = await _auth.GetProfileAsync(_session, _lifetime.Token);
            if (!IsDisposed) Display(profile);
        }, message => error = message);
        if (IsDisposed) return;

        _loadingProfile = false;
        _loading.End();
        if (outcome == ActionOutcome.Succeeded)
        {
            UpdateProfileEditing();
            _card.Show();
            _security.Show();
            if (!_writing && _pendingDraft is null) _name.Input.Focus();
        }
        else
        {
            _unavailable.Display(outcome == ActionOutcome.Stale ? Strings.ProfileUnavailable : error,
                Strings.StartupRetry, LoadProfile);
        }
    }

    private void ResolveDraft(bool reapply)
    {
        if (_pendingDraft is not { } draft) return;
        _pendingDraft = null;
        if (reapply && _profile is { } profile)
        {
            var edits = draft.ApplyTo(profile.Session.DisplayName, profile.PhoneNumber);
            _name.Input.Text = edits.DisplayName;
            _phone.Input.Text = edits.PhoneNumber;
            if (edits.PhotoChange is not null) _photo.SetChange(edits.PhotoChange);
        }
        UpdateProfileEditing();
    }

    private void UpdateProfileEditing()
    {
        var reviewing = _pendingDraft is not null;
        _draftReview.Visible = reviewing;
        _name.Input.ReadOnly = _writing || reviewing;
        _phone.Input.ReadOnly = _writing || reviewing;
        _currentPassword.Input.ReadOnly = _writing || reviewing;
        _photo.Enabled = !_writing && !reviewing;
        UpdateSaveButton();
    }

    private void Display(StaffProfile profile)
    {
        _profile = profile;
        _photo.DisplaySavedPhoto(profile.Photo);
        _name.Input.Text = profile.Session.DisplayName;
        _name.SetError(null);
        _phone.Input.Text = profile.PhoneNumber;
        _phone.SetError(null);
        UpdatePhoneFields();
        _createdAt.Input.Text = Format.Date(profile.CreatedAt.ToLocalTime());
        _updateSession(profile.Session);
        UpdateSaveButton();
    }

    private void UpdateSaveButton() => _save.Enabled = !IsWriting && _pendingDraft is null && HasUnsavedChanges;

    private void UpdatePhoneFields()
    {
        var requiresPassword = _profile?.RequiresCurrentPassword(_phone.Value) == true;
        _currentPassword.Visible = requiresPassword;
        if (!requiresPassword)
        {
            _currentPassword.Input.Clear();
            _currentPassword.SetError(null);
        }
        UpdateSaveButton();
    }

    private static TextField ReadOnlyField(string label)
    {
        var field = new TextField(label, null, int.MaxValue, required: false);
        field.Input.ReadOnly = true;
        field.Input.TabStop = false;
        field.Input.RightToLeft = RightToLeft.No;
        field.Input.TextAlign = HorizontalAlignment.Right;
        return field;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
