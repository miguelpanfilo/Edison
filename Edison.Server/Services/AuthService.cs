using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;

    public AuthService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public StatusCode Register(string username, string password)
    {
        if (_userRepository.Exists(username))
            return StatusCode.UserAlreadyExists;

        _userRepository.Add(new UserDto { Username = username, Password = password });
        return StatusCode.Ok;
    }
}
