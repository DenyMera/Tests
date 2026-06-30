using Api.Application.Features.Users;
using Api.Infrastructure.Data;
using Api.Tests.Factories;
using Api.Tests.Setup;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shouldly;
using System.Net;
using System.Net.Http.Json;

namespace Api.Tests.Features.Users;

[TestFixture]
public class UsersTests : FeatureTestBase
{
    [Test]
    public async Task CreateUser_ShouldCreateUserInDatabase_WhenRequestIsValid()
    {
        // Arrange
        var command = UserFactory.CreateFakeCommand();

        // Act - Simulate the request through the MediatR pipeline
        var userId = await Sender.Send(command);

        // Assert - Verify database state using Shouldly
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await context.Users.FindAsync(userId);

        user.ShouldNotBeNull();
        user.FirstName.ShouldBe(command.FirstName);
        user.LastName.ShouldBe(command.LastName);
        user.Email.Value.ShouldBe(command.Email);
    }

    [Test]
    public async Task CreateUser_ShouldThrowException_WhenEmailIsDuplicate()
    {
        // Arrange
        var email = "duplicate@example.com";
        var command1 = UserFactory.CreateFakeCommand(email);
        await Sender.Send(command1);

        var command2 = UserFactory.CreateFakeCommand(email);

        // Act & Assert using Shouldly
        await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command2);
        });
    }

    [Test]
    public async Task ListUsers_ShouldReturnBadRequest_WhenPaginationParametersAreInvalid()
    {
        // Act - Call MVC endpoint using HTTP client
        var response = await Client.GetAsync("/api/users?page=0&pageSize=10");

        // Assert using Shouldly
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ListUsers_ShouldReturnPaginatedUsers_WhenParametersAreValid()
    {
        // Arrange - Seed some users using our Factory
        var user1 = UserFactory.CreateFakeCommand();
        var user2 = UserFactory.CreateFakeCommand();
        await Sender.Send(user1);
        await Sender.Send(user2);

        // Act - Call using MVC client
        var response = await Client.GetFromJsonAsync<ListUsers.Response>("/api/users?page=1&pageSize=5");

        // Assert using Shouldly
        response.ShouldNotBeNull();
        response.TotalCount.ShouldBe(2);
        response.Items.Count.ShouldBe(2);

        // Sort locally to match the deterministic ordering (OrderBy FirstName) in the list query
        var orderedCommands = new[] { user1, user2 }.OrderBy(u => u.FirstName).ToList();
        response.Items[0].Email.ShouldBe(orderedCommands[0].Email);
        response.Items[1].Email.ShouldBe(orderedCommands[1].Email);
    }
}
