namespace Api.Infrastructure.Api;

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
