namespace BobbyGames.Basket.Core;

public sealed class Cart
{
    public Guid Id { get; set; }
    public Guid? CheckoutId { get; set; }
    public List<CartItem> Items { get; set; } = [];
}

public sealed class CartItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CartId { get; set; }
    public required string GameId { get; set; }
    public required string Title { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public enum CheckoutStatus { Locked, Completed, Released, Rejected }

public sealed class Checkout
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public CheckoutStatus Status { get; set; }
    public List<CheckoutItem> Items { get; set; } = [];
}

public sealed class CheckoutItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CheckoutId { get; set; }
    public required string GameId { get; set; }
    public int Quantity { get; set; }
}
