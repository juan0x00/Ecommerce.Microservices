using Ecommerce.SharedKernel;
using Ecommerce.Users.Application.Abstractions;
using MediatR;

namespace Ecommerce.Users.Application.Users;

public sealed record GetUserProfileQuery(Guid UserId) : IRequest<Result<UserProfileDto>>;

public sealed class GetUserProfileHandler(IUserRepository repository)
    : IRequestHandler<GetUserProfileQuery, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(GetUserProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(request.UserId, cancellationToken);
        return user is null
            ? Result.Failure<UserProfileDto>(Error.NotFound("Usuario no encontrado."))
            : Result.Success(UserProfileDto.FromDomain(user));
    }
}

public sealed record UpdateProfileCommand(Guid UserId, string FullName) : IRequest<Result<UserProfileDto>>;

public sealed class UpdateProfileHandler(IUserRepository repository)
    : IRequestHandler<UpdateProfileCommand, Result<UserProfileDto>>
{
    public async Task<Result<UserProfileDto>> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await repository.GetByIdAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result.Failure<UserProfileDto>(Error.NotFound("Usuario no encontrado."));
        }

        try
        {
            user.UpdateProfile(request.FullName);
        }
        catch (DomainException ex)
        {
            return Result.Failure<UserProfileDto>(Error.Validation(ex.Message));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(UserProfileDto.FromDomain(user));
    }
}
