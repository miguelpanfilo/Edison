using Edison.Common.Protocol;

namespace Edison.Server.Services.Interfaces;

public interface IAuthService
{
    StatusCode Register(string username, string password);
    StatusCode Login(string username, string password);
    StatusCode Logout(string username);
}
