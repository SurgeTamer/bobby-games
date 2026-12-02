namespace BobbyGames.Ordering.Core;

public enum CheckoutStep { WaitingForBasket, WaitingForStock, WaitingForCommit, WaitingForBasketCompletion, Completed, Compensating, Cancelled }
public enum OrderStatus { Pending, Accepted, Assembling, Ready, Cancelling, Cancelled }

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public CheckoutStep Step { get; set; } = CheckoutStep.WaitingForBasket;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Total { get; set; }
    public string? FailureReason { get; set; }
    public bool BasketReleased { get; set; }
    public bool StockReleased { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public List<OrderHistoryEntry> History { get; } = [];

    public void RecordHistory(OrderHistoryKind kind, string? detail = null) => History.Add(new OrderHistoryEntry
    {
        OrderId = Id, OccurredAt = UpdatedAt, Kind = kind, Step = Step, Status = Status, Detail = detail
    });
}

public sealed class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public required string GameId { get; set; }
    public required string Title { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
