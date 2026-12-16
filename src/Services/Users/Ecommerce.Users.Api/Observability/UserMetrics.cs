using Prometheus;

namespace Ecommerce.Users.Api.Observability;

public static class UserMetrics
{
    public static readonly Counter UsersRegistered = Metrics.CreateCounter(
        "users_registered_total",
        "Usuarios registrados correctamente.");

    public static readonly Counter LoginFailures = Metrics.CreateCounter(
        "users_login_failures_total",
        "Intentos de inicio de sesión rechazados.");
}
