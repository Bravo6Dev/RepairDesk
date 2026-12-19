using System.Globalization;
using RepairDesk.Business;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal sealed class ProfilePhotoField : FlowLayoutPanel
{
    private readonly AntdUI.Avatar _preview = new()
    {
        Round = true, Size = new Size(80, 80), BackColor = Theme.Colors.Brown100,
        ForeColor = Theme.Colors.TextPrimary, Font = Theme.Type.PageTitle,
        AccessibleName = Strings.ProfilePhoto, TabStop = false,
        Margin = new Padding(0, 0, Theme.Space.Md, 0),
    };
    private readonly AntdUI.Button _choose = Buttons.Default(Strings.ChooseProfilePhoto, Theme.Sizes.ButtonWide);
    private readonly AntdUI.Button _remove = Buttons.DangerText(Strings.RemoveProfilePhoto);
    private bool _hasSavedPhoto;

    public ProfilePhotoField()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Dock = DockStyle.Top;
        RightToLeft = RightToLeft.Yes;
        Margin = new Padding(0, 0, 0, Theme.Space.Lg);
        _choose.Margin = _remove.Margin = new Padding(Theme.Space.Xs, Theme.Space.Xl, Theme.Space.Xs, 0);
        Controls.AddRange([_preview, _choose, _remove]);
        _choose.Click += async (_, _) => await ChooseAsync();
        _remove.Click += (_, _) => SetChange(_hasSavedPhoto ? ProfilePhotoChange.Remove : null);
        UpdateButtons();
    }

    public event EventHandler? Changed;
    public ProfilePhotoChange? Change { get; private set; }
    public bool IsSelecting { get; private set; }

    public void DisplaySavedPhoto(byte[]? bytes)
    {
        Change = null;
        _hasSavedPhoto = bytes is not null;
        DisplayPhoto(bytes);
    }

    public void DisplayInitials(string name)
    {
        string[] words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        _preview.Text = string.Concat(words.Take(2).Select(word => StringInfo.GetNextTextElement(word)));
    }

    private async Task ChooseAsync()
    {
        if (IsSelecting) return;
        using var dialog = new OpenFileDialog
        {
            Title = Strings.ChooseProfilePhoto, Filter = Strings.ProfilePhotoFileFilter,
            CheckFileExists = true, RestoreDirectory = true,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var path = dialog.FileName;

        IsSelecting = true;
        UpdateButtons();
        Changed?.Invoke(this, EventArgs.Empty);
        try
        {
            await Dialogs.RunAsync(this, async () =>
            {
                var selected = await Task.Run(() =>
                {
                    try
                    {
                        using var stream = File.OpenRead(path);
                        return ProfilePhotoChange.FromImage(stream);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        throw new BusinessRuleException(Strings.ReadProfilePhotoFailed);
                    }
                });
                if (!IsDisposed) SetChange(selected);
            }, message =>
            {
                if (!IsDisposed) Dialogs.Error(this, message);
            });
        }
        finally
        {
            IsSelecting = false;
            if (!IsDisposed)
            {
                UpdateButtons();
                Changed?.Invoke(this, EventArgs.Empty);
                _choose.Focus();
            }
        }
    }

    private void SetChange(ProfilePhotoChange? change)
    {
        Change = change;
        DisplayPhoto(change?.GetPhotoBytes());
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void DisplayPhoto(byte[]? bytes)
    {
        Bitmap? bitmap = null;
        if (bytes is not null)
        {
            using var stream = new MemoryStream(bytes);
            using var original = Image.FromStream(stream);
            bitmap = new Bitmap(original);
        }

        var previous = _preview.Image;
        _preview.Image = bitmap;
        previous?.Dispose();
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var hasPhoto = _preview.Image is not null;
        _choose.Text = hasPhoto ? Strings.ReplaceProfilePhoto : Strings.ChooseProfilePhoto;
        _choose.Enabled = !IsSelecting;
        _remove.Enabled = !IsSelecting && hasPhoto;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            var image = _preview.Image;
            _preview.Image = null;
            image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
