namespace Edison.Server.Storage;

public class ImagenStorage : IImagenStorage
{
    private readonly string _carpeta;

    public ImagenStorage(string carpeta)
    {
        _carpeta = Path.GetFullPath(carpeta);
        Directory.CreateDirectory(_carpeta);
    }

    public string GuardarImagen(string nombreModelo, string extension, Action<Stream> escribirContenido)
    {
        string ruta = Path.Combine(_carpeta, NombreDeArchivo(nombreModelo, extension));

        try
        {
            // El using garantiza Dispose -> Flush: el archivo queda realmente en disco al salir del bloque.
            using (FileStream archivo = new FileStream(ruta, FileMode.Create, FileAccess.Write))
            {
                escribirContenido(archivo);
            }

            return ruta;
        }
        catch
        {
            // Si el cliente se desconectó a mitad del envío, no dejar una imagen corrupta en la carpeta.
            EliminarSiExiste(ruta);
            throw;
        }
    }

    private static string NombreDeArchivo(string nombreModelo, string extension)
    {
        string nombreSeguro = nombreModelo;
        foreach (char invalido in Path.GetInvalidFileNameChars())
            nombreSeguro = nombreSeguro.Replace(invalido, '_');

        string ext = extension.StartsWith('.') ? extension : "." + extension;
        return nombreSeguro + ext.ToLowerInvariant();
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
