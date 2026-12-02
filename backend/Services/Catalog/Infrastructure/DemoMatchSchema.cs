using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Catalog.Infrastructure;

internal static class DemoMatchSchema
{
    // Existing installations already have a Catalog database created by EnsureCreated.
    public static Task EnsureAsync(CatalogDbContext db) => db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "DemoMatches" (
            "Id" uuid PRIMARY KEY,
            "HostKeyHash" text NOT NULL,
            "GuestKeyHash" text,
            "HostTiles" integer NOT NULL,
            "GuestTiles" integer NOT NULL,
            "Version" integer NOT NULL
        );
        ALTER TABLE "DemoMatches"
            ADD COLUMN IF NOT EXISTS "Game" text NOT NULL DEFAULT 'Forest',
            ADD COLUMN IF NOT EXISTS "BoardSeed" integer NOT NULL DEFAULT 0,
            ADD COLUMN IF NOT EXISTS "HostBids" integer[] NOT NULL DEFAULT ARRAY[]::integer[],
            ADD COLUMN IF NOT EXISTS "GuestBids" integer[] NOT NULL DEFAULT ARRAY[]::integer[];
        """);
}
