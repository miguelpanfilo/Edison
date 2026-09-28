using System.Configuration;

namespace Edison.Server.Configuration;

public static class ServerConfig
{
    private const int DefaultPort = 5000;
    private const string DefaultImagesFolder = "Imagenes";
    private const int DefaultReservationConfirmationSeconds = 10;

    public static bool LoadSampleData
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["CargarDatosDePrueba"];
            return bool.TryParse(value, out bool enabled) && enabled;
        }
    }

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

    public static int ReservationConfirmationSeconds
    {
        get
        {
            string? value = ConfigurationManager.AppSettings["TiempoConfirmacionReservaSegundos"];
            return int.TryParse(value, out int seconds) ? seconds : DefaultReservationConfirmationSeconds;
        }
    }
}
