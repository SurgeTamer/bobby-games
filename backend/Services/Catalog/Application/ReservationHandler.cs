using BobbyGames.Catalog.Core;
using BobbyGames.Shared;

namespace BobbyGames.Catalog.Application;

public sealed class ReservationHandler(ICatalogStore store, IMessageOutbox outbox) : IMessageHandler
{
    public Task HandleAsync(BusEnvelope message, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
        {
            var data = message.Data;
            var reservation = store.FindReservation(data.OrderId);
            switch (message.Kind)
            {
                case Messages.ReserveStock:
                    Reserve(data, reservation);
                    break;
                case Messages.CommitStock:
                    if (reservation is null || reservation.Status is ReservationStatus.Released or ReservationStatus.Rejected)
                        Reply(Messages.StockRejected, data, error: "Резерв уже отменён");
                    else
                    {
                        if (reservation.Status == ReservationStatus.Reserved)
                        {
                            foreach (var item in reservation.Items)
                            {
                                var game = FindGame(item.GameId);
                                game.Stock -= item.Quantity;
                                game.Reserved -= item.Quantity;
                            }
                            reservation.Status = ReservationStatus.Committed;
                        }
                        Reply(Messages.StockCommitted, data);
                    }
                    break;
                case Messages.ReleaseStock:
                    if (reservation is null)
                        store.Add(new Reservation { Id = data.OrderId, UserId = data.UserId, Status = ReservationStatus.Released });
                    else if (reservation.Status is ReservationStatus.Reserved or ReservationStatus.Committed)
                    {
                        foreach (var item in reservation.Items)
                        {
                            var game = FindGame(item.GameId);
                            if (reservation.Status == ReservationStatus.Committed) game.Stock += item.Quantity;
                            else game.Reserved -= item.Quantity;
                        }
                        reservation.Status = ReservationStatus.Released;
                    }
                    Reply(Messages.StockReleased, data);
                    break;
                default: throw new InvalidOperationException("Unexpected catalog message: " + message.Kind);
            }
            return Task.FromResult(true);
        }, cancellationToken);

    private void Reserve(CheckoutMessage data, Reservation? existing)
    {
        if (existing is not null)
        {
            if (existing.Status is ReservationStatus.Released or ReservationStatus.Rejected)
                Reply(Messages.StockRejected, data, error: "Резерв отклонён или отменён");
            else Reply(Messages.StockReserved, data, existing.Items.Select(x => new CheckoutLine(x.GameId, x.Quantity, x.Title, x.Price)).ToArray());
            return;
        }

        var requested = data.Items ?? [];
        var ids = requested.Select(x => x.GameId).ToArray();
        var games = store.GetGamesByIds(ids).ToDictionary(x => x.Id);
        var valid = requested.Length > 0 && requested.Select(x => x.GameId).Distinct().Count() == requested.Length &&
            requested.All(x => x.Quantity is > 0 and <= 100 && games.TryGetValue(x.GameId, out var game) && game.Stock - game.Reserved >= x.Quantity);
        var reservation = new Reservation { Id = data.OrderId, UserId = data.UserId,
            Status = valid ? ReservationStatus.Reserved : ReservationStatus.Rejected };
        if (valid)
        {
            foreach (var item in requested)
            {
                var game = games[item.GameId];
                game.Reserved += item.Quantity;
                reservation.Items.Add(new ReservationLine { GameId = game.Id, Title = game.Title, Price = game.Price, Quantity = item.Quantity });
            }
        }
        store.Add(reservation);
        Reply(valid ? Messages.StockReserved : Messages.StockRejected, data,
            reservation.Items.Select(x => new CheckoutLine(x.GameId, x.Quantity, x.Title, x.Price)).ToArray(),
            valid ? null : "Некоторых товаров нет в наличии");
    }

    private Game FindGame(string id) => store.FindGame(id) ?? throw new InvalidOperationException("Reserved game is missing: " + id);
    private void Reply(string kind, CheckoutMessage data, CheckoutLine[]? items = null, string? error = null) =>
        outbox.Send("ordering", kind, new CheckoutMessage(data.OrderId, data.UserId, items, error));
}
