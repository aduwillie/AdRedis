using AdRedis.DataStructures.Aof;
using System.Buffers.Binary;

namespace AdRedis.DataStructures.Converters;

internal static class AofValueConverters
{
  public static byte[] ConvertFromInt(int value)
  {
    // Total length is 5
    // 1 byte for the value type + 4 bytes for the integer value
    var bytes = new byte[sizeof(int) + 1];
    // The first byte is reserved for the value type
    bytes[0] = AofDefaults.IntValueType; 
    BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(1), value);

    return bytes;
  }

  public static int ConvertToInt(Span<byte> bytes)
    => BinaryPrimitives.ReadInt32LittleEndian(bytes);

  public static byte[] ConvertFromString(string value)
  {
    // Total length is 1 (for the value type) + the length of the string in bytes
    var stringByteCount = System.Text.Encoding.UTF8.GetByteCount(value);

    var bytes = new byte[stringByteCount + 1];
    bytes[0] = AofDefaults.StringValueType;
    System.Text.Encoding.UTF8.GetBytes(value, 0, value.Length, bytes, 1);
    return bytes;
  }

  public static string ConvertToString(Span<byte> bytes)
    => System.Text.Encoding.UTF8.GetString(bytes);

  public static byte[] ConvertFromBool(bool value)
  {
    var bytes = new byte[2];
    bytes[0] = AofDefaults.BoolValueType;
    bytes[1] = value ? (byte)1 : (byte)0;
    return bytes;
  }

  public static bool ConvertToBool(Span<byte> bytes)
    => bytes[0] == 0x01;
}
