namespace RepairDesk.DataAccess.Entities;

/// <summary>Shared normalization/validation of human-entered text. Failures name the offending parameter.</summary>
internal static class Field
{
    public static string Required(string? value, int maxLength, string parameter)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Must be 1-{maxLength} characters.", parameter);
        }

        return trimmed;
    }

    public static string? Optional(string? value, int maxLength, string parameter)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Must be at most {maxLength} characters.", parameter);
        }

        return trimmed;
    }
}
