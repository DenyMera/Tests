using Api.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Api.Tests.Setup;

public abstract class FeatureTestBase
{
    protected WebApplicationFactory<ApiMarker> Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected ISender Sender { get; private set; } = null!;
    protected IServiceScope TestScope { get; private set; } = null!;

    [SetUp]
    public async Task SetUp()
    {
        // Initialize WebApplicationFactory pointing to the Aspire container connection string
        Factory = new WebApplicationFactory<ApiMarker>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:bd", TestInitializer.DbConnectionString);
            });

        Client = Factory.CreateClient();

        // Configure a new service scope for MediatR queries/commands
        TestScope = Factory.Services.CreateScope();
        Sender = TestScope.ServiceProvider.GetRequiredService<ISender>();

        // Recreate the database cleanly before every test (EnsureDeleted + EnsureCreated)
        var dbContext = TestScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public void TearDown()
    {
        TestScope.Dispose();
        Client.Dispose();
        Factory.Dispose();
    }
}
