using BobbyGames.Basket.Application;
using BobbyGames.Basket.Core;
using BobbyGames.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Basket.Infrastructure;

public sealed class BasketDbContext(DbContextOptions<BasketDbContext> options) : MessagingDbContext(options), IBasketStore
{
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<Checkout> Checkouts => Set<Checkout>();
    public Cart? FindCart(Guid userId) => Carts.SingleOrDefault(x => x.Id == userId);
    public Checkout? FindCheckout(Guid orderId) => Checkouts.SingleOrDefault(x => x.Id == orderId);

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Cart>().Navigation(x => x.Items).AutoInclude();
        model.Entity<CartItem>().Property(x => x.Id).ValueGeneratedNever();
        model.Entity<CartItem>().HasIndex(x => new { x.CartId, x.GameId }).IsUnique();
        model.Entity<CartItem>().Property(x => x.Price).HasPrecision(12, 2);
        model.Entity<Checkout>().Navigation(x => x.Items).AutoInclude();
        model.Entity<Checkout>().Property(x => x.Status).HasConversion<string>();
    }
}
