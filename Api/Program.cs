using Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register Clean Architecture infrastructure (EF Core, MediatR, FluentValidation)
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Automatically apply migrations/create database for development
    using var scope = app.Services.CreateScope();
    var context =
        scope.ServiceProvider.GetRequiredService<Api.Infrastructure.Data.ApplicationDbContext>();
    context.Database.EnsureDeleted();
    context.Database.EnsureCreated();
    Api.Infrastructure.Data.DbSeeder.Seed(context);
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public class ApiMarker { }
