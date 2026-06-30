using System.Net;
using System.Net.Http.Json;
using Api.Application.Features.Users;
using Api.Infrastructure.Data;
using Api.Tests.Factories;
using Api.Tests.Setup;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shouldly;

namespace Api.Tests.Features.Users;

[TestFixture]
public class UpdateUserTests : FeatureTestBase
{
    [Test]
    public async Task UpdateUser_ShouldUpdateUserInDatabase_WhenRequestIsValid()
    {
        // Arrange
        var createCommand = UserFactory.CreateFakeCommand();
        var userId = await Sender.Send(createCommand);

        var updateCommand = new UpdateUser.Command(
            userId,
            "Lionel",
            "Messi",
            "leo.messi@example.com"
        );

        // Act - Call PUT endpoint
        var response = await Client.PutAsJsonAsync($"/api/users/{userId}", updateCommand);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify DB updates
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await context.Users.FindAsync(userId);

        user.ShouldNotBeNull();
        user.FirstName.ShouldBe("Lionel");
        user.LastName.ShouldBe("Messi");
        user.Email.Value.ShouldBe("leo.messi@example.com");
    }

    [Test]
    public async Task UpdateUser_ShouldReturnNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        var updateCommand = new UpdateUser.Command(
            nonExistentId,
            "Lionel",
            "Messi",
            "leo.messi@example.com"
        );

        // Act
        var response = await Client.PutAsJsonAsync($"/api/users/{nonExistentId}", updateCommand);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task UpdateUser_ShouldReturnConflict_WhenEmailIsDuplicate()
    {
        // Arrange
        var command1 = UserFactory.CreateFakeCommand("user1@example.com");
        var userId1 = await Sender.Send(command1);

        var command2 = UserFactory.CreateFakeCommand("user2@example.com");
        var userId2 = await Sender.Send(command2);

        // Act - Attempt to update user2's email to user1's email
        var updateCommand = new UpdateUser.Command(
            userId2,
            command2.FirstName,
            command2.LastName,
            "user1@example.com"
        );
        var response = await Client.PutAsJsonAsync($"/api/users/{userId2}", updateCommand);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    [TestCase("", "Messi", "leo@example.com")]
    [TestCase("Lionel", "", "leo@example.com")]
    [TestCase("Lionel", "Messi", "")]
    [TestCase("Lionel", "Messi", "invalid-email")]
    public async Task UpdateUser_ShouldFailValidation_WhenFieldsAreInvalid(
        string firstName,
        string lastName,
        string email
    )
    {
        // Arrange
        var command = new UpdateUser.Command(Guid.NewGuid(), firstName, lastName, email);
        var validator = new UpdateUser.Validator();

        // Act
        var validationResult = await validator.ValidateAsync(command);

        // Assert
        validationResult.IsValid.ShouldBeFalse();
    }
}
