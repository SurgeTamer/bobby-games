using BobbyGames.Identity.Application;
using BobbyGames.Identity.Core;
using BobbyGames.Identity.Infrastructure;
using BobbyGames.Shared;
using BobbyGames.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddService<IdentityDbContext>("identity");
builder.Services.AddScoped<IIdentityStore>(provider => provider.GetRequiredService<IdentityDbContext>());
builder.Services.AddSingleton<IPasswordService, PasswordService>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();

var app = builder.Build();
app.UseService();
await app.InitializeDatabaseAsync<IdentityDbContext>(async services =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var password = configuration["Seed:AdminPassword"];
    var email = configuration["Seed:AdminEmail"];
    if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(email)) return;
    if (password.Length < 12) throw new InvalidOperationException("Seed admin password must contain at least 12 characters");
    var db = services.GetRequiredService<IdentityDbContext>();
    if (await db.Users.AnyAsync(x => x.Role == UserRole.Admin)) return;
    var user = new User { Name = "Администратор", Email = email.Trim().ToLowerInvariant(), PasswordHash = "", Role = UserRole.Admin };
    user.PasswordHash = services.GetRequiredService<IPasswordService>().Hash(user, password);
    db.Users.Add(user);
    await db.SaveChangesAsync();
});
app.Run();
