using System.Net.Sockets;
using System.Text;

namespace AdRedis.Server;

internal class ConnectionState(Socket socket)
{
  private byte[] buffer = new byte[1024]; // fixed size buffer for simplicity
  public int bufferLength = 0; // how much data is currently in the buffer

  public Socket Socket => socket;
  public string Name { get; } = socket.RemoteEndPoint?.ToString() ?? "Unknown";

  /**
   * A single connection can have multiple messages in the buffer if they arrive together. 
   * This method processes as many complete messages as possible, leaving any incomplete message data in the buffer for the next read.
   */
  public void ProcessBuffer()
  {
    int offset = 0; // Track how far we've processed in the buffer

    while (true)
    {
      // Check if we have enough data for the length prefix
      // We expect messages in the format: [length (4 bytes)][message (length bytes)]
      if (bufferLength - offset < 4)
      {
        // Not enough data for length prefix
        break;
      }

      var lengthBytes = buffer.AsSpan(offset, 4);
      int messageLength = BitConverter.ToInt32(lengthBytes);
      if (messageLength < 0 || messageLength > buffer.Length)
      {
        Console.WriteLine("Invalid message length: {0}", messageLength);
        socket.Close();
        break; // Invalid length, stop processing
      }

      // Check if we have the full message in the buffer
      if (bufferLength - offset < 4 + messageLength)
      {
        // Not enough data for the full message
        break;
      }

      var messageBytes = buffer.AsSpan(offset + 4, messageLength);
      var message = Encoding.UTF8.GetString(messageBytes);
      Console.WriteLine("Received message: {0}", message);

      // Parse and evaluate
      var parser = new Parser(message);
      var responseMessage = parser.Evaluate();

      var responseBytes = Encoding.UTF8.GetBytes(responseMessage);
      var responseLengthBytes = BitConverter.GetBytes(responseBytes.Length);

      // Send response
      socket.Send(responseLengthBytes);
      socket.Send(responseBytes);

      // Move offset past the processed message
      offset += 4 + messageLength;
    }

    // If we processed some messages, we need to shift any remaining data to the start of the buffer
    if (offset > 0)
    {
      // Shift remaining data to the start of the buffer
      int remaining = bufferLength - offset;
      if (remaining > 0)
      {
        Buffer.BlockCopy(buffer, offset, buffer, 0, remaining);
      }
      bufferLength = remaining; // Update buffer length to reflect unprocessed data
    }
  }

  public bool ReceiveData()
  {
    try
    {
      int bytesRead = socket.Receive(
        buffer: buffer,
        offset: bufferLength,
        size: buffer.Length - bufferLength,
        socketFlags: SocketFlags.None);

      if (bytesRead == 0)
      {
        Console.WriteLine("Client disconnected: {0}", socket.RemoteEndPoint);
        socket.Close();
        return false; // Client disconnected
      }

      bufferLength += bytesRead;
      ProcessBuffer();
      return true; // Data received and processed
    }
    catch (SocketException ex)
    {
      Console.WriteLine("Error receiving data: {0}", ex.Message);
      socket.Close();
      return false; // Error occurred, treat as disconnection
    }
  }
}
