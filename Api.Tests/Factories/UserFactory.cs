using Api.Application.Features.Users;
using Bogus;

namespace Api.Tests.Factories;

public static class UserFactory
{
    public static CreateUser.Command CreateFakeCommand(string? email = null)
    {
        var faker = new Faker();
        return new CreateUser.Command(
            faker.Name.FirstName(),
            faker.Name.LastName(),
            email ?? faker.Internet.Email()
        );
    }
}
