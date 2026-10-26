using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IUserRepository
{
    Task AddAsync(UserDto user);
    Task<UserDto?> GetByUsernameAsync(string username);
    Task<bool> ExistsAsync(string username);
}
