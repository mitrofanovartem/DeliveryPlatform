using DeliveryPlatform.NotificationService.Data;
using DeliveryPlatform.NotificationService.Notifications;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
builder.Services.AddScoped<NotificationHandler>();
builder.Services.AddHostedService<DeliveryEventConsumer>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    await db.Database.EnsureCreatedAsync();
}
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
