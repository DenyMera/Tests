using Api.Domain.Common;
using Api.Domain.ValueObjects;

namespace Api.Domain.Entities;

public class Product : Entity
{
    public string Name { get; private set; } = string.Empty;
    public Sku Sku { get; private set; } = null!;
    public Money Price { get; private set; } = null!;

    // Required by EF Core
    private Product() : base()
    {
    }

    private Product(Guid id, string name, Sku sku, Money price) : base(id)
    {
        Name = name;
        Sku = sku;
        Price = price;
    }

    public static Product Create(string name, Sku sku, Money price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name cannot be empty", nameof(name));
        }

        return new Product(Guid.NewGuid(), name, sku, price);
    }

    public void Update(string name, Money price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name cannot be empty", nameof(name));
        }

        Name = name;
        Price = price;
    }
}
