using Api.Infrastructure.Data;
using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Api.Tests.Setup;

public abstract class FeatureTestBase
{
    protected WebApplicationFactory<ApiMarker> Factory => TestInitializer.Factory!;
    protected HttpClient Client { get; private set; } = null!;
    protected ISender Sender { get; private set; } = null!;
    protected IServiceScope TestScope { get; private set; } = null!;

    [SetUp]
    public async Task SetUp()
    {
        // Re-use the shared HttpClient
        Client = Factory.CreateClient();

        // Configure a new service scope for MediatR queries/commands
        TestScope = Factory.Services.CreateScope();
        Sender = TestScope.ServiceProvider.GetRequiredService<ISender>();

        // Clear ADO.NET connection pools to avoid active locking on SQL Server database
        Microsoft.Data.SqlClient.SqlConnection.ClearAllPools();

        // Recreate the database cleanly before every test
        var dbContext = TestScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();
    }

    [TearDown]
    public void TearDown()
    {
        TestScope.Dispose();
        Client.Dispose();
    }
}
