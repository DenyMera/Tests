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
public class CreateUserTests : FeatureTestBase
{
    [Test]
    public async Task CreateUser_ShouldCreateUserInDatabase_WhenRequestIsValid()
    {
        // Arrange
        var command = UserFactory.CreateFakeCommand();

        // Act - Dispatch via MediatR pipeline
        var userId = await Sender.Send(command);

        // Assert - Database state verification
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

        // Act & Assert - Expecting InvalidOperationException
        await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command2);
        });
    }

    [Test]
    public async Task CreateUser_ShouldReturnConflict_WhenEmailIsDuplicateViaHttp()
    {
        // Arrange
        var email = "duplicate.http@example.com";
        var command1 = UserFactory.CreateFakeCommand(email);
        await Sender.Send(command1);

        var command2 = UserFactory.CreateFakeCommand(email);

        // Act
        var response = await Client.PostAsJsonAsync("/api/users", command2);

        // Assert - Api should map InvalidOperationException to 409 Conflict
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    [TestCase("", "Pérez", "juan@example.com")] // Empty FirstName
    [TestCase("Juan", "", "juan@example.com")] // Empty LastName
    [TestCase("Juan", "Pérez", "")] // Empty Email
    [TestCase("Juan", "Pérez", "invalid-email")] // Invalid Email Format
    public async Task CreateUser_ShouldFailValidation_WhenRequiredFieldsAreInvalid(
        string firstName,
        string lastName,
        string email
    )
    {
        // Arrange
        var command = new CreateUser.Command(firstName, lastName, email);
        var validator = new CreateUser.Validator();

        // Act
        var validationResult = await validator.ValidateAsync(command);

        // Assert
        validationResult.IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task CreateUser_ShouldFailValidation_WhenFirstNameIsTooLong()
    {
        // Arrange - FirstName exceeds 50 chars
        var longFirstName = new string('A', 51);
        var command = new CreateUser.Command(longFirstName, "Pérez", "juan@example.com");
        var validator = new CreateUser.Validator();

        // Act
        var validationResult = await validator.ValidateAsync(command);

        // Assert
        validationResult.IsValid.ShouldBeFalse();
        validationResult
            .Errors.Any(e => e.PropertyName == nameof(CreateUser.Command.FirstName))
            .ShouldBeTrue();
    }
}
