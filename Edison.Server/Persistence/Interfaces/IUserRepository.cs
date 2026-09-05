using Edison.Common.Models;

namespace Edison.Server.Persistence.Interfaces;

public interface IUserRepository
{
    void Add(UserDto user);
    UserDto? GetByUsername(string username);
    bool Exists(string username);
}
