using System.Configuration;

namespace Edison.Server.Configuration;

public static class ServerConfig
{
    private const int PuertoPorDefecto = 5000;
    private const string CarpetaImagenesPorDefecto = "Imagenes";

    public static int Puerto
    {
        get
        {
            string? valor = ConfigurationManager.AppSettings["Puerto"];
            return int.TryParse(valor, out int puerto) ? puerto : PuertoPorDefecto;
        }
    }

    public static string CarpetaImagenes
    {
        get
        {
            string? valor = ConfigurationManager.AppSettings["CarpetaImagenes"];
            return string.IsNullOrWhiteSpace(valor) ? CarpetaImagenesPorDefecto : valor;
        }
    }
}
