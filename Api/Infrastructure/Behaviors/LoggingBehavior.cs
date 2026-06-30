using MediatR;
using Microsoft.Extensions.Logging;

namespace Api.Infrastructure.Behaviors;

public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).FullName;
        _logger.LogInformation("Iniciando procesamiento de solicitud MediatR: {RequestName}", requestName);

        try
        {
            var response = await next();
            _logger.LogInformation("Procesamiento de solicitud MediatR completado con éxito: {RequestName}", requestName);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error durante el procesamiento de la solicitud MediatR: {RequestName}", requestName);
            throw;
        }
    }
}
