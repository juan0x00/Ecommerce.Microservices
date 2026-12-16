using Ecommerce.Catalog.Application.Abstractions;
using Ecommerce.Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CatalogDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'CatalogDb'.");

        // SQL Server es el proveedor por defecto. SQLite permite ejecutar el servicio sin SQL Server
        // (por ejemplo en equipos ARM o en pruebas rápidas de integración).
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        services.AddDbContext<CatalogDbContext>(options =>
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

        services.AddScoped<IProductRepository, ProductRepository>();

        return services;
    }

    /// <summary>
    /// Crea el esquema si no existe. En Docker el contenedor de SQL Server tarda en aceptar conexiones,
    /// por eso se reintenta con espera creciente.
    /// </summary>
    public static async Task InitializeCatalogDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<CatalogDbContext>>();
        var context = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                await context.Database.EnsureCreatedAsync();
                logger.LogInformation("Base de datos de catálogo lista.");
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
