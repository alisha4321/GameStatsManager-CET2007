namespace GameStatsManager.Exceptions;

/// <summary>Base type for all expected, user-facing application errors.</summary>
public class GameStatsException : Exception
{
    public GameStatsException(string message) : base(message) { }
    public GameStatsException(string message, Exception inner) : base(message, inner) { }
}

public class ValidationException : GameStatsException
{
    public ValidationException(string message) : base(message) { }
}

public class DuplicateEntityException : GameStatsException
{
    public DuplicateEntityException(string message) : base(message) { }
}

public class EntityNotFoundException : GameStatsException
{
    public EntityNotFoundException(string message) : base(message) { }
}

public class PersistenceException : GameStatsException
{
    public PersistenceException(string message, Exception inner) : base(message, inner) { }
}
