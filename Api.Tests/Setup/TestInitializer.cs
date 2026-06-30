using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

[assembly: NonParallelizable]

namespace Api.Tests;

[SetUpFixture]
public class TestInitializer
{
    public static DistributedApplication? AspireApp { get; private set; }
    public static string? DbConnectionString { get; private set; }
    public static WebApplicationFactory<ApiMarker>? Factory { get; private set; }

    [OneTimeSetUp]
    public async Task GlobalSetUp()
    {
        // Programmatically spin up the SQL Server database container via Aspire AppHost
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Api_Tests_AppHost>();
        AspireApp = await appHost.BuildAsync();
        await AspireApp.StartAsync();

        // Get the runtime connection string for the "bd" SQL Server resource
        DbConnectionString = await AspireApp.GetConnectionStringAsync("bd");

        // Initialize a single shared WebApplicationFactory instance
        Factory = new WebApplicationFactory<ApiMarker>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:bd", DbConnectionString);
            });
    }

    [OneTimeTearDown]
    public async Task GlobalTearDown()
    {
        if (Factory is not null)
        {
            Factory.Dispose();
        }

        if (AspireApp is not null)
        {
            await AspireApp.DisposeAsync();
        }
    }
}
