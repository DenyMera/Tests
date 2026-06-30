namespace Api.Domain.ValueObjects;

public record Money(MoneyAmount Amount, Currency Currency)
{
    public static Money Create(decimal amount, string currency)
    {
        return new Money(MoneyAmount.From(amount), Currency.From(currency));
    }
}
