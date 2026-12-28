using System.Globalization;
using GameStatsManager.Models;

namespace GameStatsManager.UI;

/// <summary>Thrown when the user types "cancel" at any prompt.</summary>
public class InputCancelledException : Exception
{
    public InputCancelledException() : base("Cancelled.") { }
}

/// <summary>
/// Validated console input. Every method re-prompts until the value is valid,
/// explains exactly what was wrong, and lets the user type "cancel" to go back.
/// </summary>
public static class InputReader
{
    private const int DefaultMaxLength = 100;

    public static string ReadString(string prompt, bool allowEmpty = false, int maxLength = DefaultMaxLength)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            string? line = Console.ReadLine();
            if (line == null) throw new EndOfStreamException("Input closed.");
            line = line.Trim();

            if (line.Equals("cancel", StringComparison.OrdinalIgnoreCase)) throw new InputCancelledException();
            if (line.Length == 0 && !allowEmpty)
            {
                Console.WriteLine("  This cannot be empty. Type a value, or 'cancel' to go back.");
                continue;
            }
            if (line.Length > maxLength)
            {
                Console.WriteLine($"  That is too long ({line.Length} characters). The maximum is {maxLength}.");
                continue;
            }
            return line;
        }
    }

    /// <summary>Like ReadString, but pressing Enter is allowed (returns an empty string).</summary>
    public static string ReadOptional(string prompt) => ReadString(prompt, allowEmpty: true);

    public static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            string s = ReadString(prompt);
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                if (value >= min && value <= max) return value;
                Console.WriteLine($"  {value} is out of range. {IntRangeText(min, max)}");
            }
            else
            {
                Console.WriteLine($"  '{s}' is not a whole number. {IntRangeText(min, max)}");
            }
        }
    }

    /// <summary>Reads a whole number, or returns the default when the user just presses Enter.</summary>
    public static int ReadIntOrDefault(string prompt, int min, int max, int defaultValue)
    {
        while (true)
        {
            string s = ReadString(prompt, allowEmpty: true);
            if (s.Length == 0) return defaultValue;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                && value >= min && value <= max) return value;
            Console.WriteLine($"  '{s}' is not valid. {IntRangeText(min, max)} Or press Enter for {defaultValue}.");
        }
    }

    public static double ReadDouble(string prompt, double min, double max)
    {
        while (true)
        {
            string s = ReadString(prompt);
            if (s.Contains(','))
            {
                Console.WriteLine("  Use a dot for decimals, for example 2.5, not a comma.");
                continue;
            }
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                || !double.IsFinite(value))
            {
                Console.WriteLine($"  '{s}' is not a valid number. Enter a number such as 2.5.");
                continue;
            }
            if (value < min || value > max)
            {
                Console.WriteLine($"  {value:0.##} is out of range. Enter a number from {min:0.##} to {max:0.##}.");
                continue;
            }
            return value;
        }
    }

    /// <summary>
    /// Reads a play time. Accepts hours (2.5) or minutes (45 min, 1h 30m, 90 minutes).
    /// Returns the time as hours and re-prompts until it is valid and not above maxHours.
    /// </summary>
    public static double ReadHours(string prompt, double maxHours)
    {
        while (true)
        {
            string s = ReadString(prompt);
            if (TryReadHours(s, maxHours, out double hours)) return hours;
        }
    }

    /// <summary>Like ReadHours, but pressing Enter returns null (keep the current value).</summary>
    public static double? ReadHoursOrKeep(string prompt, double maxHours)
    {
        while (true)
        {
            string s = ReadString(prompt, allowEmpty: true);
            if (s.Length == 0) return null;
            if (TryReadHours(s, maxHours, out double hours)) return hours;
        }
    }

    /// <summary>Checks one typed play time; prints what is wrong and returns false if it cannot be used.</summary>
    private static bool TryReadHours(string s, double maxHours, out double hours)
    {
        hours = 0;
        if (s.Contains(','))
        {
            Console.WriteLine("  Use a dot for decimals, for example 2.5, not a comma.");
            return false;
        }
        if (!PlayTime.TryParse(s, out hours))
        {
            Console.WriteLine($"  '{s}' is not a valid time. Examples: 2.5 (hours), 45 min, 90 minutes, 1h 30m.");
            return false;
        }
        if (hours > maxHours)
        {
            Console.WriteLine($"  {PlayTime.Format(hours)} is more than the limit of {PlayTime.Format(maxHours)}. Enter a shorter time.");
            return false;
        }
        return true;
    }

    public static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            string s = ReadString(prompt).ToLowerInvariant();
            if (s is "y" or "yes") return true;
            if (s is "n" or "no") return false;
            Console.WriteLine("  Please type y (yes) or n (no).");
        }
    }

    private static string IntRangeText(int min, int max)
    {
        bool hasMin = min != int.MinValue, hasMax = max != int.MaxValue;
        if (hasMin && hasMax) return $"Enter a whole number from {min} to {max}.";
        if (hasMin) return $"Enter a whole number of {min} or more.";
        if (hasMax) return $"Enter a whole number of {max} or less.";
        return "Enter a whole number.";
    }
}
