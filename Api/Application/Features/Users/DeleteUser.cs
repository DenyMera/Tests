using Api.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Users;

public static class DeleteUser
{
    public record Command(Guid Id) : IRequest;

    internal sealed class Handler : IRequestHandler<Command>
    {
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task Handle(Command request, CancellationToken cancellationToken)
        {
            // Global query filters will automatically ignore soft-deleted users
            var user = await _context.Users.FirstOrDefaultAsync(
                u => u.Id == request.Id,
                cancellationToken
            );
            if (user is null)
            {
                throw new KeyNotFoundException("Usuario no encontrado.");
            }

            user.Delete();
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

[ApiController]
public class DeleteUserController : ControllerBase
{
    private readonly ISender _sender;

    public DeleteUserController(ISender sender)
    {
        _sender = sender;
    }

    [HttpDelete("api/users/{id:guid}")]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        try
        {
            await _sender.Send(new DeleteUser.Command(id));
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
