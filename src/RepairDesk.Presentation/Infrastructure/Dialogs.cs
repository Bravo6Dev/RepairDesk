using RepairDesk.Business;

namespace RepairDesk.Presentation.Infrastructure;

/// <summary>How a guarded UI action ended.</summary>
internal enum ActionOutcome
{
    Succeeded,

    /// <summary>Rejected (validation, rule); the user can correct the input and retry.</summary>
    Rejected,

    /// <summary>The data changed under the user or vanished; what is on screen is stale and must be reloaded.</summary>
    Stale,
}

/// <summary>Arabic RTL message boxes and the guarded-action wrapper shared by the data forms.</summary>
internal static class Dialogs
{
    private const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

    public static void Error(IWin32Window? owner, string text) =>
        MessageBox.Show(owner, text, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, Rtl);

    public static void Info(IWin32Window? owner, string text) =>
        MessageBox.Show(owner, text, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, Rtl);

    public static bool Confirm(IWin32Window? owner, string text) =>
        MessageBox.Show(owner, text, Strings.AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, Rtl)
        == DialogResult.Yes;

    /// <summary>
    /// Runs a service call, showing Arabic feedback for business and database failures. Never retries blindly.
    /// Cancellation is reported as <see cref="ActionOutcome.Rejected"/> without a message.
    /// </summary>
    public static async Task<ActionOutcome> RunAsync(IWin32Window owner, Func<Task> action,
        Action<string>? inlineError = null, Func<BusinessRuleException, bool>? fieldError = null)
    {
        void Reject(string message)
        {
            if (inlineError != null) inlineError(message);
            else Error(owner, message);
        }

        try
        {
            await action();
            return ActionOutcome.Succeeded;
        }
        catch (OperationCanceledException)
        {
            return ActionOutcome.Rejected;
        }
        catch (BusinessRuleException ex)
        {
            if (ex.Code is BusinessRuleCode.ConcurrencyConflict or BusinessRuleCode.NotFound)
            {
                if (owner is not Control { IsDisposed: true }) Error(owner, ex.Message);
                return ActionOutcome.Stale;
            }
            if (fieldError?.Invoke(ex) != true) Reject(ex.Message);
            return ActionOutcome.Rejected;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("ui action", ex);
            Reject(FailureLog.IsDatabaseFailure(ex) ? Strings.DatabaseError : Strings.UnexpectedError);
            return ActionOutcome.Rejected;
        }
    }
}
