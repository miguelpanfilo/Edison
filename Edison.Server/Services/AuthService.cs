using Edison.Common.Models;
using Edison.Common.Protocol;
using Edison.Server.Persistence.Interfaces;
using Edison.Server.Services.Interfaces;

namespace Edison.Server.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly SemaphoreSlim _registerLock = new(1, 1);

    public AuthService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<StatusCode> RegisterAsync(string username, string password)
    {
        await _registerLock.WaitAsync();
        try
        {
            if (await _userRepository.ExistsAsync(username))
                return StatusCode.UserAlreadyExists;

            await _userRepository.AddAsync(new UserDto { Username = username, Password = password });
            return StatusCode.Ok;
        }
        finally
        {
            _registerLock.Release();
        }
    }

    public async Task<string?> AuthenticateAsync(string username, string password)
    {
        UserDto? user = await _userRepository.GetByUsernameAsync(username);
        if (user == null || user.Password != password)
            return null;

        return user.Username;
    }

    public async Task<StatusCode> LoginAsync(string username, string password)
    {
        string? authenticatedUsername = await AuthenticateAsync(username, password);
        return authenticatedUsername == null
            ? StatusCode.InvalidCredentials
            : StatusCode.Ok;
    }

    public StatusCode Logout(string username)
    {
        return StatusCode.Ok;
    }
}
