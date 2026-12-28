using System.Globalization;
using System.Text.RegularExpressions;

namespace GameStatsManager.Models;

/// <summary>Reads and shows play time. Hours are stored as a number; people can type minutes too.</summary>
public static class PlayTime
{
    private static readonly Regex PlainNumber = new(@"^\d+(\.\d+)?$", RegexOptions.Compiled);

    private static readonly Regex WithUnits = new(
        @"^(?:(?<h>\d+(?:\.\d+)?)\s*(?:hours|hour|hrs|hr|h))?\s*(?:(?<m>\d+(?:\.\d+)?)\s*(?:minutes|minute|mins|min|m))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Accepts: 2.5 (hours), 45 min, 45m, 90 minutes, 2h, 1h 30m, 1 hour 30 minutes.
    /// A plain number means hours. Returns false for anything else (including negatives).
    /// </summary>
    public static bool TryParse(string? input, out double hours)
    {
        hours = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;
        string s = input.Trim();

        if (PlainNumber.IsMatch(s))
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out hours);

        var match = WithUnits.Match(s);
        if (!match.Success || (!match.Groups["h"].Success && !match.Groups["m"].Success)) return false;

        double total = 0;
        if (match.Groups["h"].Success)
            total += double.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
        if (match.Groups["m"].Success)
            total += double.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture) / 60.0;
        hours = total;
        return true;
    }

    /// <summary>Shows hours the way people say them: "45 min", "2h", "1h 30m".</summary>
    public static string Format(double hours)
    {
        long totalMinutes = (long)Math.Round(hours * 60, MidpointRounding.AwayFromZero);
        if (totalMinutes <= 0) return "0 min";
        long h = totalMinutes / 60, m = totalMinutes % 60;
        if (h == 0) return $"{m} min";
        if (m == 0) return $"{h}h";
        return $"{h}h {m:00}m";
    }
}
