using Edison.Common.Models;
using Edison.Server.Persistence.Interfaces;

namespace Edison.Server.Persistence;

public class UserRepository : IUserRepository
{
    private readonly Dictionary<string, UserDto> _users = new();
    private readonly object _lock = new();

    public void Add(UserDto user)
    {
        lock (_lock)
            _users[user.Username] = user;
    }

    public UserDto? GetByUsername(string username)
    {
        lock (_lock)
            return _users.TryGetValue(username, out var user) ? user : null;
    }

    public bool Exists(string username)
    {
        lock (_lock)
            return _users.ContainsKey(username);
    }
}
