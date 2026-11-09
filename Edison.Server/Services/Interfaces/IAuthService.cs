using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IAuthService
{
    Task<StatusCode> RegisterAsync(string username, string password);
    Task<StatusCode> LoginAsync(string username, string password);
    StatusCode Logout(string username);
    Task<string?> AuthenticateAsync(string username, string password);
}
