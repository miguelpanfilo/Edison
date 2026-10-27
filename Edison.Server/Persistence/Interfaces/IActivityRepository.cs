using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IActivityRepository
{
    Task AddAsync(ActivityDto activity);

    Task<IReadOnlyList<ActivityDto>> GetByUsernameAsync(string username);
}
