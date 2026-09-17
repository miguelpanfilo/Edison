using System.Configuration;

namespace Edison.Client.Configuration;

public static class ClientConfig
{
    private const string DefaultServerIp = "127.0.0.1";
    private const int DefaultServerPort = 5000;

    public static string ServerIp
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["ServidorIp"];
            return string.IsNullOrWhiteSpace(value) ? DefaultServerIp : value;
        }
    }

    public static int ServerPort
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["ServidorPuerto"];
            return int.TryParse(value, out int port) ? port : DefaultServerPort;
        }
    }
}
