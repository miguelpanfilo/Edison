using Edison.Server.Network;

const int Port = 5000;

ServidorTcp server = new ServidorTcp();
server.Start(Port);
