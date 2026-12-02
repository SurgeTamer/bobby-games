using BobbyGames.Ordering.Application;
using BobbyGames.Ordering.Infrastructure;
using BobbyGames.Shared;
using BobbyGames.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddService<OrderingDbContext>("ordering");
builder.Services.AddScoped<IOrderStore>(provider => provider.GetRequiredService<OrderingDbContext>());
builder.Services.AddScoped<IMessageOutbox>(provider => provider.GetRequiredService<OrderingDbContext>());
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<OrderTrackingService>();
builder.Services.AddScoped<SagaRecoveryService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IMessageHandler, OrderMessageHandler>();
builder.Services.AddHostedService<MessagingWorker<OrderingDbContext>>();
builder.Services.AddHostedService<SagaRecoveryWorker>();
var app = builder.Build();
app.UseService();
await app.InitializeDatabaseAsync<OrderingDbContext>(services =>
    OrderHistorySchema.EnsureAsync(services.GetRequiredService<OrderingDbContext>()));
app.Run();
