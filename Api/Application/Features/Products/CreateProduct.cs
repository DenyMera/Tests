using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Vogen;

namespace Api.Application.Features.Products;

public static class CreateProduct
{
    public record Command(string Name, string Sku, decimal PriceAmount, string PriceCurrency)
        : IRequest<Guid>;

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
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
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
}

[ApiController]
public class CreateProductController : ControllerBase
{
    private readonly ISender _sender;

    public CreateProductController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("api/products")]
    public async Task<IActionResult> Create([FromBody] CreateProduct.Command command)
    {
        try
        {
            var result = await _sender.Send(command);
            return CreatedAtRoute("GetProduct", new { id = result }, result);
        }
        catch (ValueObjectValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
