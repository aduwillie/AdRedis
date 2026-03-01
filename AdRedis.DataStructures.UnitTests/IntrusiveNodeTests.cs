namespace AdRedis.DataStructures.UnitTests;

[TestClass]
public class IntrusiveNodeTests
{
  [TestMethod]
  public void Constructor_WithStringKey_CreatesNodeWithNullValueType()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key");

    // Assert
    Assert.AreEqual("test-key", node.Key);
    Assert.AreEqual(0x00, node.ValueType);
    Assert.IsNull(node.Value);
    Assert.IsNull(node.Next);
  }

  [TestMethod]
  public void Constructor_WithStringKeyAndIntValue_CreatesNodeWithIntValueType()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", 42);

    // Assert
    Assert.AreEqual("test-key", node.Key);
    Assert.AreEqual(0x01, node.ValueType);
    Assert.AreEqual(42, node.Value);
    Assert.IsNull(node.Next);
  }

  [TestMethod]
  public void Constructor_WithStringKeyAndStringValue_CreatesNodeWithStringValueType()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", "test-value");

    // Assert
    Assert.AreEqual("test-key", node.Key);
    Assert.AreEqual(0x02, node.ValueType);
    Assert.AreEqual("test-value", node.Value);
    Assert.IsNull(node.Next);
  }

  [TestMethod]
  public void Constructor_WithStringKeyAndBoolValue_CreatesNodeWithBoolValueType()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", true);

    // Assert
    Assert.AreEqual("test-key", node.Key);
    Assert.AreEqual(0x03, node.ValueType);
    Assert.AreEqual(true, node.Value);
    Assert.IsNull(node.Next);
  }

  [TestMethod]
  public void Hash_ComputedFromKey_IsNonNegative()
  {
    // Arrange
    var node = new IntrusiveNode("test-key");

    // Act
    var hash = node.Hash;

    // Assert
    Assert.IsTrue(hash >= 0, "Hash should be non-negative");
  }

  [TestMethod]
  public void Hash_SameKeyProducesSameHash()
  {
    // Arrange
    var node1 = new IntrusiveNode("test-key");
    var node2 = new IntrusiveNode("test-key");

    // Act & Assert
    Assert.AreEqual(node1.Hash, node2.Hash);
  }

  [TestMethod]
  public void Hash_DifferentKeysProduceDifferentHashes()
  {
    // Arrange
    var node1 = new IntrusiveNode("key1");
    var node2 = new IntrusiveNode("key2");

    // Act & Assert
    Assert.AreNotEqual(node1.Hash, node2.Hash);
  }

  [TestMethod]
  public void Next_CanBeLinkedToAnotherNode()
  {
    // Arrange
    var node1 = new IntrusiveNode("key1", "value1");
    var node2 = new IntrusiveNode("key2", "value2");

    // Act
    node1.Next = node2;

    // Assert
    Assert.AreEqual(node2, node1.Next);
  }

  [TestMethod]
  public void Constructor_WithNullKey_ThrowsArgumentException()
  {
    // Arrange, Act & Assert
    Assert.ThrowsException<ArgumentNullException>(() => new IntrusiveNode(null!));
    Assert.ThrowsException<ArgumentException>(() => new IntrusiveNode(""));
    Assert.ThrowsException<ArgumentException>(() => new IntrusiveNode("   "));
  }

  [TestMethod]
  public void Constructor_WithNullStringValue_ThrowsArgumentException()
  {
    // Arrange, Act & Assert
    Assert.ThrowsException<ArgumentNullException>(() => new IntrusiveNode("key", (string)null!));
    Assert.ThrowsException<ArgumentException>(() => new IntrusiveNode("key", ""));
    Assert.ThrowsException<ArgumentException>(() => new IntrusiveNode("key", "   "));
  }

  [TestMethod]
  public void ToString_ReturnsKeyValuePair()
  {
    // Arrange
    var node = new IntrusiveNode("test-key", "test-value");

    // Act
    var result = node.ToString();

    // Assert
    Assert.AreEqual("test-key:test-value", result);
  }

  [TestMethod]
  public void Constructor_WithZeroIntValue_CreatesNodeWithZero()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", 0);

    // Assert
    Assert.AreEqual(0, node.Value);
    Assert.AreEqual(0x01, node.ValueType);
  }

  [TestMethod]
  public void Constructor_WithNegativeIntValue_CreatesNodeWithNegativeValue()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", -42);

    // Assert
    Assert.AreEqual(-42, node.Value);
    Assert.AreEqual(0x01, node.ValueType);
  }

  [TestMethod]
  public void Constructor_WithBoolFalse_CreatesNodeWithFalse()
  {
    // Arrange & Act
    var node = new IntrusiveNode("test-key", false);

    // Assert
    Assert.AreEqual(false, node.Value);
    Assert.AreEqual(0x03, node.ValueType);
  }

  [TestMethod]
  public void Key_IsReadOnly()
  {
    // Arrange
    var node = new IntrusiveNode("test-key");

    // Act & Assert - attempting to set should fail at compile time
    // This test verifies the property is read-only at runtime if accessed via reflection
    var keyProperty = typeof(IntrusiveNode).GetProperty("Key");
    Assert.IsNotNull(keyProperty);
    Assert.IsFalse(keyProperty.CanWrite);
  }

  [TestMethod]
  public void ValueType_IsReadOnly()
  {
    // Arrange
    var node = new IntrusiveNode("test-key", "value");

    // Act & Assert
    var valueTypeProperty = typeof(IntrusiveNode).GetProperty("ValueType");
    Assert.IsNotNull(valueTypeProperty);
    Assert.IsFalse(valueTypeProperty.CanWrite);
  }

  [TestMethod]
  public void Value_IsReadOnly()
  {
    // Arrange
    var node = new IntrusiveNode("test-key", "value");

    // Act & Assert
    var valueProperty = typeof(IntrusiveNode).GetProperty("Value");
    Assert.IsNotNull(valueProperty);
    Assert.IsFalse(valueProperty.CanWrite);
  }
}
