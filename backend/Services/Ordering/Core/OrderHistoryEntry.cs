namespace BobbyGames.Ordering.Core;

public enum OrderHistoryKind { Created, StepChanged, Retried, StatusChanged, CompensationProgress }

public sealed class OrderHistoryEntry
{
    public long Id { get; private set; }
    public required Guid OrderId { get; init; }
    public required DateTimeOffset OccurredAt { get; init; }
    public required OrderHistoryKind Kind { get; init; }
    public required CheckoutStep Step { get; init; }
    public required OrderStatus Status { get; init; }
    public string? Detail { get; init; }
}
