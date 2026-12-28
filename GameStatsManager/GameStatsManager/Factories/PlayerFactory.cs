using GameStatsManager.Exceptions;
using GameStatsManager.Models;

namespace GameStatsManager.Factories;

/// <summary>Factory pattern: creates the correct Player subclass from a tier name.</summary>
public static class PlayerFactory
{
    public static bool IsValidTier(string? tier) => Normalize(tier) != null;

    private static string? Normalize(string? tier) => (tier ?? "").Trim().ToLowerInvariant() switch
    {
        "standard" or "s" or "1" => "standard",
        "premium" or "p" or "2" => "premium",
        _ => null
    };

    public static Player Create(string tier, int id, string username)
    {
        Player player = Normalize(tier) switch
        {
            "standard" => new StandardPlayer(),
            "premium" => new PremiumPlayer(),
            _ => throw new ValidationException($"Unknown player tier '{tier}'. Enter 1 (Standard) or 2 (Premium).")
        };
        player.Id = id;
        player.Username = username;
        player.JoinedOn = DateTime.Now;
        return player;
    }
}
