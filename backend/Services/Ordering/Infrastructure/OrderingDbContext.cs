using BobbyGames.Ordering.Application;
using BobbyGames.Ordering.Core;
using BobbyGames.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Ordering.Infrastructure;

public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : MessagingDbContext(options), IOrderStore
{
    public DbSet<Order> Orders => Set<Order>();
    public Order? FindOrder(Guid id) => Orders.SingleOrDefault(x => x.Id == id);
    public Order? FindTrackedOrder(Guid id) => Orders.AsNoTracking().Include(x => x.History)
        .AsSingleQuery().SingleOrDefault(x => x.Id == id);
    public Order? FindActiveOrder(Guid userId) => Orders.Where(x => x.UserId == userId &&
        x.Step != CheckoutStep.Completed && x.Step != CheckoutStep.Cancelled)
        .OrderByDescending(x => x.CreatedAt).FirstOrDefault();
    public IReadOnlyList<Order> GetOrders(Guid userId, bool includeOtherUsers) =>
        Orders.Where(x => includeOtherUsers || x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToArray();
    public IReadOnlyList<Guid> GetStaleOrderIds(DateTimeOffset updatedBefore, int limit) =>
        Orders.Where(x => x.Step != CheckoutStep.Completed && x.Step != CheckoutStep.Cancelled && x.UpdatedAt < updatedBefore)
            .OrderBy(x => x.UpdatedAt).Select(x => x.Id).Take(limit).ToArray();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Order>().Navigation(x => x.Items).AutoInclude();
        model.Entity<Order>().Property(x => x.Step).HasConversion<string>();
        model.Entity<Order>().Property(x => x.Status).HasConversion<string>();
        model.Entity<Order>().Property(x => x.Total).HasPrecision(12, 2);
        model.Entity<OrderItem>().Property(x => x.Id).ValueGeneratedNever();
        model.Entity<OrderItem>().Property(x => x.Price).HasPrecision(12, 2);
        var history = model.Entity<OrderHistoryEntry>();
        history.ToTable("OrderHistory");
        history.Property(x => x.Kind).HasConversion<string>();
        history.Property(x => x.Step).HasConversion<string>();
        history.Property(x => x.Status).HasConversion<string>();
        history.HasIndex(x => new { x.OrderId, x.Id });
        model.Entity<Order>().HasMany(x => x.History).WithOne().HasForeignKey(x => x.OrderId);
    }
}
