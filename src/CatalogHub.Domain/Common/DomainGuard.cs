using System.Runtime.CompilerServices;

internal static class DomainGuard
{
    public static Guid RequiredGuid(Guid value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if(value == Guid.Empty)
        {
            throw new ArgumentException($"The {paramName} is required and cannot be empty", paramName);
        }

        return value;
    }

    public static string RequiredString(string value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if(string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"The {paramName} is required and cannot be null or whitespace", paramName);
        }

        EnsureNoNullCharacters(value, paramName);

        return value;
    }

    public static DateTime RequiredUtc(DateTime value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if(value == default || value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException( $"The {paramName} must be a valid UTC timestamp", paramName);
        }

        return value;
    }

    public static void EnsureMaxLength(string? value, int maxLength, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if(value is not null && value.Length > maxLength)
        {
            throw new ArgumentException($"The {paramName} exceeds the maximum length of {maxLength}", paramName);
        }
    }

    public static void EnsureNoNullCharacters(string? value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if(value is not null && value.Contains('\0'))
        {
            throw new ArgumentException($"The {paramName} contains null characters, which are not allowed", paramName);
        }
    }
}
