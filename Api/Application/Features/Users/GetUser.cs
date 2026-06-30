using Api.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Users;

public static class GetUser
{
    public record Query(Guid Id) : IRequest<Response?>;

    public record Response(Guid Id, string FirstName, string LastName, string Email);

    internal sealed class Handler : IRequestHandler<Query, Response?>
    {
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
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
}

[ApiController]
public class GetUserController : ControllerBase
{
    private readonly ISender _sender;

    public GetUserController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("api/users/{id:guid}", Name = "GetUser")]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        var result = await _sender.Send(new GetUser.Query(id));
        return result is null ? NotFound() : Ok(result);
    }
}
