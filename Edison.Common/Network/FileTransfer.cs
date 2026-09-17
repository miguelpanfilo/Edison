using System.Net.Sockets;

namespace Edison.Common.Network;

public static class FileTransfer
{
    public const int BlockSize = 1024;

    public static void Send(NetworkHelper network, Stream source, long totalLength)
    {
        byte[] block = new byte[BlockSize];
        long sent = 0;

        while (sent < totalLength)
        {
            int toRead = (int)Math.Min(BlockSize, totalLength - sent);
            int read = source.Read(block, 0, toRead);
            if (read == 0)
                throw new IOException($"El origen terminó antes de los {totalLength} bytes declarados (se enviaron {sent}).");

            network.Send(block, read);
            sent += read;
        }
    }

    public static void Receive(NetworkHelper network, Stream destination, long totalLength)
    {
        byte[] block = new byte[BlockSize];
        long received = 0;

        while (received < totalLength)
        {
            int toReceive = (int)Math.Min(BlockSize, totalLength - received);
            network.Receive(block, toReceive);
            destination.Write(block, 0, toReceive);
            received += toReceive;
        }
    }

    public static void Discard(NetworkHelper network, long totalLength)
    {
        Receive(network, Stream.Null, totalLength);
    }
}
