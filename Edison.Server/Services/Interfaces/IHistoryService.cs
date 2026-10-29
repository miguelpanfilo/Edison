using Edison.Common.Models;

namespace Edison.Server.Services.Interfaces;

public interface IHistoryService
{
    Task RegisterAsync(string username, string activityType, string detail);
    Task<IReadOnlyList<ActivityDto>> GetByUsernameAsync(string username);
}
