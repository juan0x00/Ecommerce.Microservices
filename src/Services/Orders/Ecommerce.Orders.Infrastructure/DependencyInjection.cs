using Ecommerce.Orders.Application.Abstractions;
using Ecommerce.Orders.Infrastructure.Clients;
using Ecommerce.Orders.Infrastructure.Messaging;
using Ecommerce.Orders.Infrastructure.Payments;
using Ecommerce.Orders.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;

namespace Ecommerce.Orders.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrdersInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrdersDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'OrdersDb'.");

        // SQL Server es el proveedor por defecto. SQLite permite ejecutar el servicio sin SQL Server
        // (por ejemplo en equipos ARM o en pruebas rápidas de integración).
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        services.AddDbContext<OrdersDbContext>(options =>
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

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        var catalogOptions = configuration.GetSection(CatalogOptions.SectionName).Get<CatalogOptions>() ?? new CatalogOptions();
        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.SectionName));

        // Resiliencia HTTP con Polly: reintentos exponenciales con jitter, circuit breaker y timeout.
        services
            .AddHttpClient<ICatalogClient, CatalogClient>(client =>
            {
                client.BaseAddress = new Uri(catalogOptions.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .AddResilienceHandler("catalog-pipeline", builder =>
            {
                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromMilliseconds(300),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true
                });

                builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    SamplingDuration = TimeSpan.FromSeconds(10),
                    MinimumThroughput = 5,
                    BreakDuration = TimeSpan.FromSeconds(15)
                });

                builder.AddTimeout(TimeSpan.FromSeconds(3));
            });

        services.AddMassTransit(bus =>
        {
            bus.UsingRabbitMq((context, cfg) =>
            {
                var host = configuration["RabbitMq:Host"] ?? "rabbitmq";
                cfg.Host(host, "/", h =>
                {
                    h.Username(configuration["RabbitMq:User"] ?? "guest");
                    h.Password(configuration["RabbitMq:Password"] ?? "guest");
                });

                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }

    public static async Task InitializeOrdersDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<OrdersDbContext>>();
        var context = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                await context.Database.EnsureCreatedAsync();
                logger.LogInformation("Base de datos de pedidos lista.");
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
