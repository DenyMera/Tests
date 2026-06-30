using Api.Application.Features.Users;
using Api.Tests.Factories;
using Api.Tests.Setup;
using NUnit.Framework;
using Shouldly;
using System.Net;
using System.Net.Http.Json;

namespace Api.Tests.Features.Users;

[TestFixture]
public class GetUserTests : FeatureTestBase
{
    [Test]
    public async Task GetUser_ShouldReturnUser_WhenUserExists()
    {
        // Arrange
        var command = UserFactory.CreateFakeCommand();
        var userId = await Sender.Send(command);

        // Act - Simulate dispatching query through MediatR
        var query = new GetUser.Query(userId);
        var result = await Sender.Send(query);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(userId);
        result.FirstName.ShouldBe(command.FirstName);
        result.LastName.ShouldBe(command.LastName);
        result.Email.ShouldBe(command.Email);
    }

    [Test]
    public async Task GetUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act - Call API Controller via HTTP
        var response = await Client.GetAsync($"/api/users/{nonExistentId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetUser_ShouldReturnNotFound_WhenUserIdIsEmpty()
    {
        // Arrange
        var emptyId = Guid.Empty;

        // Act - Call API Controller via HTTP
        var response = await Client.GetAsync($"/api/users/{emptyId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
