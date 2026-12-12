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

    /// <summary>Money fits <c>numeric(12,3)</c>: not negative, at most 3 decimals, below 10^9.</summary>
    public static decimal Money(decimal value, string parameter)
    {
        if (value < 0 || value >= 1_000_000_000m || decimal.Round(value, 3) != value)
        {
            throw new ArgumentException("Must be a non-negative amount with at most 3 decimals.", parameter);
        }

        return value;
    }
}
