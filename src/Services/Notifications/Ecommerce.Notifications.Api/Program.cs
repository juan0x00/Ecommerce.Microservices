using Ecommerce.Notifications.Api.Endpoints;
using Ecommerce.Notifications.Application;
using Ecommerce.Notifications.Infrastructure;
using Ecommerce.Notifications.Infrastructure.Persistence;
using Ecommerce.SharedKernel.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNotificationsApplication();
builder.Services.AddNotificationsInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Ecommerce - Notificaciones API",
        Version = "v1",
        Description = "Consume OrderConfirmed desde RabbitMQ y envía correos por SMTP (MailHog en local). Base de datos propia (NotificationsDb)."
    });
});
builder.Services.AddHealthChecks().AddDbContextCheck<NotificationsDbContext>("sqlserver");

var app = builder.Build();

await app.Services.InitializeNotificationsDatabaseAsync();

app.UseExceptionHandler();
app.UseHttpMetrics();
app.MapMetrics("/metrics");

app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Notificaciones v1"));

app.MapHealthChecks("/health");
app.MapNotificationEndpoints();

app.Run();

public partial class Program;
