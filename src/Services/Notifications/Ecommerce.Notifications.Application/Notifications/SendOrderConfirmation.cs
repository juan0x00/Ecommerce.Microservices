using System.Globalization;
using System.Text;
using Ecommerce.Notifications.Application.Abstractions;
using Ecommerce.Notifications.Domain;
using Ecommerce.SharedKernel;
using MediatR;

namespace Ecommerce.Notifications.Application.Notifications;

public sealed record OrderLine(Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);

public sealed record SendOrderConfirmationCommand(
    Guid OrderId,
    string CustomerEmail,
    decimal Total,
    IReadOnlyList<OrderLine> Items) : IRequest<Result<Guid>>;

public sealed class SendOrderConfirmationHandler(INotificationRepository repository, IEmailSender emailSender)
    : IRequestHandler<SendOrderConfirmationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(SendOrderConfirmationCommand request, CancellationToken cancellationToken)
    {
        // Idempotencia: si el evento se reentrega, no se duplica el correo.
        if (await repository.ExistsSentForOrderAsync(request.OrderId, cancellationToken))
        {
            return Result.Success(Guid.Empty);
        }

        NotificationRecord record;
        try
        {
            record = NotificationRecord.Create(
                request.OrderId,
                request.CustomerEmail,
                $"Pedido {request.OrderId.ToString()[..8]} confirmado",
                BuildBody(request));
        }
        catch (DomainException ex)
        {
            return Result.Failure<Guid>(Error.Validation(ex.Message));
        }

        await repository.AddAsync(record, cancellationToken);

        try
        {
            await emailSender.SendAsync(new EmailMessage(record.Recipient, record.Subject, record.Body), cancellationToken);
            record.MarkSent();
        }
        catch (Exception ex)
        {
            record.MarkFailed(ex.Message);
            await repository.SaveChangesAsync(cancellationToken);
            return Result.Failure<Guid>(Error.Unexpected($"No se pudo enviar el correo: {ex.Message}"));
        }

        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(record.Id);
    }

    private static string BuildBody(SendOrderConfirmationCommand request)
    {
        var builder = new StringBuilder();
        builder.Append("<h2>¡Gracias por tu compra!</h2>");
        builder.Append(CultureInfo.InvariantCulture, $"<p>Tu pedido <strong>{request.OrderId}</strong> fue confirmado.</p>");
        builder.Append("<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\"><tr><th>Producto</th><th>Cantidad</th><th>Precio unitario</th><th>Subtotal</th></tr>");

        foreach (var item in request.Items)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"<tr><td>{item.ProductName}</td><td>{item.Quantity}</td><td>{item.UnitPrice:C}</td><td>{item.Quantity * item.UnitPrice:C}</td></tr>");
        }

        builder.Append(CultureInfo.InvariantCulture, $"</table><p><strong>Total: {request.Total:C}</strong></p>");
        builder.Append("<p>Este correo fue generado automáticamente por el microservicio de notificaciones.</p>");

        return builder.ToString();
    }
}
