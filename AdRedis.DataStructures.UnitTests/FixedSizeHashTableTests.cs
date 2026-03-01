using AdRedis.DataStructures.Aof;
using NSubstitute;

namespace AdRedis.DataStructures.UnitTests;

[TestClass]
[DoNotParallelize]
public class FixedSizeHashTableTests
{
  private FixedSizeHashTable? hashTable;
  private static readonly string AofFilePath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "AdRedis",
    "data.aof");

  [AssemblyInitialize]
  public static void AssemblyInit(TestContext context)
  {
    // Create the AOF directory at the start
    var aofDir = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
      "AdRedis");
    Directory.CreateDirectory(aofDir);
  }

  [TestInitialize]
  public void Setup()
  {
    // Force garbage collection to close any lingering file handles
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    
    // Clean up AOF file before each test to prevent file locking
    CleanupAofFile();
    System.Threading.Thread.Sleep(200); // Longer delay to ensure file handles are released
  }

  [TestCleanup]
  public void Cleanup()
  {
    hashTable = null;
    
    // Force garbage collection to close file handles from AofWriter
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    
    // Clean up AOF file after each test
    System.Threading.Thread.Sleep(100);
    CleanupAofFile();
  }

  private static void CleanupAofFile()
  {
    try
    {
      if (File.Exists(AofFilePath))
      {
        // Try multiple times if file is locked
        for (int i = 0; i < 3; i++)
        {
          try
          {
            File.Delete(AofFilePath);
            break;
          }
          catch (IOException)
          {
            if (i < 2)
            {
              System.Threading.Thread.Sleep(50);
            }
            else
            {
              throw;
            }
          }
        }
      }
    }
    catch
    {
      // File might still be locked, continue anyway
    }
  }

  [TestMethod]
  public void Constructor_WithValidPowerOfTwo_Succeeds()
  {
    // Arrange & Act
    var mockWriter = Substitute.For<IAofWriter>();
    var table = new FixedSizeHashTable(4, mockWriter);

    // Assert
    Assert.IsNotNull(table);
  }

  [TestMethod]
  public void Constructor_WithInvalidCapacity_ThrowsArgumentException()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();

    // Act & Assert
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable(3, mockWriter));
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable(0, mockWriter));
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable(-1, mockWriter));
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable(5, mockWriter));
  }

  [TestMethod]
  public void Insert_SingleNode_InsertsSuccessfully()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("key1", "value1");

    // Act
    hashTable.Insert(node);

    // Assert
    var found = hashTable.Find(node.Hash, n => n.Key == "key1");
    Assert.IsNotNull(found);
    Assert.AreEqual("key1", found.Key);
    Assert.AreEqual("value1", found.Value);
  }

  [TestMethod]
  public void Insert_MultipleNodes_InsertsSuccessfully()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    var node3 = new IntrusiveNode("key3", "value3");

    // Act
    hashTable.Insert(node1);
    hashTable.Insert(node2);
    hashTable.Insert(node3);

    // Assert
    Assert.IsNotNull(hashTable.Find(node1.Hash, n => n.Key == "key1"));
    Assert.IsNotNull(hashTable.Find(node2.Hash, n => n.Key == "key2"));
    Assert.IsNotNull(hashTable.Find(node3.Hash, n => n.Key == "key3"));
  }

  [TestMethod]
  public void Find_ExistingNode_ReturnsNode()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("key1", "value1");
    hashTable.Insert(node);

    // Act
    var found = hashTable.Find(node.Hash, n => n.Key == "key1");

    // Assert
    Assert.IsNotNull(found);
    Assert.AreEqual("key1", found.Key);
    Assert.AreEqual("value1", found.Value);
  }

  [TestMethod]
  public void Find_NonExistentNode_ReturnsNull()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("key1", "value1");
    hashTable.Insert(node);

    // Act
    var found = hashTable.Find(node.Hash + 1000, n => n.Key == "nonexistent");

    // Assert
    Assert.IsNull(found);
  }

  [TestMethod]
  public void Find_WithPredicate_ReturnsCorrectNode()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    hashTable.Insert(node1);
    hashTable.Insert(node2);

    // Act
    var found = hashTable.Find(node2.Hash, n => n.Key == "key2");

    // Assert
    Assert.IsNotNull(found);
    Assert.AreEqual("key2", found.Key);
  }

  [TestMethod]
  public void Remove_ExistingNode_RemovesSuccessfully()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("key1", "value1");
    hashTable.Insert(node);

    // Act
    var removed = hashTable.Remove(node);

    // Assert
    Assert.IsTrue(removed);
    var found = hashTable.Find(node.Hash, n => n.Key == "key1");
    Assert.IsNull(found);
  }

  [TestMethod]
  public void Remove_NonExistentNode_ReturnsFalse()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("key1", "value1");

    // Act
    var removed = hashTable.Remove(node);

    // Assert
    Assert.IsFalse(removed);
  }

  [TestMethod]
  public void Remove_MiddleNodeInChain_RemovesCorrectly()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var nodes = new List<IntrusiveNode>
    {
      new("key1", "value1"),
      new("key2", "value2"),
      new("key3", "value3")
    };

    foreach (var node in nodes)
    {
      hashTable.Insert(node);
    }

    // Act
    var removed = hashTable.Remove(nodes[1]);

    // Assert
    Assert.IsTrue(removed);
    var found = hashTable.Find(nodes[1].Hash, n => n.Key == "key2");
    Assert.IsNull(found);
  }

  [TestMethod]
  public void EnumerateAll_EmptyTable_ReturnsEmpty()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);

    // Act
    var enumerable = hashTable.EnumerateAll().ToList();

    // Assert
    Assert.AreEqual(0, enumerable.Count);
  }

  [TestMethod]
  public void EnumerateAll_WithNodes_ReturnsAllNodes()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var nodes = new List<IntrusiveNode>
    {
      new("key1", "value1"),
      new("key2", "value2"),
      new("key3", "value3")
    };

    foreach (var node in nodes)
    {
      hashTable.Insert(node);
    }

    // Act
    var enumerable = hashTable.EnumerateAll().ToList();

    // Assert
    Assert.AreEqual(3, enumerable.Count);
    CollectionAssert.AreEquivalent(nodes, enumerable);
  }

  [TestMethod]
  public void Insert_SameKeyMultipleTimes_HandlesCollisions()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key1", "value2");

    // Act
    hashTable.Insert(node1);
    hashTable.Insert(node2);

    // Assert
    var enumerable = hashTable.EnumerateAll().ToList();
    Assert.AreEqual(2, enumerable.Count);
  }

  [TestMethod]
  public void Insert_WithIntValue_WorksCorrectly()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("intKey", 42);

    // Act
    hashTable.Insert(node);

    // Assert
    var found = hashTable.Find(node.Hash, n => n.Key == "intKey");
    Assert.IsNotNull(found);
    Assert.AreEqual(42, found.Value);
  }

  [TestMethod]
  public void Insert_WithBoolValue_WorksCorrectly()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node = new IntrusiveNode("boolKey", true);

    // Act
    hashTable.Insert(node);

    // Assert
    var found = hashTable.Find(node.Hash, n => n.Key == "boolKey");
    Assert.IsNotNull(found);
    Assert.AreEqual(true, found.Value);
  }

  [TestMethod]
  public void Find_WithComplexPredicate_ReturnsCorrectNode()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("prefix_key1", "value1");
    var node2 = new IntrusiveNode("prefix_key2", "value2");
    hashTable.Insert(node1);
    hashTable.Insert(node2);

    // Act
    var found = hashTable.Find(node2.Hash, n => n.Key.StartsWith("prefix_") && n.Value?.ToString() == "value2");

    // Assert
    Assert.IsNotNull(found);
    Assert.AreEqual("prefix_key2", found.Key);
  }

  [TestMethod]
  public void Remove_FirstNodeInChain_RemovesCorrectly()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    hashTable.Insert(node1);
    hashTable.Insert(node2);

    // Act
    var removed = hashTable.Remove(node1);

    // Assert
    Assert.IsTrue(removed);
    var found = hashTable.Find(node1.Hash, n => n.Key == "key1");
    Assert.IsNull(found);
  }

  [TestMethod]
  public void RemoveAndReinsert_SameKey_WorksCorrectly()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    hashTable.Insert(node1);

    // Act
    hashTable.Remove(node1);
    var node2 = new IntrusiveNode("key1", "value2");
    hashTable.Insert(node2);

    // Assert
    var found = hashTable.Find(node2.Hash, n => n.Key == "key1");
    Assert.IsNotNull(found);
    Assert.AreEqual("value2", found.Value);
  }

  [TestMethod]
  public void EnumerateAll_AfterRemove_ReturnsRemainingNodes()
  {
    // Arrange
    var mockWriter = Substitute.For<IAofWriter>();
    hashTable = new FixedSizeHashTable(4, mockWriter);
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    var node3 = new IntrusiveNode("key3", "value3");
    hashTable.Insert(node1);
    hashTable.Insert(node2);
    hashTable.Insert(node3);

    // Act
    hashTable.Remove(node2);
    var enumerable = hashTable.EnumerateAll().ToList();

    // Assert
    Assert.AreEqual(2, enumerable.Count);
    Assert.IsTrue(enumerable.Any(n => n.Key == "key1"));
    Assert.IsTrue(enumerable.Any(n => n.Key == "key3"));
    Assert.IsFalse(enumerable.Any(n => n.Key == "key2"));
  }
}
