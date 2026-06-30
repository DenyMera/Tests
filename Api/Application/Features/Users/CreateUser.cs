using Api.Application.Abstractions.Data;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Api.Infrastructure.Api;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Vogen;

namespace Api.Application.Features.Users;

public static class CreateUser
{
    public record Command(string FirstName, string LastName, string Email) : IRequest<Guid>;

    public class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.Email).NotEmpty().Must(email =>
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
            }).WithMessage("El formato del correo electrónico es inválido.");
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
            var email = Email.From(request.Email);

            // Check email uniqueness
            var emailExists = await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);
            if (emailExists)
            {
                throw new InvalidOperationException("El correo electrónico ya está registrado.");
            }

            var user = User.Create(request.FirstName, request.LastName, email);

            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);

            return user.Id;
        }
    }

    public class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/users", async (Command command, ISender sender) =>
            {
                try
                {
                    var result = await sender.Send(command);
                    return Results.Created($"/api/users/{result}", result);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = ex.Message });
                }
                catch (ValueObjectValidationException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { error = ex.Message });
                }
            })
            .WithName("CreateUser");
        }
    }
}
