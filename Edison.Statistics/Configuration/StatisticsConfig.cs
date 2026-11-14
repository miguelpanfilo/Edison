namespace Edison.Statistics.Configuration;

public static class StatisticsConfig
{
    public static readonly string RabbitHost;
    public static readonly int RabbitPort;
    public static readonly string RabbitUser;
    public static readonly string RabbitPassword;
    public static readonly string MainServerGrpcUrl;
    public static readonly string InternalApiKey;
    public static readonly string StateFile;
    public static readonly int GrpcPort;

    static StatisticsConfig()
    {
        RabbitHost = ReadString("RABBITMQ_HOST", "localhost");
        RabbitPort = ReadInt("RABBITMQ_PORT", 5672);
        RabbitUser = ReadRequired("RABBITMQ_USER");
        RabbitPassword = ReadRequired("RABBITMQ_PASSWORD");
        MainServerGrpcUrl = ReadString("EDISON_PRINCIPAL_GRPC", "http://localhost:5002");
        InternalApiKey = ReadRequired("EDISON_CLAVE_INTERNA");
        StateFile = ReadString("EDISON_ESTADISTICAS_ARCHIVO", Path.Combine("Estadisticas", "estadisticas.json"));
        GrpcPort = ReadInt("EDISON_ESTADISTICAS_PUERTO_GRPC", 5003);
    }

    private static string ReadRequired(string variable)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
        {
            Console.Error.WriteLine($"Error: la variable de entorno requerida '{variable}' no está definida.");
            Environment.Exit(1);
        }
        return value!;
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
