using System.Net.Sockets;

namespace AdRedis.Util;

public static class NetworkStreamExtensions
{
  extension(NetworkStream stream)
  {
    public async Task<byte[]> ReadExactAsync(int length, CancellationToken cancellationToken)
    {
      byte[] buffer = new byte[length];
      int read = await stream.ReadAsync(buffer.AsMemory(0, length), cancellationToken);
      if (read == 0)
      {
        return Array.Empty<byte>(); // Client disconnected
      }
      return buffer;
    }

    public byte[] ReadExact(int length)
    {
      byte[] buffer = new byte[length];
      int read = stream.Read(buffer, 0, length);
      if (read == 0)
      {
        return Array.Empty<byte>(); // Client disconnected
      }
      return buffer;
    }
  }
}
