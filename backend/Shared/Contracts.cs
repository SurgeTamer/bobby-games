namespace BobbyGames.Shared;

// Domain entities stay inside their services; only the checkout protocol is shared.
public sealed record CheckoutLine(string GameId, int Quantity, string Title = "", decimal Price = 0);
public sealed record CheckoutMessage(Guid OrderId, Guid UserId, CheckoutLine[]? Items = null, string? Error = null);
public sealed record BusEnvelope(Guid MessageId, string Kind, CheckoutMessage Data);

public static class Messages
{
    public const string LockBasket = "basket.lock";
    public const string BasketLocked = "basket.locked";
    public const string BasketRejected = "basket.rejected";
    public const string ReserveStock = "catalog.reserve";
    public const string StockReserved = "catalog.reserved";
    public const string StockRejected = "catalog.rejected";
    public const string CommitStock = "catalog.commit";
    public const string StockCommitted = "catalog.committed";
    public const string CompleteBasket = "basket.complete";
    public const string BasketCompleted = "basket.completed";
    public const string ReleaseStock = "catalog.release";
    public const string StockReleased = "catalog.released";
    public const string ReleaseBasket = "basket.release";
    public const string BasketReleased = "basket.released";
}

public interface IMessageHandler
{
    Task HandleAsync(BusEnvelope message, CancellationToken cancellationToken);
}

public interface IMessageOutbox
{
    void Send(string destination, string kind, CheckoutMessage message);
}
