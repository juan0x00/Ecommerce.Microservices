using Ecommerce.Users.Domain;

namespace Ecommerce.Users.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}

public sealed record AuthToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenGenerator
{
    AuthToken Generate(User user);
}
