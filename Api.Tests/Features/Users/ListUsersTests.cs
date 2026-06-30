using System.Net;
using System.Net.Http.Json;
using Api.Application.Features.Users;
using Api.Tests.Factories;
using Api.Tests.Setup;
using NUnit.Framework;
using Shouldly;

namespace Api.Tests.Features.Users;

[TestFixture]
public class ListUsersTests : FeatureTestBase
{
    [Test]
    public async Task ListUsers_ShouldReturnPaginatedUsers_WhenParametersAreValid()
    {
        // Arrange - Seed users
        var user1 = UserFactory.CreateFakeCommand();
        var user2 = UserFactory.CreateFakeCommand();
        await Sender.Send(user1);
        await Sender.Send(user2);

        // Act - Call using HTTP client
        var response = await Client.GetFromJsonAsync<ListUsers.Response>(
            "/api/users?page=1&pageSize=5"
        );

        // Assert
        response.ShouldNotBeNull();
        response.TotalCount.ShouldBe(2);
        response.Items.Count.ShouldBe(2);

        // Verify deterministic sorting (OrderBy FirstName)
        var orderedCommands = new[] { user1, user2 }.OrderBy(u => u.FirstName).ToList();
        response.Items[0].Email.ShouldBe(orderedCommands[0].Email);
        response.Items[1].Email.ShouldBe(orderedCommands[1].Email);
    }

    [Test]
    [TestCase(0, 10)] // Page is 0
    [TestCase(-1, 10)] // Page is negative
    [TestCase(1, 0)] // PageSize is 0
    [TestCase(1, -5)] // PageSize is negative
    [TestCase(1, 101)] // PageSize exceeds limit (100)
    public async Task ListUsers_ShouldReturnBadRequest_WhenPaginationParametersAreInvalid(
        int page,
        int pageSize
    )
    {
        // Act
        var response = await Client.GetAsync($"/api/users?page={page}&pageSize={pageSize}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ListUsers_ShouldReturnEmptyList_WhenNoUsersExist()
    {
        // Act
        var response = await Client.GetFromJsonAsync<ListUsers.Response>(
            "/api/users?page=1&pageSize=10"
        );

        // Assert
        response.ShouldNotBeNull();
        response.TotalCount.ShouldBe(0);
        response.Items.ShouldBeEmpty();
    }

    [Test]
    public async Task ListUsers_ShouldReturnEmptyList_WhenPageExceedsTotalCount()
    {
        // Arrange - Seed 2 users
        await Sender.Send(UserFactory.CreateFakeCommand());
        await Sender.Send(UserFactory.CreateFakeCommand());

        // Act - Request page 2 when page size is 10 (which has no items)
        var response = await Client.GetFromJsonAsync<ListUsers.Response>(
            "/api/users?page=2&pageSize=10"
        );

        // Assert
        response.ShouldNotBeNull();
        response.TotalCount.ShouldBe(2);
        response.Items.ShouldBeEmpty();
    }
}
