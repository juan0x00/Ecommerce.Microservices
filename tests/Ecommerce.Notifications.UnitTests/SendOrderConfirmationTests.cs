using Ecommerce.Notifications.Application.Abstractions;
using Ecommerce.Notifications.Application.Notifications;
using Ecommerce.Notifications.Domain;
using Moq;
using Xunit;

namespace Ecommerce.Notifications.UnitTests;

public class SendOrderConfirmationTests
{
    private readonly Mock<INotificationRepository> _repository = new();
    private readonly Mock<IEmailSender> _emailSender = new();
    private readonly Guid _orderId = Guid.NewGuid();

    private SendOrderConfirmationCommand Command() => new(
        _orderId,
        "juan@correo.com",
        1250m,
        new[] { new OrderLine(Guid.NewGuid(), "Laptop", 1, 1000m), new OrderLine(Guid.NewGuid(), "Mouse", 5, 50m) });

    [Fact]
    public async Task Enviar_ConSmtpOk_MarcaLaNotificacionComoEnviada()
    {
        _repository.Setup(r => r.ExistsSentForOrderAsync(_orderId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repository.Setup(r => r.AddAsync(It.IsAny<NotificationRecord>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRecord, CancellationToken>((record, _) => _captured = record)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _emailSender.Setup(e => e.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await new SendOrderConfirmationHandler(_repository.Object, _emailSender.Object)
            .Handle(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(_captured);
        Assert.Equal(NotificationStatus.Sent, _captured!.Status);
        Assert.Contains("confirmado", _captured.Subject);
    }

    [Fact]
    public async Task Enviar_ConFalloDeSmtp_MarcaFallidaYDevuelveError()
    {
        _repository.Setup(r => r.ExistsSentForOrderAsync(_orderId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _repository.Setup(r => r.AddAsync(It.IsAny<NotificationRecord>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRecord, CancellationToken>((record, _) => _captured = record)
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _emailSender.Setup(e => e.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var result = await new SendOrderConfirmationHandler(_repository.Object, _emailSender.Object)
            .Handle(Command(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(NotificationStatus.Failed, _captured!.Status);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Enviar_CuandoYaSeEnvio_NoDuplicaElCorreo()
    {
        _repository.Setup(r => r.ExistsSentForOrderAsync(_orderId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await new SendOrderConfirmationHandler(_repository.Object, _emailSender.Object)
            .Handle(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        _emailSender.Verify(e => e.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private NotificationRecord? _captured;
}
