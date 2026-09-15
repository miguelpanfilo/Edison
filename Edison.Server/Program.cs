using Edison.Server.Configuration;
using Edison.Server.Network;

ServidorTcp server = new ServidorTcp();
server.Start(ServerConfig.Puerto, ServerConfig.CarpetaImagenes);
