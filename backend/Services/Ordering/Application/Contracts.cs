using BobbyGames.Ordering.Core;
using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public interface IOrderStore : IUnitOfWork
{
    Order? FindOrder(Guid id);
    Order? FindTrackedOrder(Guid id);
    Order? FindActiveOrder(Guid userId);
    IReadOnlyList<Order> GetOrders(Guid userId, bool includeOtherUsers);
    IReadOnlyList<Guid> GetStaleOrderIds(DateTimeOffset updatedBefore, int limit);
}

public sealed record OrderLineDto(string GameId, string Title, decimal Price, int Quantity);
public sealed record OrderDto(Guid Id, Guid UserId, IReadOnlyList<OrderLineDto> Items, decimal Total,
    DateTimeOffset CreatedAt, string Status, string? FailureReason);
public sealed record ChangeStatusRequest(string Status);

public static class OrderMapping
{
    public static OrderDto ToDto(this Order order) => new(order.Id, order.UserId,
        order.Items.Select(x => new OrderLineDto(x.GameId, x.Title, x.Price, x.Quantity)).ToArray(),
        order.Total, order.CreatedAt, order.Status switch
        {
            OrderStatus.Pending => "оформляется", OrderStatus.Accepted => "принят",
            OrderStatus.Assembling => "собираем", OrderStatus.Ready => "готов",
            OrderStatus.Cancelling => "отменяется", _ => "отменён"
        }, order.FailureReason);
}
