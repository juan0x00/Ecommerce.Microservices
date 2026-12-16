using Ecommerce.SharedKernel;
using Ecommerce.Users.Application.Abstractions;
using Ecommerce.Users.Domain;
using MediatR;

namespace Ecommerce.Users.Application.Users;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<AuthResponse>>;

public sealed class LoginHandler(IUserRepository repository, IPasswordHasher passwordHasher, ITokenGenerator tokenGenerator)
    : IRequestHandler<LoginCommand, Result<AuthResponse>>
{
    public async Task<Result<AuthResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = User.NormalizeEmail(request.Email ?? string.Empty);
        var user = await repository.GetByEmailAsync(email, cancellationToken);

        // Mismo mensaje para usuario inexistente y contraseña incorrecta: no se revela qué falló.
        if (user is null || !passwordHasher.Verify(request.Password ?? string.Empty, user.PasswordHash))
        {
            return Result.Failure<AuthResponse>(Error.Validation("Credenciales inválidas."));
        }

        var token = tokenGenerator.Generate(user);
        return Result.Success(new AuthResponse(token.Token, token.ExpiresAtUtc, UserProfileDto.FromDomain(user)));
    }
}
