using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class ActivityRepository : IActivityRepository
{
    private readonly List<ActivityDto> _activities = new();
    private readonly object _lock = new();

    public void Add(ActivityDto activity)
    {
        lock (_lock)
            _activities.Add(activity);
    }

    public IReadOnlyList<ActivityDto> GetByUsername(string username)
    {
        lock (_lock)
            return _activities.Where(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)).ToList().AsReadOnly();
    }
}
