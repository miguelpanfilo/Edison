using Edison.Server.Storage.Interfaces;

namespace Edison.Server.Storage;

public class ImageStorage : IImageStorage
{
    private readonly string _folder;

    public ImageStorage(string folder)
    {
        _folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(_folder);
    }

    // el nombre y la extension los manda el cliente, se limpian para que no se salga de la carpeta
    public string PathFor(string modelName, string extension)
    {
        string ext = extension.StartsWith('.') ? extension : "." + extension;
        return Path.Combine(_folder, Sanitize(modelName) + Sanitize(ext).ToLowerInvariant());
    }

    public void Delete(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
    }

    private static string Sanitize(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');

        return value.Replace('/', '_').Replace('\\', '_');
    }
}
