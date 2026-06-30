using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vogen;

namespace Api.Application.Features.Users;

public static class UpdateUser
{
    public record Command(Guid Id, string FirstName, string LastName, string Email) : IRequest;

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.Email)
                .NotEmpty()
                .Must(email =>
                {
                    try
                    {
                        Email.From(email);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                })
                .WithMessage("El formato del correo electrónico es inválido.");
        }
    }

    internal sealed class Handler : IRequestHandler<Command>
    {
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task Handle(Command request, CancellationToken cancellationToken)
        {
            var user = await _context.Users.FirstOrDefaultAsync(
                u => u.Id == request.Id,
                cancellationToken
            );
            if (user is null)
            {
                throw new KeyNotFoundException("Usuario no encontrado.");
            }

            var email = Email.From(request.Email);

            // Check email uniqueness if email has changed
            if (user.Email != email)
            {
                var emailExists = await _context.Users.AnyAsync(
                    u => u.Email == email,
                    cancellationToken
                );
                if (emailExists)
                {
                    throw new InvalidOperationException(
                        "El correo electrónico ya está registrado por otro usuario."
                    );
                }
            }

            user.Update(request.FirstName, request.LastName, email);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}

[ApiController]
public class UpdateUserController : ControllerBase
{
    private readonly ISender _sender;

    public UpdateUserController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPut("api/users/{id:guid}")]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateUser.Command command
    )
    {
        if (id != command.Id)
        {
            return BadRequest(new { error = "El ID de la ruta no coincide con el ID del cuerpo." });
        }

        try
        {
            await _sender.Send(command);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (ValueObjectValidationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
