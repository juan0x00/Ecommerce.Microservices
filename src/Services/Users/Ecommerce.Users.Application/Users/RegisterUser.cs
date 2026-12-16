using Ecommerce.SharedKernel;
using Ecommerce.Users.Application.Abstractions;
using Ecommerce.Users.Domain;
using MediatR;

namespace Ecommerce.Users.Application.Users;

public sealed record RegisterUserCommand(string FullName, string Email, string Password) : IRequest<Result<Guid>>;

public sealed class RegisterUserHandler(IUserRepository repository, IPasswordHasher passwordHasher)
    : IRequestHandler<RegisterUserCommand, Result<Guid>>
{
    private const int MinimumPasswordLength = 8;

    public async Task<Result<Guid>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinimumPasswordLength)
        {
            return Result.Failure<Guid>(Error.Validation($"La contraseña debe tener al menos {MinimumPasswordLength} caracteres."));
        }

        var email = User.NormalizeEmail(request.Email ?? string.Empty);
        if (await repository.ExistsAsync(email, cancellationToken))
        {
            return Result.Failure<Guid>(Error.Conflict("Ya existe un usuario registrado con ese correo."));
        }

        try
        {
            var user = User.Create(request.FullName, email, passwordHasher.Hash(request.Password));
            await repository.AddAsync(user, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            return Result.Success(user.Id);
        }
        catch (DomainException ex)
        {
            return Result.Failure<Guid>(Error.Validation(ex.Message));
        }
    }
}
