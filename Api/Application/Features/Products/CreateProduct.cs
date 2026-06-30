using Api.Application.Abstractions.Data;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Api.Infrastructure.Api;
using FluentValidation;
using MediatR;
using Vogen;

namespace Api.Application.Features.Products;

public static class CreateProduct
{
    public record Command(string Name, string Sku, decimal PriceAmount, string PriceCurrency) : IRequest<Guid>;

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Sku).NotEmpty().Length(10);
            RuleFor(x => x.PriceAmount).GreaterThanOrEqualTo(0);
            RuleFor(x => x.PriceCurrency).NotEmpty().Length(3);
        }
    }

    internal sealed class Handler : IRequestHandler<Command, Guid>
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
        {
            var sku = Sku.From(request.Sku);
            var money = Money.Create(request.PriceAmount, request.PriceCurrency);
            var product = Product.Create(request.Name, sku, money);

            _context.Products.Add(product);
            await _context.SaveChangesAsync(cancellationToken);

            return product.Id;
        }
    }

    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/products", async (Command command, ISender sender) =>
            {
                try
                {
                    var result = await sender.Send(command);
                    return Results.Created($"/api/products/{result}", result);
                }
                catch (ValueObjectValidationException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            })
            .WithName("CreateProduct");
        }
    }
}
