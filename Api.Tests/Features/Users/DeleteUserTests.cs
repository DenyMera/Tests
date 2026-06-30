using System.Net;
using System.Net.Http.Json;
using Api.Application.Features.Users;
using Api.Infrastructure.Data;
using Api.Tests.Factories;
using Api.Tests.Setup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shouldly;

namespace Api.Tests.Features.Users;

[TestFixture]
public class DeleteUserTests : FeatureTestBase
{
    [Test]
    public async Task DeleteUser_ShouldSoftDeleteUser_WhenUserExists()
    {
        // Arrange - Create a user
        var command = UserFactory.CreateFakeCommand();
        var userId = await Sender.Send(command);

        // Act - Call DELETE endpoint
        var response = await Client.DeleteAsync($"/api/users/{userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify the database record itself still exists (Soft delete)
        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            // Ignore query filter to check if the record is physically present
            var userInDb = await context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId);

            userInDb.ShouldNotBeNull();
            userInDb.IsDeleted.ShouldBeTrue();
        }

        // Verify that queries respect the query filter and return null/NotFound
        var getResponse = await Client.GetAsync($"/api/users/{userId}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Verify that List query doesn't return the deleted user
        var listResponse = await Client.GetFromJsonAsync<ListUsers.Response>(
            "/api/users?page=1&pageSize=5"
        );
        listResponse.ShouldNotBeNull();
        listResponse.TotalCount.ShouldBe(0);
        listResponse.Items.ShouldBeEmpty();
    }

    [Test]
    public async Task DeleteUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await Client.DeleteAsync($"/api/users/{nonExistentId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
