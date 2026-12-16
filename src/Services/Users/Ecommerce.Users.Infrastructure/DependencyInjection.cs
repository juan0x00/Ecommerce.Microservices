using Ecommerce.Users.Application.Abstractions;
using Ecommerce.Users.Infrastructure.Persistence;
using Ecommerce.Users.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Users.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("UsersDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'UsersDb'.");

        // SQL Server es el proveedor por defecto. SQLite permite ejecutar el servicio sin SQL Server
        // (por ejemplo en equipos ARM o en pruebas rápidas de integración).
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        services.AddDbContext<UsersDbContext>(options =>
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

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

        return services;
    }

    public static async Task InitializeUsersDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<UsersDbContext>>();
        var context = scope.ServiceProvider.GetRequiredService<UsersDbContext>();

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                await context.Database.EnsureCreatedAsync();
                logger.LogInformation("Base de datos de usuarios lista.");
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
