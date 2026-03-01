using AdRedis.DataStructures.Converters;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace AdRedis.DataStructures.Aof;

internal class AofWriter : IAofWriter, IDisposable
{
  private readonly FileStream fileStream;
  private readonly BinaryWriter writer;

  

  public AofWriter(string aofPath)
  {
    fileStream = new FileStream(aofPath, FileMode.Append, FileAccess.Write, FileShare.Read);
    writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: true);
  }

  public void AppendDelCommand(string key)
  {
    WriteRecordV2(AofDefaults.DelCommandOpcode, key, default);
  }

  public void AppendSetCommand(string key, object? value)
  {
    string payload = $"SET {key} {value}";
    WriteRecordV2(AofDefaults.SetCommandOpcode, payload, value);
  }

  /**
   * Writes a record in the AOF file using the V1 format.
   * Format:
   *    Header:
   *    1-byte opcode (byte)
   *    4-byte key length (int)
   *    4-byte value length (int)
   *    4-byte checksum (uint)
   *    
   *    Payload:
   *    Variable-length key bytes (UTF-8)
   *    Variable-length value bytes (UTF-8)
   */
  private void WriteRecordV1(byte opCode, string key, object? value)
  {
    var keyBytes = Encoding.UTF8.GetBytes(key);
    int keyLength = keyBytes.Length; // int is 4 bytes, which is sufficient for our payload size

    // Encode value based on its type
    // Format:
    //    1 byte to indicate value type (0 = null, 1 = int, 2 = string, 3 = bool)
    //    Followed by the actual value bytes (variable length for string, fixed length for int and bool)
    var valueBytes = value switch
    {
      null => [AofDefaults.NullValueType], // 1 byte to indicate null value
      int intValue => AofValueConverters.ConvertFromInt(intValue),
      string stringValue => AofValueConverters.ConvertFromString(stringValue),
      bool boolValue => AofValueConverters.ConvertFromBool(boolValue),
      _ => throw new ArgumentException($"Unsupported value type: {value.GetType()}")
    };
    int valueLength = valueBytes.Length; // int is 4 bytes, which is sufficient for our payload size

    uint checksum = Crc32.HashToUInt32(valueBytes);

    // Write the header:

    // Write 1-byte opcode (byte)
    writer.Write(opCode);
    // Write 4-byte key length (int)
    writer.Write(keyLength);
    // Write 4-byte value length (int)
    writer.Write(valueLength);
    // Write 4-byte checksum (uint)
    writer.Write(checksum);

    // Write the payload:
    // Write variable-length key bytes
    writer.Write(keyBytes);
    // Write variable-length value bytes
    writer.Write(valueBytes);

    // Ref: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/sizeof?redirectedfrom=MSDN
  }

  /**
   * Writes a record in the AOF file using the V1 format.
   * Format:
   *    Header:
   *    1-byte opcode (byte)
   *    4-byte key length (int)
   *    4-byte value length (int)
   *    4-byte checksum (uint)
   *    
   *    Payload:
   *    Variable-length key bytes (UTF-8)
   *    Variable-length value bytes (UTF-8)
   */
  private void WriteRecordV2(byte opcode, string key, object? value)
  {
    var keyBytes = Encoding.UTF8.GetBytes(key);
    int keyLength = keyBytes.Length; // int is 4 bytes, which is sufficient for our payload size

    // Encode value based on its type
    // Format:
    //    1 byte to indicate value type (0 = null, 1 = int, 2 = string, 3 = bool)
    //    Followed by the actual value bytes (variable length for string, fixed length for int and bool)
    var valueBytes = value switch
    {
      null => [AofDefaults.NullValueType], // 1 byte to indicate null value
      int intValue => AofValueConverters.ConvertFromInt(intValue),
      string stringValue => AofValueConverters.ConvertFromString(stringValue),
      bool boolValue => AofValueConverters.ConvertFromBool(boolValue),
      _ => throw new ArgumentException($"Unsupported value type: {value.GetType()}")
    };
    int valueLength = valueBytes.Length; // int is 4 bytes, which is sufficient for our payload size

    uint checksum = Crc32.HashToUInt32(valueBytes);

    // 1 byte for opcode, 4 bytes for key length, 4 bytes for value length, 4 bytes for checksum
    var header = new byte[1 + 4 + 4 + 4];
    header[0] = opcode;
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(1, 4), keyLength); // 4 bytes for key length
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(5, 4), valueLength); // 4 bytes for value length
    BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(9, 4), checksum); // 4 bytes for checksum

    // Write the header:
    fileStream.Write(header, 0, header.Length);
    // Write the payload:
    fileStream.Write(keyBytes, 0, keyBytes.Length);
    fileStream.Write(valueBytes, 0, valueBytes.Length);
  }

  public void Dispose()
  {
    writer.Dispose();
    fileStream.Dispose();
  }
}
