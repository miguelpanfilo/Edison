using System.Runtime.InteropServices;
using System.Text;
using Edison.Common.Events;

namespace Edison.Receipts;

public class SaleReceiptWriter
{
    private readonly string _folder;

    public SaleReceiptWriter(string folder)
    {
        _folder = Path.GetFullPath(folder);
    }

    public string Folder => _folder;

    public string PathFor(Guid saleId) => Path.Combine(_folder, $"venta-{saleId}.txt");

    public async Task<bool> WriteAsync(SaleEventPayload sale, CancellationToken cancellationToken)
    {
        byte[] content = Encoding.UTF8.GetBytes(SaleReceiptFormatter.Format(sale));
        string finalPath = PathFor(sale.SaleId);
        if (File.Exists(finalPath))
        {
            await EnsureSameContentAsync(finalPath, content, cancellationToken);
            return false;
        }

        Directory.CreateDirectory(_folder);
        string tempPath = Path.Combine(_folder, $".venta-{sale.SaleId}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write,
                             FileShare.None, bufferSize: 4096, useAsync: true))
            {
                await stream.WriteAsync(content, cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            if (TryPublish(tempPath, finalPath))
                return true;
        }
        finally
        {
            TryDelete(tempPath);
        }

        await EnsureSameContentAsync(finalPath, content, cancellationToken);
        return false;
    }

    // En Linux y macOS, File.Move(overwrite: false) comprueba si el destino existe y después renombra, así que dos
    // instancias pueden publicar a la vez. link() crea el definitivo de forma atómica y falla con EEXIST si ya existe.
    private static bool TryPublish(string tempPath, string finalPath)
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                File.Move(tempPath, finalPath, overwrite: false);
                return true;
            }
            catch (IOException) when (File.Exists(finalPath))
            {
                return false;
            }
        }

        if (Link(tempPath, finalPath) == 0)
            return true;
        int error = Marshal.GetLastPInvokeError();
        if (error == FileExistsError)
            return false;
        throw new IOException($"No se pudo publicar el comprobante '{finalPath}' (errno {error}).");
    }

    [DllImport("libc", EntryPoint = "link", SetLastError = true)]
    private static extern int Link(string existingPath, string newPath);

    private const int FileExistsError = 17;

    private static async Task EnsureSameContentAsync(string path, byte[] expected, CancellationToken cancellationToken)
    {
        byte[] existing = await File.ReadAllBytesAsync(path, cancellationToken);
        if (!existing.AsSpan().SequenceEqual(expected))
            throw new InvalidOperationException($"El comprobante '{path}' ya existe con un contenido distinto al de la venta recibida");
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"No se pudo borrar el temporal '{path}': {ex.Message.TrimEnd('.')}.");
        }
    }
}
