using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject<string>]
public partial struct Currency
{
    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 3)
        {
            return Validation.Invalid("Currency must be exactly 3 characters.");
        }
        return Validation.Ok;
    }
}
