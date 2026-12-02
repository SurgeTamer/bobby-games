using BobbyGames.Identity.Application;
using BobbyGames.Identity.Core;
using BobbyGames.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Identity.Infrastructure;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : ServiceDbContext(options), IIdentityStore
{
    public DbSet<User> Users => Set<User>();
    public User? FindUser(Guid id) => Users.SingleOrDefault(x => x.Id == id);
    public User? FindUserByEmail(string email) => Users.SingleOrDefault(x => x.Email == email);
    public IReadOnlyList<User> GetUsers() => Users.OrderBy(x => x.Name).ToArray();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<User>().HasIndex(x => x.Email).IsUnique();
        model.Entity<User>().Property(x => x.Role).HasConversion<string>();
        model.Entity<User>().Property(x => x.Email).HasMaxLength(254);
        model.Entity<User>().Property(x => x.Name).HasMaxLength(120);
    }
}
