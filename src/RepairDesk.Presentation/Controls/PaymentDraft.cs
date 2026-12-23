namespace RepairDesk.Presentation.Controls;

internal sealed class PaymentDraft
{
    private string _suggested = "";

    private string? _typed;

    public string Text
    {
        get => _typed ?? _suggested;
        set => _typed = value == _suggested ? null : value;
    }

    public bool HasChanges => _typed is not null;

    public void Refresh(decimal? outstanding)
    {
        _suggested = outstanding is { } balance ? Format.Input(balance) : "";
        if (outstanding is null) Reset();
    }

    public void Reset() => _typed = null;
}
