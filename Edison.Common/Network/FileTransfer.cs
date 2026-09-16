using System.Net.Sockets;

namespace Edison.Common.Network;

public static class FileTransfer
{
    public const int BlockSize = 1024;

    public static void Send(NetworkHelper network, Stream origen, long largoTotal)
    {
        byte[] bloque = new byte[BlockSize];
        long enviados = 0;

        while (enviados < largoTotal)
        {
            int aLeer = (int)Math.Min(BlockSize, largoTotal - enviados);
            int leidos = origen.Read(bloque, 0, aLeer);
            if (leidos == 0)
                throw new IOException($"El origen terminó antes de los {largoTotal} bytes declarados (se enviaron {enviados}).");

            network.Send(bloque, leidos);
            enviados += leidos;
        }
    }

    public static void Receive(NetworkHelper network, Stream destino, long largoTotal)
    {
        byte[] bloque = new byte[BlockSize];
        long recibidos = 0;

        while (recibidos < largoTotal)
        {
            int aRecibir = (int)Math.Min(BlockSize, largoTotal - recibidos);
            network.Receive(bloque, aRecibir);
            destino.Write(bloque, 0, aRecibir);
            recibidos += aRecibir;
        }
    }

    public static void Discard(NetworkHelper network, long largoTotal)
    {
        Receive(network, Stream.Null, largoTotal);
    }
}
