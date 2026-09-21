using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IActivityRepository
{
    void Add(ActivityDto activity);

    IReadOnlyList<ActivityDto> GetByUsername(string username);
}
