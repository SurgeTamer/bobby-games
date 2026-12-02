using System.ComponentModel.DataAnnotations;
using BobbyGames.Basket.Core;
using BobbyGames.Shared;

namespace BobbyGames.Basket.Application;

public interface IBasketStore : IUnitOfWork
{
    Cart? FindCart(Guid userId);
    Checkout? FindCheckout(Guid orderId);
}

public interface ICatalogClient
{
    Task<ProductSnapshot> GetGameAsync(string gameId, CancellationToken cancellationToken);
}

public sealed record ProductSnapshot(string Id, string Title, decimal Price, int Available);
public sealed record AddCartItemRequest([Required, StringLength(80)] string GameId, [Range(1, 100)] int Quantity = 1);
public sealed record ChangeQuantityRequest([Range(1, 100)] int Quantity);
public sealed record CartLineDto(Guid Id, string GameId, string Title, decimal Price, int Quantity);
public sealed record CartDto(IReadOnlyList<CartLineDto> Items, decimal Total, bool IsLocked);
