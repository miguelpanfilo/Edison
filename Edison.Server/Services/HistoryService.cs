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

    public Task RegisterAsync(string username, string activityType, string detail)
    {
        return _activityRepository.AddAsync(new ActivityDto
        {
            Username     = username,
            ActivityType = activityType,
            Timestamp    = DateTime.Now,
            Detail       = detail
        });
    }

    public Task<IReadOnlyList<ActivityDto>> GetByUsernameAsync(string username)
    {
        return _activityRepository.GetByUsernameAsync(username);
    }
}
