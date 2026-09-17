using Edison.Server.Configuration;
using Edison.Server.Network;

TcpServer server = new TcpServer();
server.Start(ServerConfig.Port, ServerConfig.ImagesFolder);
