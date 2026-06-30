using Api.Infrastructure.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Api.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString =
            configuration.GetConnectionString("bd")
            ?? configuration.GetConnectionString("Database");

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (
                connectionString != null
                && (
                    connectionString.Contains("Server=")
                    || connectionString.Contains("Host=")
                    || connectionString.Contains("Database=")
                )
            )
            {
                options.UseSqlServer(
                    connectionString,
                    sqlOptions => sqlOptions.EnableRetryOnFailure()
                );
            }
            else
            {
                options.UseSqlite(connectionString ?? "Data Source=cleanarch.db");
            }
        });

        // 2. MediatR (CQRS)
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            cfg.AddOpenBehavior(typeof(Api.Infrastructure.Behaviors.LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(Api.Infrastructure.Behaviors.PerformanceBehavior<,>));
        });

        // 3. FluentValidation
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
