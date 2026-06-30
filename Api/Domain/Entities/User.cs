using Api.Domain.Common;
using Api.Domain.ValueObjects;

namespace Api.Domain.Entities;

public class User : Entity
{
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public Email Email { get; private set; }
    public bool IsDeleted { get; private set; }

    // Required by EF Core
    private User()
        : base() { }

    private User(Guid id, string firstName, string lastName, Email email)
        : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        IsDeleted = false;
    }

    public static User Create(string firstName, string lastName, Email email)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("First name cannot be empty", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));
        }

        return new User(Guid.NewGuid(), firstName, lastName, email);
    }

    public void Update(string firstName, string lastName, Email email)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("First name cannot be empty", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Last name cannot be empty", nameof(lastName));
        }

        FirstName = firstName;
        LastName = lastName;
        Email = email;
    }

    public void Delete()
    {
        IsDeleted = true;
    }
}
