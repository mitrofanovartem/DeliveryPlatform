using Confluent.Kafka;
using DeliveryPlatform.DeliveryService.Clients;
using DeliveryPlatform.DeliveryService.Data;
using DeliveryPlatform.DeliveryService.Deliveries;
using DeliveryPlatform.DeliveryService.Events;
using DeliveryPlatform.DeliveryService.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddDbContext<DeliveryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));
builder.Services.AddHttpClient<CustomerClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:CustomerService"]!));
builder.Services.AddHttpClient<CourierClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:CourierService"]!));
builder.Services.AddSingleton<IProducer<string, string>>(_ =>
    new ProducerBuilder<string, string>(new ProducerConfig
    {
        BootstrapServers = builder.Configuration["Kafka:BootstrapServers"],
        Acks = Acks.All
    }).Build());
builder.Services.AddSingleton<IDeliveryEventProducer, DeliveryEventProducer>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseExceptionHandler();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
    await db.Database.EnsureCreatedAsync();
}
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
