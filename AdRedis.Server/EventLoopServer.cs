using System.Net;
using System.Net.Sockets;

namespace AdRedis.Server;

internal class EventLoopServer
{
  private readonly Socket serverSocket;
  private readonly List<ConnectionState> connections = new();

  public EventLoopServer(IPAddress ipAddress, int port)
  {
    serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
    serverSocket.Bind(new IPEndPoint(ipAddress, port));
    serverSocket.Listen();
    serverSocket.Blocking = false; // Set to non-blocking mode
  }

  public void Start()
  {
    Console.WriteLine("EventLoopServer started on {0}:{1}.", ((IPEndPoint)serverSocket.LocalEndPoint!).Address, ((IPEndPoint)serverSocket.LocalEndPoint).Port);

    while (true)
    {
      // Build a list of sockets to monitor for incoming connections
      var readList = new List<Socket> { serverSocket };
      readList.AddRange(connections.Select(c => c.Socket));

      // Use Socket.Select to wait for activity on any socket
      // Note: Socket.Select modifies the readList to only include sockets that are ready for reading
      Socket.Select(readList, null, null, 100); // 100 microseconds timeout

      foreach (var socket in readList)
      {
        if (socket == serverSocket)
        {
          AcceptClient();
        }
        else
        {
          var client = connections.FirstOrDefault(c => c.Socket == socket);
          if (client is null)
          {
            continue;
          }

          if (!client.ReceiveData())
          {
            Console.WriteLine("Client disconnected: {0}", client.Name);
            connections.Remove(client);
            client.Socket.Close();
          }
        }
      }
    }
  }

  private void AcceptClient()
  {
    try
    {
      var clientSocket = serverSocket.Accept();
      clientSocket.Blocking = false; // Set client socket to non-blocking mode

      var connectionState = new ConnectionState(clientSocket);
      connections.Add(connectionState);

      Console.WriteLine("Client connected: {0}", clientSocket.RemoteEndPoint);
    }
    catch (SocketException ex)
    {
      Console.WriteLine("Error accepting client: {0}", ex.Message);
    }
  }
}
