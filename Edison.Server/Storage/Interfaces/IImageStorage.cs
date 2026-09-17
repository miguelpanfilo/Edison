namespace Edison.Server.Storage.Interfaces;

public interface IImageStorage
{
    string PathFor(string modelName, string extension);

    void Delete(string path);
}
