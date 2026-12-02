using BobbyGames.Basket.Core;
using BobbyGames.Shared;

namespace BobbyGames.Basket.Application;

public sealed class BasketService(IBasketStore store, ICatalogClient catalog)
{
    public CartDto Get(Guid userId) => ToDto(store.FindCart(userId));

    public async Task<CartDto> AddAsync(Guid userId, AddCartItemRequest request, CancellationToken cancellationToken)
    {
        ValidateQuantity(request.Quantity);
        var product = await catalog.GetGameAsync(request.GameId, cancellationToken);
        return await store.AtomicAsync("basket:" + userId, () =>
        {
            var cart = store.FindCart(userId);
            if (cart is null) { cart = new Cart { Id = userId }; store.Add(cart); }
            EnsureEditable(cart);
            var item = cart.Items.SingleOrDefault(x => x.GameId == request.GameId);
            var quantity = (item?.Quantity ?? 0) + request.Quantity;
            ValidateQuantity(quantity);
            if (quantity > product.Available) throw new ConflictException("Недостаточно товара в наличии");
            if (item is null)
            {
                if (cart.Items.Count >= 100) throw new ValidationException("В корзине может быть не более 100 разных игр");
                cart.Items.Add(new CartItem { GameId = product.Id, Title = product.Title, Price = product.Price, Quantity = quantity });
            }
            else { item.Quantity = quantity; item.Title = product.Title; item.Price = product.Price; }
            return Task.FromResult(ToDto(cart));
        }, cancellationToken);
    }

    public Task<CartDto> UpdateAsync(Guid userId, Guid itemId, int quantity, CancellationToken cancellationToken) =>
        store.AtomicAsync("basket:" + userId, () =>
        {
            ValidateQuantity(quantity);
            var cart = FindCart(userId);
            EnsureEditable(cart);
            var item = cart.Items.SingleOrDefault(x => x.Id == itemId) ?? throw new NotFoundException("Товар в корзине не найден");
            item.Quantity = quantity;
            return Task.FromResult(ToDto(cart));
        }, cancellationToken);

    public Task<CartDto> DeleteAsync(Guid userId, Guid itemId, CancellationToken cancellationToken) =>
        store.AtomicAsync("basket:" + userId, () =>
        {
            var cart = FindCart(userId);
            EnsureEditable(cart);
            var item = cart.Items.SingleOrDefault(x => x.Id == itemId) ?? throw new NotFoundException("Товар в корзине не найден");
            store.Remove(item);
            cart.Items.Remove(item);
            return Task.FromResult(ToDto(cart));
        }, cancellationToken);

    private Cart FindCart(Guid userId) => store.FindCart(userId) ?? throw new NotFoundException("Корзина не найдена");
    private static void ValidateQuantity(int quantity)
    {
        if (quantity is < 1 or > 100) throw new ValidationException("Количество должно быть от 1 до 100");
    }
    private static void EnsureEditable(Cart cart)
    {
        if (cart.CheckoutId is not null) throw new ConflictException("Корзина оформляется. Дождитесь завершения заказа");
    }
    private static CartDto ToDto(Cart? cart)
    {
        var items = cart?.Items.Select(x => new CartLineDto(x.Id, x.GameId, x.Title, x.Price, x.Quantity)).ToArray() ?? [];
        return new CartDto(items, items.Sum(x => x.Price * x.Quantity), cart?.CheckoutId is not null);
    }
}
