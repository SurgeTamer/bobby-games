using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public sealed class OrderMessageHandler(IOrderStore store, IMessageOutbox outbox) : IMessageHandler
{
    public Task HandleAsync(BusEnvelope message, CancellationToken cancellationToken) =>
        store.AtomicAsync("order:" + message.Data.OrderId, () =>
        {
            var order = store.FindOrder(message.Data.OrderId);
            if (order is not null && order.UserId == message.Data.UserId)
                SagaTransitions.Advance(order, message, outbox);
            return Task.FromResult(true);
        }, cancellationToken);
}
