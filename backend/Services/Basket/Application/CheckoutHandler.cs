using BobbyGames.Basket.Core;
using BobbyGames.Shared;

namespace BobbyGames.Basket.Application;

public sealed class CheckoutHandler(IBasketStore store, IMessageOutbox outbox) : IMessageHandler
{
    public Task HandleAsync(BusEnvelope message, CancellationToken cancellationToken) =>
        store.AtomicAsync("basket:" + message.Data.UserId, () =>
        {
            var data = message.Data;
            var cart = store.FindCart(data.UserId);
            var checkout = store.FindCheckout(data.OrderId);
            switch (message.Kind)
            {
                case Messages.LockBasket:
                    if (checkout is null)
                    {
                        var valid = cart is not null && cart.CheckoutId is null && cart.Items.Count > 0;
                        checkout = new Checkout { Id = data.OrderId, UserId = data.UserId,
                            Status = valid ? CheckoutStatus.Locked : CheckoutStatus.Rejected };
                        if (valid)
                        {
                            cart!.CheckoutId = data.OrderId;
                            checkout.Items = cart.Items.Select(x => new CheckoutItem { GameId = x.GameId, Quantity = x.Quantity }).ToList();
                        }
                        store.Add(checkout);
                    }
                    var locked = checkout.Status == CheckoutStatus.Locked;
                    outbox.Send("ordering", locked ? Messages.BasketLocked : Messages.BasketRejected,
                        new CheckoutMessage(data.OrderId, data.UserId,
                            checkout.Items.Select(x => new CheckoutLine(x.GameId, x.Quantity)).ToArray(),
                            locked ? null : "Корзина пуста, занята или оформление отменено"));
                    break;
                case Messages.CompleteBasket:
                    if (checkout?.Status == CheckoutStatus.Locked && cart?.CheckoutId == data.OrderId)
                    {
                        foreach (var item in cart.Items.ToArray()) store.Remove(item);
                        cart.Items.Clear();
                        cart.CheckoutId = null;
                        checkout.Status = CheckoutStatus.Completed;
                    }
                    outbox.Send("ordering", Messages.BasketCompleted, data);
                    break;
                case Messages.ReleaseBasket:
                    if (checkout is null)
                        store.Add(new Checkout { Id = data.OrderId, UserId = data.UserId, Status = CheckoutStatus.Released });
                    else if (checkout.Status != CheckoutStatus.Completed) checkout.Status = CheckoutStatus.Released;
                    if (cart?.CheckoutId == data.OrderId) cart.CheckoutId = null;
                    outbox.Send("ordering", Messages.BasketReleased, data);
                    break;
                default: throw new InvalidOperationException("Unexpected basket message: " + message.Kind);
            }
            return Task.FromResult(true);
        }, cancellationToken);
}
