using Ecommerce.Users.Domain;

namespace Ecommerce.Users.Application.Users;

public sealed record UserProfileDto(Guid Id, string FullName, string Email, string Role, DateTime CreatedAtUtc)
{
    public static UserProfileDto FromDomain(User user) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.CreatedAtUtc);
}

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserProfileDto User);
