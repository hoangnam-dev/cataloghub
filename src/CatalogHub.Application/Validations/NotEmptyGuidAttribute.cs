using System.ComponentModel.DataAnnotations;

namespace CatalogHub.Application.Validations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotEmptyGuidAttribute : ValidationAttribute
{
    public NotEmptyGuidAttribute() : base("The {0} field cannot be an empty GUID")
    {
    }

    public override bool IsValid(object? value)
    {
        if(value is null) return true;

        return value is Guid guid && guid != Guid.Empty;
    }
}