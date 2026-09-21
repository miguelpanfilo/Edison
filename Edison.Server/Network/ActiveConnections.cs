using System.Collections.Concurrent;

namespace Edison.Server.Network;

public class ActiveConnections
{
    private readonly ConcurrentDictionary<int, ClientHandler> _handlers = new();

    public void Register(int clientId, ClientHandler handler)
        => _handlers[clientId] = handler;

    public void Unregister(int clientId)
        => _handlers.TryRemove(clientId, out _);

    public void ShutdownAll()
    {
        foreach (ClientHandler handler in _handlers.Values)
            handler.RequestDisconnect();
    }
}
