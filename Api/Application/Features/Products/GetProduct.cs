using Api.Application.Abstractions.Data;
using Api.Infrastructure.Api;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Products;

public static class GetProduct
{
    public record Query(Guid Id) : IRequest<Response?>;

    public record Response(Guid Id, string Name, string Sku, decimal PriceAmount, string PriceCurrency);

    internal sealed class Handler : IRequestHandler<Query, Response?>
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Response?> Handle(Query request, CancellationToken cancellationToken)
        {
            return await _context.Products
                .Where(p => p.Id == request.Id)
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

    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/products/{id:guid}", async (Guid id, ISender sender) =>
            {
                var result = await sender.Send(new Query(id));
                return result is null ? Results.NotFound() : Results.Ok(result);
            })
            .WithName("GetProduct");
        }
    }
}
