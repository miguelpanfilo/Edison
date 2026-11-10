namespace Edison.Statistics.Persistence;

public class StatisticsStoreException : Exception
{
    // True when the file content is invalid; false when it could not be accessed (permissions, disk).
    public bool IsCorrupted { get; }

    public StatisticsStoreException(string message, bool isCorrupted = false, Exception? innerException = null)
        : base(message, innerException)
    {
        IsCorrupted = isCorrupted;
    }
}
