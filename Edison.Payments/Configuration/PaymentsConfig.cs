using MySqlConnector;

namespace Edison.Payments.Configuration;

public static class PaymentsConfig
{
    public static readonly int RestPort;
    public static readonly string DbConnectionString;
    public static readonly string JwtSigningKey;
    public static readonly string JwtIssuer;
    public static readonly string JwtAudience;
    public static readonly string PrincipalGrpcUrl;
    public static readonly string InternalApiKey;
    public static readonly string WebhookUrl;
    public static readonly bool WebhookEnabled;
    public static readonly int WebhookMaxDelaySeconds;

    static PaymentsConfig()
    {
        RestPort = ReadInt("EDISON_PAGOS_PUERTO_REST", 5004);
        DbConnectionString = BuildDbConnectionString();
        JwtSigningKey = ReadRequired("EDISON_JWT_CLAVE");
        JwtIssuer = ReadString("EDISON_JWT_EMISOR", "edison");
        JwtAudience = ReadString("EDISON_JWT_DESTINATARIO", "edison");
        PrincipalGrpcUrl = ReadRequired("EDISON_PRINCIPAL_GRPC");
        InternalApiKey = ReadRequired("EDISON_CLAVE_INTERNA");
        WebhookUrl = ReadRequired("EDISON_WEBHOOK_URL");
        WebhookEnabled = ReadBool("EDISON_WEBHOOK_HABILITADO", true);
        WebhookMaxDelaySeconds = ReadInt("EDISON_WEBHOOK_RETARDO_MAX_SEGUNDOS", 300);
        if (JwtSigningKey.Length < 32)
        {
            Console.Error.WriteLine("Error: EDISON_JWT_CLAVE debe tener al menos 32 caracteres.");
            Environment.Exit(1);
        }
    }

    private static string BuildDbConnectionString()
    {
        MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder
        {
            Server = ReadRequired("DB_HOST"),
            Port = (uint)ReadInt("DB_PORT", 3306),
            Database = ReadRequired("DB_NAME"),
            UserID = ReadRequired("DB_USER"),
            Password = ReadRequired("DB_PASSWORD")
        };
        return builder.ConnectionString;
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

    private static bool ReadBool(string variable, bool defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value)) return defaultValue;
        return value.Trim().ToLowerInvariant() is "true" or "1" or "yes";
    }

    private static string ReadString(string variable, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}
