namespace Edison.Server.Storage.Interfaces;

public interface IImagenStorage
{
    string? GuardarImagen(string nombreModelo, string extension, Action<Stream> escribirContenido);
}
