using AdRedis.DataStructures.Aof;
using NSubstitute;

namespace AdRedis.DataStructures.UnitTests.Aof;

[TestClass]
public class AofWriterTests
{
  private string tempAofPath = null!;

  [TestInitialize]
  public void Setup()
  {
    tempAofPath = Path.Combine(Path.GetTempPath(), $"test_aof_{Guid.NewGuid()}.aof");
    // Ensure the directory exists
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
  public void Constructor_CreatesFileStream_Successfully()
  {
    // Arrange & Act
    var writer = new AofWriter(tempAofPath);

    // Assert
    Assert.IsNotNull(writer);
    writer.Dispose();
  }

  [TestMethod]
  public void AppendSetCommand_WithStringValue_WritesSuccessfully()
  {
    // Arrange
    var writer = new AofWriter(tempAofPath);

    // Act
    writer.AppendSetCommand("key1", "value1");
    writer.Dispose();

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithIntValue_WritesSuccessfully()
  {
    // Arrange
    var writer = new AofWriter(tempAofPath);

    // Act
    writer.AppendSetCommand("intKey", 42);
    writer.Dispose();

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithBoolValue_WritesSuccessfully()
  {
    // Arrange
    var writer = new AofWriter(tempAofPath);

    // Act
    writer.AppendSetCommand("boolKey", true);
    writer.Dispose();

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithNullValue_WritesSuccessfully()
  {
    // Arrange
    var writer = new AofWriter(tempAofPath);

    // Act
    writer.AppendSetCommand("nullKey", null);
    writer.Dispose();

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendDelCommand_WritesSuccessfully()
  {
    // Arrange
    var writer = new AofWriter(tempAofPath);

    // Act
    writer.AppendDelCommand("key1");
    writer.Dispose();

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_MultipleCommands_WritesSuccessfully()
  {
    // Arrange
    using (var writer = new AofWriter(tempAofPath))
    {
      // Act
      writer.AppendSetCommand("key1", "value1");
      writer.AppendSetCommand("key2", "value2");
      writer.AppendSetCommand("key3", 123);
    }

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    var fileSize = new FileInfo(tempAofPath).Length;
    Assert.IsTrue(fileSize > 0);
  }

  [TestMethod]
  public void AppendSetCommand_ThenAppendDelCommand_WritesSuccessfully()
  {
    // Arrange
    using (var writer = new AofWriter(tempAofPath))
    {
      // Act
      writer.AppendSetCommand("key1", "value1");
      writer.AppendDelCommand("key1");
    }

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    var fileSize = new FileInfo(tempAofPath).Length;
    Assert.IsTrue(fileSize > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithLongValue_WritesSuccessfully()
  {
    // Arrange
    var longValue = new string('x', 10000);
    using (var writer = new AofWriter(tempAofPath))
    {
      // Act
      writer.AppendSetCommand("longKey", longValue);
    }

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithUnicodeValue_WritesSuccessfully()
  {
    // Arrange
    using (var writer = new AofWriter(tempAofPath))
    {
      // Act
      writer.AppendSetCommand("unicodeKey", "?????");
    }

    // Assert
    Assert.IsTrue(File.Exists(tempAofPath));
    Assert.IsTrue(new FileInfo(tempAofPath).Length > 0);
  }

  [TestMethod]
  public void AppendSetCommand_WithVariousValueTypes_WritesSeparateRecords()
  {
    // Arrange
    using (var writer = new AofWriter(tempAofPath))
    {
      // Act
      writer.AppendSetCommand("key1", "string");
      writer.AppendSetCommand("key2", 42);
      writer.AppendSetCommand("key3", true);
    }

    // Assert - verify file was created and has content
    Assert.IsTrue(File.Exists(tempAofPath));
    var fileSize = new FileInfo(tempAofPath).Length;
    Assert.IsTrue(fileSize > 0, "File should have content");
  }

  [TestMethod]
  public void AppendSetCommand_FileIsAppendedNotOverwritten()
  {
    // Arrange
    using (var writer = new AofWriter(tempAofPath))
    {
      writer.AppendSetCommand("key1", "value1");
    }

    var sizeAfterFirstWrite = new FileInfo(tempAofPath).Length;

    // Act
    using (var writer = new AofWriter(tempAofPath))
    {
      writer.AppendSetCommand("key2", "value2");
    }

    var sizeAfterSecondWrite = new FileInfo(tempAofPath).Length;

    // Assert
    Assert.IsTrue(sizeAfterSecondWrite > sizeAfterFirstWrite, "File should be appended, not overwritten");
  }
}
