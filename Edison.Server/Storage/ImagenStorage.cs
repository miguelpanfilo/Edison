namespace Edison.Server.Storage;

public class ImagenStorage : IImagenStorage
{
    private readonly string _carpeta;

    public ImagenStorage(string carpeta)
    {
        _carpeta = Path.GetFullPath(carpeta);
        Directory.CreateDirectory(_carpeta);
    }

    public string? GuardarImagen(string nombreModelo, string extension, Action<Stream> escribirContenido)
    {
        string ruta = Path.Combine(_carpeta, NombreDeArchivo(nombreModelo, extension));

        FileStream archivo;
        try
        {
            archivo = new FileStream(ruta, FileMode.Create, FileAccess.Write);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"No se pudo crear '{ruta}': {ex.Message}");
            return null;
        }

        try
        {
            using (archivo)
            {
                escribirContenido(archivo);
            }

            return ruta;
        }
        catch
        {
            // Si el cliente se desconectó a mitad del envío, no dejar una imagen corrupta en la carpeta.
            Console.WriteLine($"Imagen '{ruta}' incompleta, se elimina.");
            EliminarSiExiste(ruta);
            throw;
        }
    }

    // El nombre y la extensión vienen del cliente: se limpian para que el archivo quede dentro de la carpeta.
    private static string NombreDeArchivo(string nombreModelo, string extension)
    {
        string ext = extension.StartsWith('.') ? extension : "." + extension;
        return Sanear(nombreModelo) + Sanear(ext).ToLowerInvariant();
    }

    private static string Sanear(string valor)
    {
        foreach (char invalido in Path.GetInvalidFileNameChars())
            valor = valor.Replace(invalido, '_');

        return valor.Replace('/', '_').Replace('\\', '_');
    }

    private static void EliminarSiExiste(string ruta)
    {
        try
        {
            if (File.Exists(ruta))
                File.Delete(ruta);
        }
        catch (IOException)
        {
            // No hay nada más que hacer: se informa la excepción original del envío.
        }
    }
}
