using System.Text.Json;
using GameStatsManager.Exceptions;
using GameStatsManager.Interfaces;
using GameStatsManager.Models;

namespace GameStatsManager.Persistence;

/// <summary>
/// Generic JSON-file repository with defensive file I/O:
/// missing, empty, unreadable, wrongly shaped and partly damaged files are all handled.
/// </summary>
public class JsonRepository<T> : IRepository<T> where T : BaseEntity
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;
    private readonly IAppLogger _logger;
    private readonly Func<T, string?>? _validator;
    private List<T> _items = new();

    /// <summary>Plain-English note about problems found by the last Load(); null when all was fine.</summary>
    public string? LoadMessage { get; private set; }

    public JsonRepository(string path, IAppLogger logger, Func<T, string?>? validator = null)
    {
        _path = path;
        _logger = logger;
        _validator = validator;
    }

    public IReadOnlyList<T> GetAll() => _items.AsReadOnly();

    public T? GetById(int id) => _items.FirstOrDefault(i => i.Id == id);

    public int NextId() => _items.Count == 0 ? 1 : _items.Max(i => i.Id) + 1;

    public void Add(T item)
    {
        if (item.Id <= 0) item.Id = NextId();
        if (_items.Any(i => i.Id == item.Id))
            throw new DuplicateEntityException($"Id {item.Id} already exists.");
        _items.Add(item);
        _items.Sort((a, b) => a.Id.CompareTo(b.Id)); // keep ordered for binary search
    }

    public bool Remove(int id)
    {
        var item = GetById(id);
        return item != null && _items.Remove(item);
    }

    public void Load()
    {
        LoadMessage = null;
        string fileName = Path.GetFileName(_path);

        if (!File.Exists(_path))
        {
            _logger.Warn($"Data file not found ({fileName}); starting empty.");
            _items = new List<T>();
            return;
        }

        string json;
        try
        {
            json = File.ReadAllText(_path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Error($"Cannot read {_path}", ex);
            throw new PersistenceException(
                $"Could not read '{fileName}': {ex.Message} Close any program that is using the file, then start again.", ex);
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            _logger.Warn($"{fileName} is empty; starting empty.");
            _items = new List<T>();
            LoadMessage = $"'{fileName}' was empty, so the program started with no records.";
            return;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            StartEmptyAfterBackup("it is not valid JSON", ex);
            return;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                StartEmptyAfterBackup("it does not contain a list of records", null);
                return;
            }

            // Read record by record so one damaged record cannot hide all the good ones.
            var good = new List<T>();
            int skipped = 0, row = 0;
            foreach (var element in document.RootElement.EnumerateArray())
            {
                row++;
                T? item = default;
                string? problem;
                try
                {
                    item = element.Deserialize<T>(Options);
                    problem = item == null ? "the record is empty"
                            : item.Id <= 0 ? "the Id must be 1 or higher"
                            : _validator?.Invoke(item);
                }
                catch (Exception ex) when (ex is JsonException or NotSupportedException)
                {
                    problem = "it could not be read (" + ex.Message + ")";
                }

                if (problem != null)
                {
                    skipped++;
                    _logger.Warn($"Skipped record {row} in {fileName}: {problem}.");
                    continue;
                }
                good.Add(item!);
            }

            if (good.Count == 0 && skipped > 0)
            {
                StartEmptyAfterBackup("none of its records could be read", null);
                return;
            }

            var unique = good.GroupBy(i => i.Id).Select(g => g.First()).OrderBy(i => i.Id).ToList();
            int duplicates = good.Count - unique.Count;
            if (duplicates > 0) _logger.Warn($"Skipped {duplicates} record(s) with a repeated Id in {fileName}.");
            skipped += duplicates;
            _items = unique;

            if (skipped > 0)
            {
                string backup = BackupDamagedFile();
                LoadMessage = $"{skipped} damaged record(s) in '{fileName}' were skipped. " +
                              $"The original file was kept as '{Path.GetFileName(backup)}'.";
                _logger.Warn(LoadMessage);
            }
            _logger.Info($"Loaded {_items.Count} record(s) from {fileName}.");
        }
    }

    public void Save()
    {
        string fileName = Path.GetFileName(_path);
        string temp = _path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(_items, Options));
            if (File.Exists(_path)) File.Copy(_path, _path + ".bak", true); // keep the previous good version
            File.Move(temp, _path, true);                                   // replace only after a successful write
            _logger.Info($"Saved {_items.Count} record(s) to {fileName}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            try { if (File.Exists(temp)) File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { /* best effort */ }

            _logger.Error($"Cannot write {_path}", ex);
            throw new PersistenceException(
                $"Could not save '{fileName}': {ex.Message} Your change is kept in memory for now. " +
                "Check the disk space and folder permissions, then try again.", ex);
        }
    }

    /// <summary>Copies the damaged file to a new, time-stamped name so earlier backups are never overwritten.</summary>
    private string BackupDamagedFile()
    {
        string backup = $"{_path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss-fff}";
        try { File.Copy(_path, backup, false); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Warn($"Could not create a backup of {Path.GetFileName(_path)}: {ex.Message}");
        }
        return backup;
    }

    private void StartEmptyAfterBackup(string reason, Exception? ex)
    {
        string fileName = Path.GetFileName(_path);
        string backup = BackupDamagedFile();
        _items = new List<T>();
        LoadMessage = $"'{fileName}' could not be used because {reason}. " +
                      $"A copy was saved as '{Path.GetFileName(backup)}' and the program started with no records.";
        _logger.Error(LoadMessage, ex);
    }
}
