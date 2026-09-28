using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly object _lock = new();

    public AuthService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public StatusCode Register(string username, string password)
    {
        lock (_lock)
        {
            if (_userRepository.Exists(username))
                return StatusCode.UserAlreadyExists;

            _userRepository.Add(new UserDto { Username = username, Password = password });
            return StatusCode.Ok;
        }
    }

    public StatusCode Login(string username, string password)
    {
        lock (_lock)
        {
            var user = _userRepository.GetByUsername(username);
            if (user == null || user.Password != password)
                return StatusCode.InvalidCredentials;

            return StatusCode.Ok;
        }
    }

    public StatusCode Logout(string username)
    {
        return StatusCode.Ok;
    }
}
