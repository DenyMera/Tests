using Api.Domain.Common;

namespace Api.Domain.ValueObjects;

public class Sku : ValueObject
{
    private const int DefaultLength = 10;

    public string Value { get; }

    private Sku(string value)
    {
        Value = value;
    }

    public static Sku? Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length != DefaultLength)
        {
            return null;
        }

        return new Sku(value);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
