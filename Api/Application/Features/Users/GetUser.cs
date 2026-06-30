using Api.Application.Abstractions.Data;
using Api.Infrastructure.Api;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Users;

public static class GetUser
{
    public record Query(Guid Id) : IRequest<Response?>;

    public record Response(Guid Id, string FirstName, string LastName, string Email);

    internal sealed class Handler : IRequestHandler<Query, Response?>
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Response?> Handle(Query request, CancellationToken cancellationToken)
        {
            return await _context.Users
                .Where(u => u.Id == request.Id)
                .Select(u => new Response(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email.Value
                ))
                .FirstOrDefaultAsync(cancellationToken);
        }
    }

    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/users/{id:guid}", async (Guid id, ISender sender) =>
            {
                var result = await sender.Send(new Query(id));
                return result is null ? Results.NotFound() : Results.Ok(result);
            })
            .WithName("GetUser");
        }
    }
}
