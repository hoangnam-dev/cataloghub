using System.Globalization;

namespace CatalogHub.Api.Http;

internal static class EntityTag
{
    public const string IfMatchHeader = "If-Match";

    public static string Format(long version)
    {
        return $"\"{version.ToString(CultureInfo.InvariantCulture)}\"";
    }

    public static bool TryParse(string? value, out long version)
    {
        version = 0;

        if(string.IsNullOrEmpty(value) || value.Length < 3)
        {
            return false;
        }

        if(value[0] != '"' || value[value.Length - 1] != '"')
        {
            return false;
        }

        var digits = value.AsSpan(1, value.Length - 2);

        if(digits.Length > 1 && digits[0] == '0')
        {
            return false;
        }

        if(digits.ContainsAnyExceptInRange('0', '9'))
        {
            return false;
        }

        return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out version);
    }
}