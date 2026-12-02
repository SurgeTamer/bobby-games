using BobbyGames.Ordering.Core;
using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public sealed record OrderEventDto(long Id, DateTimeOffset OccurredAt, string Title, string? Detail);
public sealed record SagaDiagnosticsDto(string Step, string WaitingFor, int RetryCount, DateTimeOffset UpdatedAt);
public sealed record OrderTrackingDto(OrderDto Order, IReadOnlyList<OrderEventDto> Events, SagaDiagnosticsDto? Diagnostics);

public sealed class OrderTrackingService(IOrderStore store)
{
    public OrderTrackingDto Get(Guid orderId, Guid userId, bool isAdmin, bool diagnostics)
    {
        var order = store.FindTrackedOrder(orderId);
        if (order is null || (order.UserId != userId && !isAdmin)) throw new NotFoundException("Заказ не найден");
        if (diagnostics && !isAdmin) throw new ForbiddenException("Диагностика доступна администратору");

        var events = order.History.OrderBy(x => x.Id)
            .Where(x => diagnostics || x.Kind is not (OrderHistoryKind.Retried or OrderHistoryKind.CompensationProgress))
            .Select(ToEvent).ToList();
        if (!order.History.Any(x => x.Kind == OrderHistoryKind.Created))
            events.Insert(0, new(0, order.CreatedAt, "Заказ создан", null));
        if (order.History.Count == 0)
            events.Add(new(-1, order.UpdatedAt, StageTitle(order.Step, order.Status), order.FailureReason));

        var details = diagnostics ? new SagaDiagnosticsDto(order.Step.ToString(), WaitingFor(order),
            order.History.Count(x => x.Kind == OrderHistoryKind.Retried), order.UpdatedAt) : null;
        return new(order.ToDto(), events, details);
    }

    private static OrderEventDto ToEvent(OrderHistoryEntry entry) => new(entry.Id, entry.OccurredAt, entry.Kind switch
    {
        OrderHistoryKind.Created => "Заказ создан",
        OrderHistoryKind.Retried => "Команда отправлена повторно",
        OrderHistoryKind.CompensationProgress => entry.Detail == Messages.StockReleased
            ? "Склад подтвердил освобождение" : "Корзина подтвердила разблокировку",
        _ => StageTitle(entry.Step, entry.Status)
    }, entry.Kind switch
    {
        OrderHistoryKind.CompensationProgress => null,
        OrderHistoryKind.Retried => entry.Step.ToString(),
        _ => entry.Detail
    });

    private static string StageTitle(CheckoutStep step, OrderStatus status) => step switch
    {
        CheckoutStep.WaitingForBasket => "Ожидаем подтверждение корзины",
        CheckoutStep.WaitingForStock => "Проверяем наличие игр",
        CheckoutStep.WaitingForCommit => "Игры зарезервированы",
        CheckoutStep.WaitingForBasketCompletion => "Остатки списаны, завершаем оформление",
        CheckoutStep.Compensating => "Отменяем заказ",
        CheckoutStep.Cancelled => "Заказ отменён",
        CheckoutStep.Completed when status == OrderStatus.Assembling => "Собираем заказ",
        CheckoutStep.Completed when status == OrderStatus.Ready => "Заказ готов",
        _ => "Заказ принят"
    };

    private static string WaitingFor(Order order) => order.Step switch
    {
        CheckoutStep.WaitingForBasket => "Basket: подтверждение блокировки",
        CheckoutStep.WaitingForStock => "Catalog: ответ о резерве",
        CheckoutStep.WaitingForCommit => "Catalog: подтверждение списания",
        CheckoutStep.WaitingForBasketCompletion => "Basket: подтверждение очистки",
        CheckoutStep.Compensating when !order.StockReleased && !order.BasketReleased => "Catalog и Basket: подтверждения отмены",
        CheckoutStep.Compensating when !order.StockReleased => "Catalog: подтверждение освобождения",
        CheckoutStep.Compensating => "Basket: подтверждение разблокировки",
        _ => "Ответов не ожидаем"
    };
}
