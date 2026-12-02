using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Shared.Infrastructure;

public abstract class ServiceDbContext(DbContextOptions options) : DbContext(options), IUnitOfWork
{
    void IUnitOfWork.Add<T>(T entity) => Add(entity);
    void IUnitOfWork.Remove<T>(T entity) => Remove(entity);
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken) =>
        _ = await SaveChangesAsync(cancellationToken);

    public async Task<T> AtomicAsync<T>(string resource, Func<Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await LockAsync(resource, cancellationToken);
            return await action();
        }

        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(resource, cancellationToken);
        var result = await action();
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private Task<int> LockAsync(string resource, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({resource}, 0))", cancellationToken);

}

public abstract class MessagingDbContext(DbContextOptions options) : ServiceDbContext(options), IMessageOutbox
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();

    public void Send(string destination, string kind, CheckoutMessage message)
    {
        var id = Guid.NewGuid();
        Outbox.Add(new OutboxMessage
        {
            Id = id,
            Destination = destination,
            Payload = System.Text.Json.JsonSerializer.Serialize(new BusEnvelope(id, kind, message))
        });
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<OutboxMessage>().HasIndex(x => new { x.SentAt, x.CreatedAt });
        model.Entity<InboxMessage>().HasKey(x => x.Id);
    }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Destination { get; set; }
    public required string Payload { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SentAt { get; set; }
}

public sealed class InboxMessage
{
    public Guid Id { get; set; }
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}
