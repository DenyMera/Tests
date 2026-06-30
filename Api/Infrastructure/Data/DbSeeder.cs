using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Bogus;

namespace Api.Infrastructure.Data;

public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        if (!context.Products.Any())
        {
            var productFaker = new Faker<Product>()
                .CustomInstantiator(f => Product.Create(
                    f.Commerce.ProductName(),
                    Sku.From(f.Random.Replace("???-###-??").ToUpper()[..10]),
                    Money.Create(f.Random.Decimal(10, 2000), "USD")
                ));

            var fakeProducts = productFaker.Generate(20);
            context.Products.AddRange(fakeProducts);
        }

        if (!context.Users.Any())
        {
            var userFaker = new Faker<User>()
                .CustomInstantiator(f => User.Create(
                    f.Name.FirstName(),
                    f.Name.LastName(),
                    Email.From(f.Internet.Email())
                ));

            var fakeUsers = userFaker.Generate(20);
            context.Users.AddRange(fakeUsers);
        }

        context.SaveChanges();
    }
}
