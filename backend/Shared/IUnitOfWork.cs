namespace BobbyGames.Shared;

public interface IUnitOfWork
{
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> AtomicAsync<T>(string resource, Func<Task<T>> action, CancellationToken cancellationToken = default);
}
