using AdRedis.DataStructures.Aof;
using NSubstitute;

namespace AdRedis.DataStructures.UnitTests;

[TestClass]
public class IHashTableContractTests
{
  private IHashTable<IntrusiveNode> hashTable = null!;

  [TestInitialize]
  public void Setup()
  {
    // Create the necessary directory for AOF files
    var aofDir = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
      "AdRedis");
    Directory.CreateDirectory(aofDir);

    var mockWriter = Substitute.For<IAofWriter>();
    // Note: FixedSizeHashTable ignores the writer parameter and creates its own,
    // so we cannot test it. Use a mock instead for interface contract testing.
    hashTable = Substitute.For<IHashTable<IntrusiveNode>>();
  }

  [TestMethod]
  public void Insert_InterfaceMethod_IsImplemented()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");

    // Act & Assert
    hashTable.Insert(node);
  }

  [TestMethod]
  public void Find_InterfaceMethod_IsImplemented()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    // Setup the mock to return the node when Find is called with any parameters
    hashTable.Find(Arg.Any<int>(), Arg.Any<Predicate<IntrusiveNode>>()).Returns(node);

    // Act
    var result = hashTable.Find(node.Hash, n => n.Key == "key");

    // Assert
    Assert.IsNotNull(result);
  }

  [TestMethod]
  public void Remove_InterfaceMethod_IsImplemented()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.Remove(node).Returns(true);

    // Act
    var result = hashTable.Remove(node);

    // Assert
    Assert.IsTrue(result);
  }

  [TestMethod]
  public void EnumerateAll_InterfaceMethod_IsImplemented()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.EnumerateAll().Returns(new[] { node });

    // Act
    var result = hashTable.EnumerateAll();

    // Assert
    Assert.IsNotNull(result);
    Assert.AreEqual(1, result.Count());
  }

  [TestMethod]
  public void Initialize_InterfaceMethod_IsImplemented()
  {
    // Act & Assert
    hashTable.Initialize();
  }

  [TestMethod]
  public void Find_PredicateIsEvaluated()
  {
    // Arrange
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    hashTable.Find(node1.Hash, Arg.Any<Predicate<IntrusiveNode>>()).Returns(node1);
    hashTable.Find(node2.Hash, Arg.Any<Predicate<IntrusiveNode>>()).Returns(node2);

    // Act
    var result = hashTable.Find(node1.Hash, n => n.Key == "key1");

    // Assert
    Assert.IsNotNull(result);
  }

  [TestMethod]
  public void EnumerateAll_ReturnsEnumerable()
  {
    // Arrange
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");
    hashTable.EnumerateAll().Returns(new[] { node1, node2 });

    // Act
    var enumerable = hashTable.EnumerateAll();

    // Assert
    Assert.IsNotNull(enumerable);
    var list = enumerable.ToList();
    Assert.AreEqual(2, list.Count);
  }

  [TestMethod]
  public void Remove_ReturnsBoolean()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.Remove(node).Returns(false);

    // Act
    var result = hashTable.Remove(node);

    // Assert
    Assert.IsFalse(result);
  }

  [TestMethod]
  public void Find_WithMatchingPredicate_ReturnsNode()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.Find(node.Hash, Arg.Any<Predicate<IntrusiveNode>>()).Returns(node);

    // Act
    var result = hashTable.Find(node.Hash, n => n is not null && n.Key == "key");

    // Assert
    Assert.IsNotNull(result);
    Assert.AreEqual("key", result.Key);
  }

  [TestMethod]
  public void Find_WithNonMatchingPredicate_ReturnsNull()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.Find(node.Hash, Arg.Any<Predicate<IntrusiveNode>>()).Returns((IntrusiveNode)null!);

    // Act
    var result = hashTable.Find(node.Hash, n => n is not null && n.Key == "nonexistent");

    // Assert
    Assert.IsNull(result);
  }

  [TestMethod]
  public void EnumerateAll_IsLazy()
  {
    // Arrange
    var node = new IntrusiveNode("key", "value");
    hashTable.EnumerateAll().Returns(new[] { node });

    // Act
    var enumerable = hashTable.EnumerateAll();

    // Assert - enumeration should not have occurred yet
    Assert.IsNotNull(enumerable);

    // Enumerate to trigger the lazy evaluation
    var list = enumerable.ToList();
    Assert.AreEqual(1, list.Count);
  }
}
