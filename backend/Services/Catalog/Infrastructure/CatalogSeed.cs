using BobbyGames.Catalog.Core;
using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Catalog.Infrastructure;

public static class CatalogSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<CatalogDbContext>();
        if (!await db.Categories.AnyAsync())
            db.Categories.AddRange(new Category { Id = "company", Title = "для компании" }, new Category { Id = "duo", Title = "на двоих" }, new Category { Id = "kids", Title = "детские" }, new Category { Id = "strategy", Title = "стратегии" }, new Category { Id = "party", Title = "пати-игры" }, new Category { Id = "expand", Title = "дополнения" });
        if (!await db.Games.AnyAsync()) db.Games.AddRange(Games());
        await db.SaveChangesAsync();
    }

    private static Game[] Games() =>
    [
        New("hnefatafl", "Хнефатафл", ["duo", "strategy"], "хит", "2 игрока · 30 мин · 8+", 6490, "peri", true),
        New("gwent", "Гвинт", ["duo", "strategy"], "хит", "2 игрока · 30 мин · 12+", 3490, "cream"),
        New("card-wars", "Карточные войны", ["duo", "kids"], "пати", "Время приключений · 2 игрока · 30 мин · 8+", 2590, "acid"),
        New("carcassonne", "Каркассон", ["company"], "новинка", "2–5 игроков · 45 мин · 7+", 2490, "peri"),
        New("codenames", "Кодовые имена", ["company", "party"], "хит", "4–8 игроков · 15 мин · 10+", 1690, "acid"),
        New("arkham", "Ужас Аркхэма", ["strategy"], "предзаказ", "1–4 игрока · 180 мин · 14+", 7990, "cream"),
        New("patchwork", "Пэчворк", ["duo"], "на двоих", "2 игрока · 30 мин · 8+", 2190, "peri"),
        New("dobble", "Доббль", ["kids", "party"], "детские", "2–8 игроков · 15 мин · 6+", 1290, "acid"),
        New("ticket", "Билет на поезд", ["company", "kids"], "семья", "2–5 игроков · 60 мин · 8+", 4490, "cream"),
        New("munchkin", "Манчкин", ["company", "party"], "пати", "3–6 игроков · 90 мин · 10+", 1990, "peri"),
        New("wingspan", "Крылья", ["strategy", "duo"], "евро", "1–5 игроков · 70 мин · 10+", 5490, "acid"),
        New("carcassonne-inns", "Каркассон. Таверны", ["expand", "company"], "дополнение", "2–5 игроков · 45 мин · 7+", 1890, "cream")
    ];

    private static Game New(string id, string title, string[] cats, string tag, string meta, decimal price, string media, bool featured = false) => new() { Id = id, Title = title, Cats = cats, Tag = tag, Meta = meta, Price = price, Media = media, IsFeatured = featured };
}
