using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject<decimal>]
public partial struct MoneyAmount
{
    private static Validation Validate(decimal value)
    {
        if (value < 0)
        {
            return Validation.Invalid("Amount cannot be negative.");
        }
        return Validation.Ok;
    }
}
