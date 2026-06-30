using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Features.Users;

public static class ListUsers
{
    public record Query(int Page = 1, int PageSize = 10) : IRequest<Response>;

    public record Response(List<UserDto> Items, int TotalCount);

    public record UserDto(Guid Id, string FirstName, string LastName, string Email);

    public class Validator : AbstractValidator<Query>
    {
        public Validator()
        {
            RuleFor(x => x.Page)
                .GreaterThan(0)
                .WithMessage("La página debe ser mayor a 0.");

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("El tamaño de página debe estar entre 1 y 100.");
        }
    }

    internal sealed class Handler : IRequestHandler<Query, Response>
    {
        private readonly ApplicationDbContext _context;

        public Handler(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Response> Handle(Query request, CancellationToken cancellationToken)
        {
            var query = _context.Users.AsNoTracking().OrderBy(u => u.FirstName);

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
}

[ApiController]
public class ListUsersController : ControllerBase
{
    private readonly ISender _sender;

    public ListUsersController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("api/users")]
    public async Task<IActionResult> List([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var query = new ListUsers.Query(page ?? 1, pageSize ?? 10);

        var validator = new ListUsers.Validator();
        var validationResult = await validator.ValidateAsync(query);

        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _sender.Send(query);
        return Ok(result);
    }
}
