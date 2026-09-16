using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Storage;

public class ImagenStorage : IImagenStorage
{
    private readonly string _carpeta;

    public ImagenStorage(string carpeta)
    {
        _carpeta = Path.GetFullPath(carpeta);
        Directory.CreateDirectory(_carpeta);
    }

    // El nombre y la extensión vienen del cliente: se limpian para que el archivo quede dentro de la carpeta.
    public string RutaPara(string nombreModelo, string extension)
    {
        string ext = extension.StartsWith('.') ? extension : "." + extension;
        return Path.Combine(_carpeta, Sanear(nombreModelo) + Sanear(ext).ToLowerInvariant());
    }

    public void Eliminar(string ruta)
    {
        if (File.Exists(ruta))
            File.Delete(ruta);
    }

    private static string Sanear(string valor)
    {
        foreach (char invalido in Path.GetInvalidFileNameChars())
            valor = valor.Replace(invalido, '_');

        return valor.Replace('/', '_').Replace('\\', '_');
    }
}
