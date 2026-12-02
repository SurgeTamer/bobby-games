using System.Net;
using BobbyGames.Basket.Application;
using BobbyGames.Shared;

namespace BobbyGames.Basket.Infrastructure;

public sealed class CatalogClient(HttpClient http) : ICatalogClient
{
    public async Task<ProductSnapshot> GetGameAsync(string gameId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync("api/games/" + Uri.EscapeDataString(gameId), cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) throw new NotFoundException("Игра не найдена");
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<ProductSnapshot>(cancellationToken)
                ?? throw new HttpRequestException("Empty catalog response");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Каталог временно недоступен");
        }
    }
}
