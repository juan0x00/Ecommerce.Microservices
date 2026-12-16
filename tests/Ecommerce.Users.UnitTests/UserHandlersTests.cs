using Ecommerce.Users.Application.Abstractions;
using Ecommerce.Users.Application.Users;
using Ecommerce.Users.Domain;
using Moq;
using Xunit;

namespace Ecommerce.Users.UnitTests;

public class UserHandlersTests
{
    private readonly Mock<IUserRepository> _repository = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenGenerator> _tokenGenerator = new();

    [Fact]
    public async Task Register_ConCorreoExistente_DevuelveConflicto()
    {
        _repository.Setup(r => r.ExistsAsync("juan@correo.com", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var handler = new RegisterUserHandler(_repository.Object, _hasher.Object);

        var result = await handler.Handle(new RegisterUserCommand("Juan Coronado", "juan@correo.com", "Password123"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Conflict", result.Error.Code);
    }

    [Fact]
    public async Task Register_ConPasswordCorta_DevuelveValidacion()
    {
        var handler = new RegisterUserHandler(_repository.Object, _hasher.Object);

        var result = await handler.Handle(new RegisterUserCommand("Juan", "juan@correo.com", "123"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Validation", result.Error.Code);
        _repository.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_ConDatosValidos_GuardaElUsuario()
    {
        _repository.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _hasher.Setup(h => h.Hash("Password123")).Returns("hash-generado");
        var handler = new RegisterUserHandler(_repository.Object, _hasher.Object);

        var result = await handler.Handle(new RegisterUserCommand("Juan", "juan@correo.com", "Password123"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _repository.Verify(r => r.AddAsync(It.Is<User>(u => u.Email == "juan@correo.com"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_ConCredencialesInvalidas_NoGeneraToken()
    {
        var user = User.Create("Juan", "juan@correo.com", "hash-guardado");
        _repository.Setup(r => r.GetByEmailAsync("juan@correo.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("incorrecta", "hash-guardado")).Returns(false);
        var handler = new LoginHandler(_repository.Object, _hasher.Object, _tokenGenerator.Object);

        var result = await handler.Handle(new LoginCommand("juan@correo.com", "incorrecta"), CancellationToken.None);

        Assert.True(result.IsFailure);
        _tokenGenerator.Verify(t => t.Generate(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_ConCredencialesValidas_DevuelveToken()
    {
        var user = User.Create("Juan", "juan@correo.com", "hash-guardado");
        _repository.Setup(r => r.GetByEmailAsync("juan@correo.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("Password123", "hash-guardado")).Returns(true);
        _tokenGenerator.Setup(t => t.Generate(user)).Returns(new AuthToken("jwt-simulado", DateTime.UtcNow.AddHours(1)));
        var handler = new LoginHandler(_repository.Object, _hasher.Object, _tokenGenerator.Object);

        var result = await handler.Handle(new LoginCommand("juan@correo.com", "Password123"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt-simulado", result.Value.AccessToken);
    }
}
