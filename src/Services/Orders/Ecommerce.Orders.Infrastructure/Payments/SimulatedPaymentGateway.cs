using Ecommerce.Orders.Application.Abstractions;

namespace Ecommerce.Orders.Infrastructure.Payments;

/// <summary>
/// Pasarela simulada con reglas deterministas para poder demostrar el camino de rechazo:
/// los correos que terminan en @rechazo.test y los montos mayores a 50,000 son rechazados.
/// </summary>
public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    private const decimal MaximumAmount = 50_000m;

    public Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            return Task.FromResult(PaymentResult.Rejected("El monto debe ser mayor que cero."));
        }

        if (request.Amount > MaximumAmount)
        {
            return Task.FromResult(PaymentResult.Rejected("El monto supera el límite permitido por la pasarela simulada."));
        }

        if (request.CustomerEmail.EndsWith("@rechazo.test", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(PaymentResult.Rejected("Tarjeta rechazada por el emisor (simulación)."));
        }

        return Task.FromResult(PaymentResult.Approved($"SIM-{Guid.NewGuid():N}"));
    }
}
