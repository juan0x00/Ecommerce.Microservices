using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Catalog.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso (CQRS) del servicio de catálogo.</summary>
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }
}
