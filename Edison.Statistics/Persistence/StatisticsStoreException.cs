namespace Edison.Statistics.Persistence;

public class StatisticsStoreException : Exception
{
    public bool IsCorrupted { get; }

    public StatisticsStoreException(string message, bool isCorrupted = false, Exception? innerException = null)
        : base(message, innerException)
    {
        IsCorrupted = isCorrupted;
    }
}
