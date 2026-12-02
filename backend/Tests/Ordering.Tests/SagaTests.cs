using BobbyGames.Ordering.Application;
using BobbyGames.Ordering.Core;
using BobbyGames.Shared;
using Xunit;

namespace BobbyGames.Ordering.Tests;

public sealed class SagaTests
{
    [Fact]
    public void StockRejectionCancelsOnlyAfterBothCompensations()
    {
        var order = new Order { Step = CheckoutStep.WaitingForStock };
        var outbox = new RecordingOutbox();

        SagaTransitions.Advance(order, Reply(order, Messages.StockRejected), outbox);

        Assert.Equal(OrderStatus.Cancelling, order.Status);
        Assert.Equal(new[] { Messages.ReleaseStock, Messages.ReleaseBasket }, outbox.Kinds);
        SagaTransitions.Advance(order, Reply(order, Messages.StockReleased), outbox);
        Assert.Equal(CheckoutStep.Compensating, order.Step);
        SagaTransitions.Advance(order, Reply(order, Messages.BasketReleased), outbox);
        Assert.Equal(CheckoutStep.Cancelled, order.Step);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void DuplicateBasketReplyDoesNotReserveStockTwice()
    {
        var order = new Order();
        var outbox = new RecordingOutbox();
        var reply = Reply(order, Messages.BasketLocked, [new CheckoutLine("game", 2)]);

        SagaTransitions.Advance(order, reply, outbox);
        SagaTransitions.Advance(order, reply, outbox);

        Assert.Single(order.Items);
        Assert.Equal(new[] { Messages.ReserveStock }, outbox.Kinds);
    }

    [Fact]
    public void OrderTotalUsesPricesConfirmedByCatalog()
    {
        var order = new Order();
        var outbox = new RecordingOutbox();
        SagaTransitions.Advance(order, Reply(order, Messages.BasketLocked, [new CheckoutLine("game", 2)]), outbox);

        SagaTransitions.Advance(order, Reply(order, Messages.StockReserved,
            [new CheckoutLine("game", 2, "Игра", 1250m)]), outbox);

        Assert.Equal(2500m, order.Total);
        Assert.Equal(CheckoutStep.WaitingForCommit, order.Step);
    }

    [Fact]
    public async Task CheckoutTimeoutStartsCompensation()
    {
        var clock = new FixedClock();
        var order = StaleOrder(clock, CheckoutStep.WaitingForStock);
        var outbox = new RecordingOutbox();

        await new SagaRecoveryService(new OrderStore(order), outbox, clock).RecoverAsync(order.Id, default);

        Assert.Equal(CheckoutStep.Compensating, order.Step);
        Assert.Equal(new[] { Messages.ReleaseStock, Messages.ReleaseBasket }, outbox.Kinds);
    }

    [Fact]
    public async Task ConfirmedStockIsNotReleasedWhenBasketCompletionIsDelayed()
    {
        var clock = new FixedClock();
        var order = StaleOrder(clock, CheckoutStep.WaitingForBasketCompletion);
        var outbox = new RecordingOutbox();

        await new SagaRecoveryService(new OrderStore(order), outbox, clock).RecoverAsync(order.Id, default);

        Assert.Equal(CheckoutStep.WaitingForBasketCompletion, order.Step);
        Assert.Equal(new[] { Messages.CompleteBasket }, outbox.Kinds);
    }

    private static BusEnvelope Reply(Order order, string kind, CheckoutLine[]? items = null) =>
        new(Guid.NewGuid(), kind, new CheckoutMessage(order.Id, order.UserId, items));

    private static Order StaleOrder(TimeProvider clock, CheckoutStep step) => new()
    {
        Step = step, CreatedAt = clock.GetUtcNow().AddMinutes(-3), UpdatedAt = clock.GetUtcNow().AddMinutes(-1)
    };

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class RecordingOutbox : IMessageOutbox
    {
        public List<string> Kinds { get; } = [];
        public void Send(string destination, string kind, CheckoutMessage message) => Kinds.Add(kind);
    }

    private sealed class OrderStore(Order order) : IOrderStore
    {
        public Order? FindOrder(Guid id) => order.Id == id ? order : null;
        public Order? FindTrackedOrder(Guid id) => FindOrder(id);
        public Order? FindActiveOrder(Guid userId) => throw new NotSupportedException();
        public IReadOnlyList<Order> GetOrders(Guid userId, bool includeOtherUsers) => throw new NotSupportedException();
        public IReadOnlyList<Guid> GetStaleOrderIds(DateTimeOffset updatedBefore, int limit) => throw new NotSupportedException();
        public void Add<T>(T entity) where T : class => throw new NotSupportedException();
        public void Remove<T>(T entity) where T : class => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<T> AtomicAsync<T>(string resource, Func<Task<T>> action, CancellationToken cancellationToken = default) => action();
    }
}
