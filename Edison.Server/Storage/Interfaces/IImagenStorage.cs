namespace Edison.Server.Storage.Interfaces;

public interface IImagenStorage
{
    string RutaPara(string nombreModelo, string extension);

    void Eliminar(string ruta);
}
