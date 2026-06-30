using Api.Application.Abstractions.Data;
using Api.Infrastructure.Api;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Users;

public static class ListUsers
{
    public record Query(int Page = 1, int PageSize = 10) : IRequest<Response>;

    public record Response(List<UserDto> Items, int TotalCount);

    public record UserDto(Guid Id, string FirstName, string LastName, string Email);

    internal sealed class Handler : IRequestHandler<Query, Response>
    {
        private readonly IApplicationDbContext _context;

        public Handler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Response> Handle(Query request, CancellationToken cancellationToken)
        {
            var query = _context.Users.AsNoTracking();

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(u => new UserDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email.Value
                ))
                .ToListAsync(cancellationToken);

            return new Response(items, totalCount);
        }
    }

    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/users", async (int? page, int? pageSize, ISender sender) =>
            {
                var query = new Query(page ?? 1, pageSize ?? 10);
                var result = await sender.Send(query);
                return Results.Ok(result);
            })
            .WithName("ListUsers");
        }
    }
}
