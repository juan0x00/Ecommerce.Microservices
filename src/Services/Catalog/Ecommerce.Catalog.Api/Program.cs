using Ecommerce.Catalog.Application;
using Ecommerce.Catalog.Infrastructure;
using Ecommerce.Catalog.Infrastructure.Persistence;
using Ecommerce.Catalog.Api.Endpoints;
using Ecommerce.SharedKernel.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCatalogApplication();
builder.Services.AddCatalogInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ecommerce - Catálogo API",
        Version = "v1",
        Description = "Gestión de productos y reserva de stock. Base de datos propia (CatalogDb)."
    });
});
builder.Services.AddHealthChecks().AddDbContextCheck<CatalogDbContext>("sqlserver");

var app = builder.Build();

await app.Services.InitializeCatalogDatabaseAsync();

app.UseExceptionHandler();
app.UseHttpMetrics();
app.MapMetrics("/metrics");

app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Catálogo v1"));

app.MapHealthChecks("/health");
app.MapProductEndpoints();

app.Run();

public partial class Program;
