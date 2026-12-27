using System.ComponentModel.DataAnnotations;

namespace CatalogHub.Application.Validations;

public sealed class NoNullCharactersAttribute : ValidationAttribute
{
    public NoNullCharactersAttribute() : base("The {0} field cannot contain null characters.")
    {
    }

    public override bool IsValid(object? value)
    {
        return value is null || value is string text && !text.Contains('\0');

    }
}
