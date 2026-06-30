using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.FirstName)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(u => u.LastName)
            .HasMaxLength(50)
            .IsRequired();

        // Map Email using Property Converter (string value)
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.Create(value)!)
            .HasMaxLength(150)
            .IsRequired();

        // Enforce unique email constraint in the database
        builder.HasIndex(u => u.Email)
            .IsUnique();
    }
}
