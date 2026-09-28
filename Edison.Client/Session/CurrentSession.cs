namespace Edison.Client.Session;

public static class CurrentSession
{
    public static string? Username { get; private set; }
    public static bool IsLoggedIn => Username != null;

    public static void Login(string username) => Username = username;
    public static void Logout() => Username = null;
}
