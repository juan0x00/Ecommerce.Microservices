using Ecommerce.Notifications.Application.Abstractions;
using Ecommerce.Notifications.Infrastructure.Email;
using Ecommerce.Notifications.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("NotificationsDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'NotificationsDb'.");

        // SQL Server es el proveedor por defecto. SQLite permite ejecutar el servicio sin SQL Server
        // (por ejemplo en equipos ARM o en pruebas rápidas de integración).
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        services.AddDbContext<NotificationsDbContext>(options =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(5));
            }
        });

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddSingleton<IEmailSender, MailKitEmailSender>();
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));

        services.AddMassTransit(bus =>
        {
            bus.AddConsumer<Consumers.OrderConfirmedConsumer>();

            bus.UsingRabbitMq((context, cfg) =>
            {
                var host = configuration["RabbitMq:Host"] ?? "rabbitmq";
                cfg.Host(host, "/", h =>
                {
                    h.Username(configuration["RabbitMq:User"] ?? "guest");
                    h.Password(configuration["RabbitMq:Password"] ?? "guest");
                });

                cfg.ReceiveEndpoint("order-confirmed", endpoint =>
                {
                    endpoint.ConfigureConsumer<Consumers.OrderConfirmedConsumer>(context);
                    endpoint.UseMessageRetry(retry => retry.Interval(3, TimeSpan.FromSeconds(2)));
                });
            });
        });

        return services;
    }

    public static async Task InitializeNotificationsDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<NotificationsDbContext>>();
        var context = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                await context.Database.EnsureCreatedAsync();
                logger.LogInformation("Base de datos de notificaciones lista.");
                return;
            }
            catch (Exception ex)
            {
                if (attempt == 10)
                {
                    logger.LogError(ex, "No fue posible inicializar la base de datos; el servicio arranca en estado degradado.");
                    return;
                }

                logger.LogWarning("SQL Server aún no responde (intento {Attempt}): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}
