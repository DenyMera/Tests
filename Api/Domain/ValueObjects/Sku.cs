using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject<string>]
public partial struct Sku
{
    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 10)
        {
            return Validation.Invalid("Sku must be exactly 10 characters.");
        }
        return Validation.Ok;
    }
}
