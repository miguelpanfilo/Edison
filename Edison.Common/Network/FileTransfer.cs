namespace Edison.Common.Network;

public static class FileTransfer
{
    public const int BlockSize = 1024;

    public static Task SendAsync(Stream network, Stream source, long totalLength, CancellationToken cancellationToken = default)
        => CopyExactlyAsync(source, network, totalLength, cancellationToken);

    public static Task ReceiveAsync(Stream network, Stream destination, long totalLength, CancellationToken cancellationToken = default)
        => CopyExactlyAsync(network, destination, totalLength, cancellationToken);

    public static Task DiscardAsync(Stream network, long totalLength, CancellationToken cancellationToken = default)
        => CopyExactlyAsync(network, Stream.Null, totalLength, cancellationToken);

    private static async Task CopyExactlyAsync(Stream source, Stream destination, long totalLength, CancellationToken cancellationToken)
    {
        if (totalLength < 0)
            throw new ArgumentOutOfRangeException(nameof(totalLength));
        cancellationToken.ThrowIfCancellationRequested();
        byte[] block = new byte[BlockSize];
        long remaining = totalLength;
        while (remaining > 0)
        {
            int count = (int)Math.Min(block.Length, remaining);
            int read = await source.ReadAsync(block, 0, count, cancellationToken);
            if (read == 0)
                throw new EndOfStreamException($"El origen terminó antes de los {totalLength} bytes declarados.");

            await destination.WriteAsync(block, 0, read, cancellationToken);
            remaining -= read;
        }
    }
}
