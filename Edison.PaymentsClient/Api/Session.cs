namespace Edison.PaymentsClient.Api;

public class Session
{
    public string? Username { get; private set; }
    public string? Token { get; private set; }
    public bool IsActive => Token != null;

    public void Start(string username, string token)
    {
        Username = username;
        Token = token;
    }

    public void End()
    {
        Username = null;
        Token = null;
    }
}
