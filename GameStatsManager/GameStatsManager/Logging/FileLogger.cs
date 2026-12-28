using GameStatsManager.Interfaces;

namespace GameStatsManager.Logging;

/// <summary>Singleton text-file logger (thread-safe, never throws).</summary>
public sealed class FileLogger : IAppLogger
{
    private static readonly Lazy<FileLogger> _instance = new(() => new FileLogger());
    public static FileLogger Instance => _instance.Value;

    private readonly object _lock = new();
    private string _path = Path.Combine(AppContext.BaseDirectory, "Data", "activity.txt");

    private FileLogger() { }

    public void Configure(string path) { lock (_lock) _path = path; }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

    private void Write(string level, string message)
    {
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"(logging failed: {e.Message})");
            }
        }
    }
}

/// <summary>Logger that discards everything (used by default / in tests).</summary>
public sealed class NullLogger : IAppLogger
{
    public void Info(string message) { }
    public void Warn(string message) { }
    public void Error(string message, Exception? ex = null) { }
}
