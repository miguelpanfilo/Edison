using System.Configuration;

namespace Edison.Server.Configuration;

public static class ServerConfig
{
    private const int DefaultPort = 5000;
    private const string DefaultImagesFolder = "Imagenes";

    public static int Port
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["Puerto"];
            return int.TryParse(value, out int port) ? port : DefaultPort;
        }
    }

    public static string ImagesFolder
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["CarpetaImagenes"];
            return string.IsNullOrWhiteSpace(value) ? DefaultImagesFolder : value;
        }
    }
}
