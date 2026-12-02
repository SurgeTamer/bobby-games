using BobbyGames.Basket.Application;
using BobbyGames.Basket.Infrastructure;
using BobbyGames.Shared;
using BobbyGames.Shared.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddService<BasketDbContext>("basket");
builder.Services.AddScoped<IBasketStore>(provider => provider.GetRequiredService<BasketDbContext>());
builder.Services.AddScoped<IMessageOutbox>(provider => provider.GetRequiredService<BasketDbContext>());
builder.Services.AddScoped<BasketService>();
builder.Services.AddScoped<IMessageHandler, CheckoutHandler>();
builder.Services.AddTransient<ReadRetryHandler>();
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Catalog"] ?? "http://localhost:5102");
    client.Timeout = TimeSpan.FromSeconds(5);
}).AddHttpMessageHandler<ReadRetryHandler>();
builder.Services.AddHostedService<MessagingWorker<BasketDbContext>>();
var app = builder.Build();
app.UseService();
await app.InitializeDatabaseAsync<BasketDbContext>();
app.Run();
