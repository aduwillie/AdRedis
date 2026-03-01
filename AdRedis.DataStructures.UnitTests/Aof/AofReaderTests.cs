using AdRedis.DataStructures.Aof;
using AdRedis.DataStructures.Converters;
using NSubstitute;
using System.Text;

namespace AdRedis.DataStructures.UnitTests.Aof;

[TestClass]
public class AofReaderTests
{
  private string tempAofPath = null!;

  [TestInitialize]
  public void Setup()
  {
    tempAofPath = Path.Combine(Path.GetTempPath(), $"test_aof_reader_{Guid.NewGuid()}.aof");
    Directory.CreateDirectory(Path.GetDirectoryName(tempAofPath)!);
  }

  [TestCleanup]
  public void Cleanup()
  {
    if (File.Exists(tempAofPath))
    {
      try
      {
        File.Delete(tempAofPath);
      }
      catch
      {
        // File may be locked, that's okay
      }
    }
  }

  [TestMethod]
  public void ReplayInto_NonExistentFile_ThrowsException()
  {
    // Arrange & Act & Assert - AofReader constructor throws if file doesn't exist
    // This test documents the actual behavior
    Assert.ThrowsException<Exception>(() => new AofReader(tempAofPath));
  }

  [TestMethod]
  public void ReplayInto_WithSetCommand_InsertsNodeIntoTable()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "key1", "value1");
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "key1" && (string?)n.Value == "value1"));
  }

  [TestMethod]
  public void ReplayInto_WithDelCommand_RemovesNodeFromTable()
  {
    // Arrange
    WriteAofDelCommand(tempAofPath, "key1");
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Remove(Arg.Is<IntrusiveNode>(n => n.Key == "key1"));
  }

  [TestMethod]
  public void ReplayInto_WithMultipleCommands_ReplaysBothSetAndDel()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "key1", "value1");
    WriteAofSetCommand(tempAofPath, "key2", "value2");
    WriteAofDelCommand(tempAofPath, "key1");

    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(2).Insert(Arg.Any<IntrusiveNode>());
    mockTable.Received(1).Remove(Arg.Any<IntrusiveNode>());
  }

  [TestMethod]
  public void ReplayInto_WithIntValue_CorrectlyDeserializesIntNode()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "intKey", 42);
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "intKey" && (int?)n.Value == 42));
  }

  [TestMethod]
  public void ReplayInto_WithBoolValue_CorrectlyDeserializesBoolNode()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "boolKey", true);
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "boolKey" && (bool?)n.Value == true));
  }

  [TestMethod]
  public void ReplayInto_WithNullValue_CorrectlyDeserializesNullNode()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "nullKey", null);
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "nullKey" && n.Value == null));
  }

  [TestMethod]
  public void ReplayInto_WithLongValue_CorrectlyDeseriializesLongValue()
  {
    // Arrange
    var longValue = new string('x', 10000);
    WriteAofSetCommand(tempAofPath, "longKey", longValue);

    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "longKey" && (string?)n.Value == longValue));
  }

  [TestMethod]
  public void ReplayInto_WithUnicodeValue_CorrectlyDeserializesUnicodeValue()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "unicodeKey", "こんにちは");
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "unicodeKey" && (string?)n.Value == "こんにちは"));
  }

  [TestMethod]
  public void ReplayInto_WithMultipleValuesOfDifferentTypes_DeserializesCorrectly()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "stringKey", "stringValue");
    WriteAofSetCommand(tempAofPath, "intKey", 42);
    WriteAofSetCommand(tempAofPath, "boolKey", true);
    WriteAofSetCommand(tempAofPath, "nullKey", null);

    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(4).Insert(Arg.Any<IntrusiveNode>());
  }

  [TestMethod]
  public void ReplayInto_IncompleteFileAtEnd_HandlesCorruptedData()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "key1", "value1");

    // Write an incomplete header at the end
    using (var fs = File.Open(tempAofPath, FileMode.Append, FileAccess.Write))
    {
      fs.WriteByte(0x01); // Start of incomplete record
    }

    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act & Assert - Should throw InvalidDataException due to incomplete header
    Assert.ThrowsException<InvalidDataException>(() => reader.ReplayInto(mockTable));
  }

  [TestMethod]
  public void ReplayInto_EmptyFile_DoesNotThrow()
  {
    // Arrange
    File.Create(tempAofPath).Dispose();
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act & Assert
    reader.ReplayInto(mockTable);
    mockTable.DidNotReceive().Insert(Arg.Any<IntrusiveNode>());
  }

  [TestMethod]
  public void ReplayInto_WithSpecialCharactersInKey_CorrectlyDeserializes()
  {
    // Arrange
    WriteAofSetCommand(tempAofPath, "key!@#$%", "value");
    var reader = new AofReader(tempAofPath);
    var mockTable = Substitute.For<IHashTable<IntrusiveNode>>();

    // Act
    reader.ReplayInto(mockTable);

    // Assert
    mockTable.Received(1).Insert(Arg.Is<IntrusiveNode>(n => n.Key == "key!@#$%"));
  }

  // Helper methods to write AOF records

  private void WriteAofSetCommand(string path, string key, object? value)
  {
    var keyBytes = Encoding.UTF8.GetBytes(key);
    var valueBytes = value switch
    {
      null => new byte[] { AofDefaults.NullValueType },
      int intValue => AofValueConverters.ConvertFromInt(intValue),
      string stringValue => AofValueConverters.ConvertFromString(stringValue),
      bool boolValue => AofValueConverters.ConvertFromBool(boolValue),
      _ => throw new ArgumentException($"Unsupported value type: {value.GetType()}")
    };

    var checksum = System.IO.Hashing.Crc32.HashToUInt32(valueBytes);

    using (var fs = File.Open(path, FileMode.Append, FileAccess.Write))
    {
      var header = new byte[1 + 4 + 4 + 4];
      header[0] = AofDefaults.SetCommandOpcode;
      System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(1, 4), keyBytes.Length);
      System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(5, 4), valueBytes.Length);
      System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(9, 4), checksum);

      fs.Write(header, 0, header.Length);
      fs.Write(keyBytes, 0, keyBytes.Length);
      fs.Write(valueBytes, 0, valueBytes.Length);
    }
  }

  private void WriteAofDelCommand(string path, string key)
  {
    var keyBytes = Encoding.UTF8.GetBytes(key);
    var valueBytes = new byte[] { AofDefaults.NullValueType };
    var checksum = System.IO.Hashing.Crc32.HashToUInt32(valueBytes);

    using (var fs = File.Open(path, FileMode.Append, FileAccess.Write))
    {
      var header = new byte[1 + 4 + 4 + 4];
      header[0] = AofDefaults.DelCommandOpcode;
      System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(1, 4), keyBytes.Length);
      System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(5, 4), valueBytes.Length);
      System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(9, 4), checksum);

      fs.Write(header, 0, header.Length);
      fs.Write(keyBytes, 0, keyBytes.Length);
      fs.Write(valueBytes, 0, valueBytes.Length);
    }
  }
}
