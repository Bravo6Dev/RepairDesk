using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Controls;

internal class ShellPage : UserControl
{
    private readonly Dictionary<Keys, Action> _shortcuts = new();
    private readonly ToolTip _tips = new();

    protected void BindListShortcuts(TextBox search, DataGridView grid, AntdUI.Button refresh,
        AntdUI.Button create, AntdUI.Button open, AntdUI.Button? delete = null)
    {
        BindListShortcuts(search, grid, create, open);
        Bind(Keys.F5, refresh);
        if (delete != null) Bind(Keys.Delete, delete);
    }

    protected void BindListShortcuts(TextBox search, DataGridView grid, AntdUI.Button create, AntdUI.Button open)
    {
        BindListShortcuts(search, grid, create, () =>
        {
            if (open.Enabled && open.Visible) open.PerformClick();
        });
        _tips.SetToolTip(open, $"{open.Text} ({Keys.Enter})");
    }

    protected void BindListShortcuts(TextBox search, DataGridView grid, AntdUI.Button create, Action open)
    {
        _shortcuts[Keys.Control | Keys.F] = () => { search.Focus(); search.SelectAll(); };
        _tips.SetToolTip(search, "Ctrl+F");
        Bind(Keys.Control | Keys.N, create);
        _shortcuts[Keys.Enter] = open;

        // A grid can consume Enter and Delete as input keys before the form sees a command.
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyData is Keys.Enter or Keys.Delete && HandleShortcut(e.KeyData))
                e.SuppressKeyPress = true;
        };
    }

    protected void Bind(Keys keys, AntdUI.Button button)
    {
        _shortcuts[keys] = () =>
        {
            if (button.Enabled && button.Visible) button.PerformClick();
        };
        _tips.SetToolTip(button, $"{button.Text} ({new KeysConverter().ConvertToString(keys)})");
    }

    public virtual bool HandleShortcut(Keys keys)
    {
        if (keys is Keys.Enter or Keys.Delete && ActiveControl is not DataGridView { Focused: true }) return false;
        if (!_shortcuts.TryGetValue(keys, out var action)) return false;
        action();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tips.Dispose();
        base.Dispose(disposing);
    }

    public virtual void OnReturned() { }

    public virtual bool IsWriting => false;
    protected virtual bool HasUnsavedChanges => false;
    /// <summary>False when the changes must be committed by their own button, so leaving only offers to discard them.</summary>
    protected virtual bool CanSaveChanges => true;
    protected virtual Task<bool> SaveChangesAsync() => Task.FromResult(false);
    protected virtual void DiscardChanges() { }

    public async Task<bool> CanLeaveAsync()
    {
        if (IsWriting) return false;
        if (!HasUnsavedChanges) return true;

        var save = new TaskDialogButton(Strings.Save);
        var discard = new TaskDialogButton(Strings.Discard);
        var stay = new TaskDialogButton(Strings.Stay);
        var page = new TaskDialogPage
        {
            Caption = Strings.AppTitle,
            Heading = Strings.UnsavedChanges,
            RightToLeftLayout = true,
            AllowCancel = true,
            Buttons = { discard, stay },
            DefaultButton = stay,
        };
        if (CanSaveChanges) page.Buttons.Insert(0, save);
        var choice = TaskDialog.ShowDialog(this, page);
        if (choice == discard)
        {
            // A pushed page can later return to this instance.
            DiscardChanges();
            return true;
        }

        return choice == save && await SaveChangesAsync();
    }
}
