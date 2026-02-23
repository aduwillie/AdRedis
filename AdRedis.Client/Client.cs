using AdRedis.Util;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;

namespace AdRedis.Client;

internal class Client(IPAddress ipAddress, int port)
{
  private readonly TcpClient client = new TcpClient();

  public async Task ConnectAsync(CancellationToken cancellationToken)
  {
    await client.ConnectAsync(ipAddress, port, cancellationToken);
    Console.WriteLine("Connected to server at {0}:{1}.", ipAddress, port);
  }

  public async IAsyncEnumerable<string> SendAsync(
      [EnumeratorCancellation] CancellationToken cancellationToken,
      params string[] messages)
  {
    var stream = client.GetStream();

    // --- Send pipelined requests ---
    foreach (var message in messages)
    {
      byte[] messageBytes = Encoding.UTF8.GetBytes(message);
      byte[] lengthBytes = BitConverter.GetBytes(messageBytes.Length);

      await stream.WriteAsync(lengthBytes, cancellationToken);
      await stream.WriteAsync(messageBytes, cancellationToken);
    }

    // Ensure all pipelined requests are sent
    await stream.FlushAsync(cancellationToken);

    // --- Read N responses (one per message) ---
    for (int i = 0; i < messages.Length; i++)
    {
      // Read 4-byte length prefix
      byte[] responseLengthBytes =
          await stream.ReadExactAsync(4, cancellationToken);

      if (responseLengthBytes.Length == 0)
        throw new Exception("Server disconnected.");

      int responseLength = BitConverter.ToInt32(responseLengthBytes, 0);

      // Read message body
      byte[] responseBytes =
          await stream.ReadExactAsync(responseLength, cancellationToken);

      string response = Encoding.UTF8.GetString(responseBytes);

      yield return response;
    }
  }
}
