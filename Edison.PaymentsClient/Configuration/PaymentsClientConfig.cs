namespace Edison.PaymentsClient.Configuration;

public static class PaymentsClientConfig
{
    public static readonly Uri PrincipalUrl;
    public static readonly Uri PaymentsUrl;
    public static readonly Uri CatalogSocketUrl;

    static PaymentsClientConfig()
    {
        PrincipalUrl = ReadUrl("EDISON_PRINCIPAL_URL", "http://localhost:5001");
        PaymentsUrl = ReadUrl("EDISON_PAGOS_URL", "http://localhost:5004");
        CatalogSocketUrl = new UriBuilder(PrincipalUrl)
        {
            Scheme = PrincipalUrl.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
            Path = "/ws/catalog"
        }.Uri;
    }

    private static Uri ReadUrl(string variable, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(variable);
        string text = string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
        if (Uri.TryCreate(text, UriKind.Absolute, out Uri? url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps))
            return url;

        Console.Error.WriteLine($"Error: {variable} debe ser una URL http o https (valor actual: '{text}').");
        Environment.Exit(1);
        return url!;
    }
}
