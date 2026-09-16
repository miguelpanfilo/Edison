namespace Edison.Server.Storage.Interfaces;

public interface IImagenStorage
{
    string PathFor(string modelName, string extension);

    void Delete(string path);
}
