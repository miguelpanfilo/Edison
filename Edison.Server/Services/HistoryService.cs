using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class HistoryService : IHistoryService
{
    private readonly IActivityRepository _activityRepository;

    public HistoryService(IActivityRepository activityRepository)
    {
        _activityRepository = activityRepository;
    }

    public void Register(string username, string activityType, string detail)
    {
        _activityRepository.Add(new ActivityDto
        {
            Username     = username,
            ActivityType = activityType,
            Timestamp    = DateTime.Now,
            Detail       = detail
        });
    }

    public IReadOnlyList<ActivityDto> GetByUsername(string username)
    {
        return _activityRepository.GetByUsername(username);
    }
}
