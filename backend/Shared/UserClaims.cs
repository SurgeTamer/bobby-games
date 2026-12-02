using System.Security.Claims;

namespace BobbyGames.Shared;

public static class UserClaims
{
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirst("sub")?.Value, out var id)
            ? id : throw new UnauthorizedAccessException("JWT does not contain a valid user id");

    public static bool IsAdmin(this ClaimsPrincipal principal) => principal.IsInRole("admin");
}
