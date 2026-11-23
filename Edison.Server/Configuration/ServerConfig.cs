using MySqlConnector;

namespace Edison.Server.Configuration;

public static class ServerConfig
{
    public static readonly int Port;
    public static readonly int RestPort;
    public static readonly int GrpcPort;
    public static readonly string ImagesFolder;
    public static readonly string ReceiptsFolder;
    public static readonly int ReservationConfirmationSeconds;
    public static readonly string DbConnectionString;
    public static readonly bool LoadSampleData;
    public static readonly string InternalApiKey;
    public static readonly string JwtSigningKey;
    public static readonly string JwtIssuer;
    public static readonly string JwtAudience;
    public static readonly int JwtDurationMinutes;
    public static readonly string RabbitHost;
    public static readonly int RabbitPort;
    public static readonly string RabbitUser;
    public static readonly string RabbitPassword;

    static ServerConfig()
    {
        Port = ReadInt("EDISON_PUERTO", 5000);
        RestPort = ReadInt("EDISON_PUERTO_REST", 5001);
        GrpcPort = ReadInt("EDISON_PUERTO_GRPC", 5002);
        ImagesFolder = ReadString("EDISON_CARPETA_IMAGENES", "Imagenes");
        ReceiptsFolder = ReadString("EDISON_CARPETA_COMPROBANTES", "Comprobantes");
        ReservationConfirmationSeconds = ReadInt("EDISON_TIEMPO_CONFIRMACION_SEGUNDOS", 10);
        DbConnectionString = BuildDbConnectionString();
        LoadSampleData = ReadBool("EDISON_CARGAR_DATOS", false);
        InternalApiKey = ReadRequired("EDISON_CLAVE_INTERNA");
        JwtSigningKey = ReadRequired("EDISON_JWT_CLAVE");
        JwtIssuer = ReadString("EDISON_JWT_EMISOR", "edison");
        JwtAudience = ReadString("EDISON_JWT_DESTINATARIO", "edison");
        JwtDurationMinutes = ReadInt("EDISON_JWT_DURACION_MINUTOS", 60);
        if (JwtSigningKey.Length < 32)
        {
            Console.Error.WriteLine("Error: EDISON_JWT_CLAVE debe tener al menos 32 caracteres.");
            Environment.Exit(1);
        }
        RabbitHost = ReadString("RABBITMQ_HOST", "localhost");
        RabbitPort = ReadInt("RABBITMQ_PORT", 5672);
        RabbitUser = ReadRequired("RABBITMQ_USER");
        RabbitPassword = ReadRequired("RABBITMQ_PASSWORD");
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

    private static string ReadString(string variable, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static bool ReadBool(string variable, bool defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        return bool.TryParse(value, out bool result) ? result : defaultValue;
    }
}
