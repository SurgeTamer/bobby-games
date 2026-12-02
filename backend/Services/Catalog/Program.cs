using BobbyGames.Catalog.Application;
using BobbyGames.Catalog.Infrastructure;
using BobbyGames.Catalog.Presentation;
using BobbyGames.Shared;
using BobbyGames.Shared.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.AddService<CatalogDbContext>("catalog");
builder.Services.AddScoped<ICatalogStore>(provider => provider.GetRequiredService<CatalogDbContext>());
builder.Services.AddScoped<IDemoMatchStore>(provider => provider.GetRequiredService<CatalogDbContext>());
builder.Services.AddScoped<DemoMatchService>();
builder.Services.AddSignalR();
builder.Services.AddRateLimiter(options => options.AddFixedWindowLimiter("demo-rooms", limiter =>
{
    limiter.Window = TimeSpan.FromMinutes(1);
    limiter.PermitLimit = 60;
}));
builder.Services.AddScoped<IMessageOutbox>(provider => provider.GetRequiredService<CatalogDbContext>());
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<IMessageHandler, ReservationHandler>();
builder.Services.AddHostedService<MessagingWorker<CatalogDbContext>>();
var app = builder.Build();
app.UseService();
app.MapHub<DemoMatchHub>("/api/demo-hub");
await app.InitializeDatabaseAsync<CatalogDbContext>(async services =>
{
    await DemoMatchSchema.EnsureAsync(services.GetRequiredService<CatalogDbContext>());
    await CatalogSeed.RunAsync(services);
});
app.Run();
