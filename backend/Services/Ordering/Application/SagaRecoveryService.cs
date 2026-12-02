using BobbyGames.Ordering.Core;
using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public sealed class SagaRecoveryService(IOrderStore store, IMessageOutbox outbox, TimeProvider clock)
{
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CheckoutTimeout = TimeSpan.FromMinutes(2);

    public IReadOnlyList<Guid> GetStaleOrderIds() => store.GetStaleOrderIds(clock.GetUtcNow() - RetryAfter, 50);

    public Task RecoverAsync(Guid id, CancellationToken cancellationToken) =>
        store.AtomicAsync("order:" + id, () =>
        {
            var order = store.FindOrder(id);
            var now = clock.GetUtcNow();
            if (order is null || order.Step is CheckoutStep.Completed or CheckoutStep.Cancelled || now - order.UpdatedAt < RetryAfter)
                return Task.FromResult(false);

            var awaitingStock = order.Step is CheckoutStep.WaitingForBasket or CheckoutStep.WaitingForStock or CheckoutStep.WaitingForCommit;
            if (awaitingStock && now - order.CreatedAt >= CheckoutTimeout)
                SagaTransitions.Compensate(order, outbox, "Истекло время оформления");
            else
            {
                Retry(order);
                order.UpdatedAt = now;
                order.RecordHistory(OrderHistoryKind.Retried);
            }
            return Task.FromResult(true);
        }, cancellationToken);

    private void Retry(Order order)
    {
        var data = new CheckoutMessage(order.Id, order.UserId,
            order.Items.Select(x => new CheckoutLine(x.GameId, x.Quantity)).ToArray());
        switch (order.Step)
        {
            case CheckoutStep.WaitingForBasket: outbox.Send("basket", Messages.LockBasket, data); break;
            case CheckoutStep.WaitingForStock: outbox.Send("catalog", Messages.ReserveStock, data); break;
            case CheckoutStep.WaitingForCommit: outbox.Send("catalog", Messages.CommitStock, data); break;
            case CheckoutStep.WaitingForBasketCompletion: outbox.Send("basket", Messages.CompleteBasket, data); break;
            case CheckoutStep.Compensating:
                if (!order.StockReleased) outbox.Send("catalog", Messages.ReleaseStock, data);
                if (!order.BasketReleased) outbox.Send("basket", Messages.ReleaseBasket, data);
                break;
        }
    }
}
