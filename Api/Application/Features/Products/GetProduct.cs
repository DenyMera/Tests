using Api.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Products;

public static class GetProduct
{
    public record Query(Guid Id) : IRequest<Response?>;

    public record Response(
        Guid Id,
        string Name,
        string Sku,
        decimal PriceAmount,
        string PriceCurrency
    );

    internal sealed class Handler : IRequestHandler<Query, Response?>
    {
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Response?> Handle(Query request, CancellationToken cancellationToken)
        {
            return await _context
                .Products.Where(p => p.Id == request.Id)
                .Select(p => new Response(
                    p.Id,
                    p.Name,
                    p.Sku.Value,
                    p.Price.Amount.Value,
                    p.Price.Currency.Value
                ))
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}

[ApiController]
public class GetProductController : ControllerBase
{
    private readonly ISender _sender;

    public GetProductController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("api/products/{id:guid}", Name = "GetProduct")]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        var result = await _sender.Send(new GetProduct.Query(id));
        return result is null ? NotFound() : Ok(result);
    }
}
