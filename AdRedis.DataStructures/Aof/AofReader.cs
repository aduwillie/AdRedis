using AdRedis.DataStructures.Converters;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace AdRedis.DataStructures.Aof;

internal class AofReader : IAofReader, IDisposable
{
  private readonly FileStream fs;
  private readonly BinaryReader reader;

  public AofReader(string aofPath)
  {
    if (!File.Exists(aofPath))
    {
      throw new Exception("No AOF file to replay"); 
    }

    this.fs = new FileStream(aofPath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite);
    this.reader = new BinaryReader(fs, Encoding.UTF8, leaveOpen: true);
  }

  public void Dispose()
  {
    reader.Dispose();
    fs.Dispose();
  }

  public void ReplayInto(IHashTable<IntrusiveNode> hashTable)
  {
    foreach (var (opCode, key, valueBytes) in ExtractComponentsV2(fs))
    {
      if (opCode is 0x01) // SET
      {
        var node = valueBytes[0] switch
        {
          AofDefaults.NullValueType => new IntrusiveNode(key),
          AofDefaults.IntValueType => new IntrusiveNode(key, AofValueConverters.ConvertToInt(valueBytes.AsSpan(1))),
          AofDefaults.StringValueType => new IntrusiveNode(key, AofValueConverters.ConvertToString(valueBytes.AsSpan(1))),
          AofDefaults.BoolValueType => new IntrusiveNode(key, AofValueConverters.ConvertToBool(valueBytes.AsSpan(1))),
          _ => throw new InvalidDataException($"Unknown value type {valueBytes[0]} in AOF record")
        };
        hashTable.Insert(node);
      }
      else if (opCode is 0x02) // DEL
      {
        var dummyNode = new IntrusiveNode(key);
        hashTable.Remove(dummyNode);
      }
      else
      {
        throw new InvalidDataException($"Unknown opcode {opCode} in AOF record");
      }
    }

  }

  /**
  * Reads record in the AOF file using the V1 format.
  * Format:
  *    Header:
  *    1-byte opcode (e.g., 0x01 for SET, 0x02 for DEL)
  *    4-byte key length (int)
  *    4-byte value length (int)
  *    4-byte checksum (uint)
  *    
  *    Payload:
  *    Variable-length key bytes (UTF-8)
  *    Variable-length value bytes (UTF-8)
  */
  private IEnumerable<(byte opCode, string key, byte[] valueBytes)> ExtractComponentsV1(FileStream fs)
  {
    // Note that position is automatically advanced as we read from the stream
    // We can just loop until we reach the end of the file
    while (fs.Position < fs.Length)
    {
      // Read header
      var opCode = reader.ReadByte();
      int keyLength = reader.ReadInt32();
      int valueLength = reader.ReadInt32();
      uint checksum = reader.ReadUInt32();

      // Read payload
      byte[] keyBytes = reader.ReadBytes(keyLength);
      byte[] valueBytes = reader.ReadBytes(valueLength);

      var computedChecksum = Crc32.HashToUInt32(valueBytes);
      if (computedChecksum != checksum)
      {
        throw new InvalidDataException("Checksum mismatch in AOF record");
      }

      // Validate checksum (optional, can be implemented later)
      string key = Encoding.UTF8.GetString(keyBytes);

      yield return (opCode, key, valueBytes);
    }
  }

  /**
  * Reads record in the AOF file using the V1 format.
  * Format:
  *    Header (13 bytes):
  *    1-byte opcode (e.g., 0x01 for SET, 0x02 for DEL)
  *    4-byte key length (int)
  *    4-byte value length (int)
  *    4-byte checksum (uint)
  *    
  *    Payload:
  *    Variable-length key bytes (UTF-8)
  *    Variable-length value bytes (UTF-8)
  */
  private IEnumerable<(byte opCode, string key, byte[] valueBytes)> ExtractComponentsV2(FileStream fs)
  {
    var headerBuffer = new byte[13]; // 1 + 4 + 4 + 4 = 13 bytes for the header

    while (fs.Position < fs.Length)
    {
      // Ensure we have enough bytes left for the header
      if (fs.Length - fs.Position < headerBuffer.Length)
      {
        throw new InvalidDataException("Incomplete AOF record header");
      }

      // Read the 13-byte header
      fs.ReadExactly(headerBuffer);

      byte opCode = headerBuffer[0];
      int keyLength = BinaryPrimitives.ReadInt32LittleEndian(headerBuffer.AsSpan(1, 4));
      int valueLength = BinaryPrimitives.ReadInt32LittleEndian(headerBuffer.AsSpan(5, 4));
      uint checksum = BinaryPrimitives.ReadUInt32LittleEndian(headerBuffer.AsSpan(9, 4));

      // Validate lengths to catch corrupted records early
      if (keyLength < 0 || valueLength < 0)
      {
        throw new InvalidDataException("Negative key or value length in AOF record");
      }

      // Ensure we have enough bytes left for the payload
      if (fs.Length - fs.Position < keyLength + valueLength)
      {
        yield break; // Incomplete record at the end of the file, stop processing
      }

      // Read the payload
      Span<byte> keyBytes = new byte[keyLength];
      fs.ReadExactly(keyBytes);

      Span<byte> valueBytes = new byte[valueLength];
      fs.ReadExactly(valueBytes);

      var computedChecksum = Crc32.HashToUInt32(valueBytes);
      if (computedChecksum != checksum)
      {
        throw new InvalidDataException("Checksum mismatch in AOF record");
      }

      string key = Encoding.UTF8.GetString(keyBytes);

      yield return (opCode, key, valueBytes.ToArray());
    }
  }
}
