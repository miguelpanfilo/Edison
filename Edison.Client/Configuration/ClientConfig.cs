namespace Edison.Client.Configuration;

public static class ClientConfig
{
    public static readonly string ServerIp;
    public static readonly int ServerPort;

    static ClientConfig()
    {
        ServerIp = ReadString("EDISON_SERVIDOR_IP", "127.0.0.1");
        ServerPort = ReadInt("EDISON_SERVIDOR_PUERTO", 5000);
    }

    private static int ReadInt(string variable, int defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return int.TryParse(value, out int result) ? result : defaultValue;
    }

    private static string ReadString(string variable, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}
