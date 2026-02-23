using AdRedis.Util;
using System.Net;
using System.Net.Sockets;

namespace AdRedis.Server;

internal class Server(int port)
{
  private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, port);

  public async Task StartAsync(CancellationToken cancellationToken)
  {
    listener.Start();
    Console.WriteLine("Server started on port {0}.", port);

    while (true)
    {
      var client = await listener.AcceptTcpClientAsync(cancellationToken);
      _ = HandleClientAsync(client, cancellationToken); // Fire-and-forget client handling
    }
  }

  private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
  {
    Console.WriteLine("Client connected: {0}", client.Client.RemoteEndPoint);

    using var stream = client.GetStream();
    byte[] buffer = new byte[1024];

    while (true)
    {
      // Request-Response protocol
      // len (4B) | msg | len (4B) | msg | ...
      var lengthBytes = await stream.ReadExactAsync(4, cancellationToken);
      if (lengthBytes.Length == 0)
      {
        Console.WriteLine("Client disconnected: {0}", client.Client.RemoteEndPoint);
        break; // Client disconnected
      }
      int length = BitConverter.ToInt32(lengthBytes, 0);

      var messageBytes = await stream.ReadExactAsync(length, cancellationToken);
      if (messageBytes.Length == 0)
      {
        Console.WriteLine("Client disconnected: {0}", client.Client.RemoteEndPoint);
        break; // Client disconnected
      }
      var message = System.Text.Encoding.UTF8.GetString(messageBytes);
      Console.WriteLine("Received from {0}: {1}", client.Client.RemoteEndPoint, message);

      // Prepare response
      var responseMessage = $"Echo: {message}";
      var responseBytes = System.Text.Encoding.UTF8.GetBytes(responseMessage);
      var responseLengthBytes = BitConverter.GetBytes(responseBytes.Length);

      await stream.WriteAsync(responseLengthBytes.AsMemory(0, 4), cancellationToken);
      await stream.WriteAsync(responseBytes.AsMemory(0, responseBytes.Length), cancellationToken);
    }
  }

  public async Task StopAsync()
  {
    listener.Stop();
  }
}
