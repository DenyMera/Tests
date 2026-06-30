using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        // Map SKU using Property Converter (Vogen Sku)
        builder
            .Property(p => p.Sku)
            .HasConversion(sku => sku.Value, value => Sku.From(value))
            .HasMaxLength(10)
            .IsRequired();

        // Map Price (Money record containing Vogen structs) using OwnsOne
        builder.OwnsOne(
            p => p.Price,
            priceBuilder =>
            {
                priceBuilder
                    .Property(m => m.Amount)
                    .HasConversion(amount => amount.Value, value => MoneyAmount.From(value))
                    .HasColumnName("PriceAmount")
                    .HasPrecision(18, 2)
                    .IsRequired();

                priceBuilder
                    .Property(m => m.Currency)
                    .HasConversion(currency => currency.Value, value => Currency.From(value))
                    .HasColumnName("PriceCurrency")
                    .HasMaxLength(3)
                    .IsRequired();
            }
        );
    }
}
