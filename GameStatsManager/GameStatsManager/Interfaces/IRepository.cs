using GameStatsManager.Models;

namespace GameStatsManager.Interfaces;

/// <summary>Repository pattern: hides how records are stored. Items are kept ordered by Id.</summary>
public interface IRepository<T> where T : BaseEntity
{
    IReadOnlyList<T> GetAll();
    T? GetById(int id);
    void Add(T item);
    bool Remove(int id);
    int NextId();
    void Load();
    void Save();
}
