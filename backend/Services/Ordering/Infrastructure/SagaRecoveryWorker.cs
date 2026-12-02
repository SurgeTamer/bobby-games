using BobbyGames.Ordering.Application;

namespace BobbyGames.Ordering.Infrastructure;

public sealed class SagaRecoveryWorker(IServiceScopeFactory scopes, ILogger<SagaRecoveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var ids = scope.ServiceProvider.GetRequiredService<SagaRecoveryService>().GetStaleOrderIds();
                    foreach (var id in ids)
                    {
                        // Each order gets its own unit of work and fresh tracked entities.
                        await using var orderScope = scopes.CreateAsyncScope();
                        await orderScope.ServiceProvider.GetRequiredService<SagaRecoveryService>().RecoverAsync(id, stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception exception) { logger.LogError(exception, "Saga recovery failed"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
