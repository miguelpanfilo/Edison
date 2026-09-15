namespace Edison.Server.Storage;

public interface IImagenStorage
{
    /// <summary>
    /// Crea el archivo de imagen del modelo y le entrega a <paramref name="escribirContenido"/> el Stream
    /// abierto para que vuelque los bytes. Devuelve la ruta del archivo guardado, o null si el archivo no se
    /// pudo crear (en ese caso <paramref name="escribirContenido"/> no se invoca). Si la escritura falla a
    /// mitad de camino, el archivo parcial se elimina y la excepción se propaga.
    /// </summary>
    string? GuardarImagen(string nombreModelo, string extension, Action<Stream> escribirContenido);
}
