namespace Edison.Receipts.Configuration;

public static class ReceiptsConfig
{
    public static readonly string RabbitHost;
    public static readonly int RabbitPort;
    public static readonly string RabbitUser;
    public static readonly string RabbitPassword;
    public static readonly string ReceiptsFolder;
    public static readonly TimeSpan GenerationDelay;
    public static readonly Uri? NotificationUrl;

    static ReceiptsConfig()
    {
        RabbitHost = ReadString("RABBITMQ_HOST", "localhost");
        RabbitPort = ReadInt("RABBITMQ_PORT", 5672);
        RabbitUser = ReadRequired("RABBITMQ_USER");
        RabbitPassword = ReadRequired("RABBITMQ_PASSWORD");
        ReceiptsFolder = ReadString("EDISON_CARPETA_COMPROBANTES_VENTAS", Path.Combine("Comprobantes", "Ventas"));
        GenerationDelay = TimeSpan.FromSeconds(Math.Max(0, ReadInt("EDISON_DEMORA_COMPROBANTE_SEGUNDOS", 0)));
        NotificationUrl = ReadOptionalUrl("EDISON_COMPROBANTE_WEBHOOK_URL");
    }

    private static Uri? ReadOptionalUrl(string variable)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? url) || url.Scheme is not ("http" or "https"))
        {
            Console.Error.WriteLine($"Error: la variable de entorno '{variable}' debe ser una URL http o https.");
            Environment.Exit(1);
        }
        return url;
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
