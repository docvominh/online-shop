using Microsoft.AspNetCore.Identity;

namespace Identity.Api.Domain;

// Signs in with email + password; the email is also the user name.
public sealed class AppUser : IdentityUser
{
    public AppUser(string email, string firstName, string? lastName, DateTimeOffset createdOn) : base(email)
    {
        Email = email;
        FirstName = firstName.Trim();
        LastName = lastName?.Trim();
        DisplayName = $"{FirstName} {LastName}".Trim();
        CreatedOn = createdOn;
    }

    public string FirstName { get; private set; }

    public string? LastName { get; private set; }

    // Shown in the store and sent as the access token's name claim.
    public string DisplayName { get; private set; }

    public DateTimeOffset CreatedOn { get; private init; }
}
