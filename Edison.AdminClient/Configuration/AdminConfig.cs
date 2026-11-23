namespace Edison.AdminClient.Configuration;

public static class AdminConfig
{
    public static readonly string StatisticsGrpcUrl;

    static AdminConfig()
    {
        StatisticsGrpcUrl = ReadString("EDISON_ESTADISTICAS_GRPC", "http://localhost:5003");
    }

    private static string ReadString(string variable, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}
