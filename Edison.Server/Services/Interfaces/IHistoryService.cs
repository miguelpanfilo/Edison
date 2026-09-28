using Edison.Common.Models;

namespace Edison.Server.Services.Interfaces;

public interface IHistoryService
{
    void Register(string username, string activityType, string detail);

    IReadOnlyList<ActivityDto> GetByUsername(string username);
}
