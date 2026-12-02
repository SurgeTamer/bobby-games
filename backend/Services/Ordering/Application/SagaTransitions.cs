using BobbyGames.Ordering.Core;
using BobbyGames.Shared;

namespace BobbyGames.Ordering.Application;

public static class SagaTransitions
{
    public static void Compensate(Order order, IMessageOutbox outbox, string reason)
    {
        order.Step = CheckoutStep.Compensating;
        order.Status = OrderStatus.Cancelling;
        order.FailureReason = reason;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.RecordHistory(OrderHistoryKind.StepChanged, reason);
        outbox.Send("catalog", Messages.ReleaseStock, new CheckoutMessage(order.Id, order.UserId));
        outbox.Send("basket", Messages.ReleaseBasket, new CheckoutMessage(order.Id, order.UserId));
    }

    public static void Advance(Order order, BusEnvelope message, IMessageOutbox outbox)
    {
        var data = message.Data;
        if (order.Step == CheckoutStep.Compensating)
        {
            if (message.Kind == Messages.StockReleased && !order.StockReleased) order.StockReleased = true;
            else if (message.Kind == Messages.BasketReleased && !order.BasketReleased) order.BasketReleased = true;
            else return;

            order.UpdatedAt = DateTimeOffset.UtcNow;
            order.RecordHistory(OrderHistoryKind.CompensationProgress, message.Kind);
            if (order.StockReleased && order.BasketReleased)
            {
                order.Step = CheckoutStep.Cancelled;
                order.Status = OrderStatus.Cancelled;
                order.RecordHistory(OrderHistoryKind.StepChanged);
            }
            return;
        }

        switch (order.Step, message.Kind)
        {
            case (CheckoutStep.WaitingForBasket, Messages.BasketLocked):
                foreach (var line in data.Items ?? [])
                    order.Items.Add(new OrderItem { GameId = line.GameId, Title = "", Price = 0, Quantity = line.Quantity });
                order.Step = CheckoutStep.WaitingForStock;
                outbox.Send("catalog", Messages.ReserveStock, data);
                break;
            case (CheckoutStep.WaitingForBasket, Messages.BasketRejected):
            case (CheckoutStep.WaitingForStock, Messages.StockRejected):
            case (CheckoutStep.WaitingForCommit, Messages.StockRejected):
                Compensate(order, outbox, data.Error ?? "Не удалось оформить заказ");
                return;
            case (CheckoutStep.WaitingForStock, Messages.StockReserved):
                var lines = data.Items ?? [];
                foreach (var line in lines)
                {
                    var item = order.Items.Single(x => x.GameId == line.GameId);
                    item.Title = line.Title;
                    item.Price = line.Price;
                }
                order.Total = order.Items.Sum(x => x.Price * x.Quantity);
                order.Step = CheckoutStep.WaitingForCommit;
                outbox.Send("catalog", Messages.CommitStock, new CheckoutMessage(order.Id, order.UserId));
                break;
            case (CheckoutStep.WaitingForCommit, Messages.StockCommitted):
                order.Step = CheckoutStep.WaitingForBasketCompletion;
                outbox.Send("basket", Messages.CompleteBasket, new CheckoutMessage(order.Id, order.UserId));
                break;
            case (CheckoutStep.WaitingForBasketCompletion, Messages.BasketCompleted):
                order.Step = CheckoutStep.Completed;
                order.Status = OrderStatus.Accepted;
                break;
            default: return; // Delayed or duplicate reply from an earlier step.
        }
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.RecordHistory(OrderHistoryKind.StepChanged);
    }
}
