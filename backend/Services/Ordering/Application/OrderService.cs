using BobbyGames.Ordering.Core;
using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public sealed class OrderService(IOrderStore store, IMessageOutbox outbox)
{
    public IReadOnlyList<OrderDto> GetAll(Guid userId, bool isAdmin) =>
        store.GetOrders(userId, isAdmin).Select(x => x.ToDto()).ToArray();

    public OrderDto Get(Guid userId, bool isAdmin, Guid id) => Find(userId, isAdmin, id).ToDto();

    public Task<OrderDto> CreateAsync(Guid userId, CancellationToken cancellationToken) =>
        store.AtomicAsync("order-user:" + userId, () =>
        {
            var active = store.FindActiveOrder(userId);
            if (active is not null) return Task.FromResult(active.ToDto());

            var order = new Order { UserId = userId };
            order.RecordHistory(OrderHistoryKind.Created);
            store.Add(order);
            outbox.Send("basket", Messages.LockBasket, new CheckoutMessage(order.Id, userId));
            return Task.FromResult(order.ToDto());
        }, cancellationToken);

    public Task<OrderDto> ChangeStatusAsync(Guid id, string status, CancellationToken cancellationToken) =>
        store.AtomicAsync("order:" + id, () =>
        {
            var order = Find(Guid.Empty, true, id);
            if (order.Step != CheckoutStep.Completed || order.Status == OrderStatus.Cancelled)
                throw new ConflictException("Заказ ещё оформляется или уже отменён");
            var newStatus = status.Trim().ToLowerInvariant() switch
            {
                "принят" or "accepted" => OrderStatus.Accepted,
                "собираем" or "assembling" => OrderStatus.Assembling,
                "готов" or "ready" => OrderStatus.Ready,
                _ => throw new ValidationException("Неизвестный статус")
            };
            if (order.Status != newStatus)
            {
                order.Status = newStatus;
                order.UpdatedAt = DateTimeOffset.UtcNow;
                order.RecordHistory(OrderHistoryKind.StatusChanged);
            }
            return Task.FromResult(order.ToDto());
        }, cancellationToken);

    public Task CancelAsync(Guid userId, bool isAdmin, Guid id, CancellationToken cancellationToken) =>
        store.AtomicAsync("order:" + id, () =>
        {
            var order = Find(userId, isAdmin, id);
            if (order.Status is OrderStatus.Ready or OrderStatus.Cancelled or OrderStatus.Cancelling ||
                order.Step is CheckoutStep.Compensating or CheckoutStep.WaitingForBasketCompletion)
                throw new ConflictException("Заказ уже нельзя отменить");
            SagaTransitions.Compensate(order, outbox, "Отменён пользователем");
            return Task.FromResult(true);
        }, cancellationToken);

    private Order Find(Guid userId, bool isAdmin, Guid id)
    {
        var order = store.FindOrder(id);
        if (order is null || (!isAdmin && order.UserId != userId)) throw new NotFoundException("Заказ не найден");
        return order;
    }
}
