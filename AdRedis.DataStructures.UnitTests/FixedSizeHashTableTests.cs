using NSubstitute;

namespace AdRedis.DataStructures.UnitTests;

[TestClass]
public class FixedSizeHashTableTests
{
  [TestMethod]
  public void Insert_And_Find_Works()
  {
    var table = new FixedSizeHashTable<StringIntrusiveNode>(8);

    var a = new StringIntrusiveNode("apple", "red");
    var b = new StringIntrusiveNode("banana", "yellow");

    table.Insert(a);
    table.Insert(b);

    var foundA = table.Find(a.Hash, n => n.Key == "apple");
    var foundB = table.Find(b.Hash, n => n.Key == "banana");

    Assert.IsNotNull(foundA);
    Assert.IsNotNull(foundB);
    Assert.AreEqual("red", foundA!.Value);
    Assert.AreEqual("yellow", foundB!.Value);
  }

  [TestMethod]
  public void Insert_Creates_Collision_Chain()
  {
    var table = new FixedSizeHashTable<StringIntrusiveNode>(4);

    var a = Substitute.For<StringIntrusiveNode>("A", "1");
    var b = Substitute.For<StringIntrusiveNode>("B", "2");

    a.Hash.Returns(2);
    b.Hash.Returns(2);

    table.Insert(a);
    table.Insert(b);

    var head = table.Find(2, n => true);

    Assert.IsNotNull(head);
    Assert.AreEqual("B", head!.Key);
    Assert.AreEqual("A", head.Next!.Key);
  }

  [TestMethod]
  public void Remove_Head_Node_Works()
  {
    var table = new FixedSizeHashTable<StringIntrusiveNode>(4);

    var a = new StringIntrusiveNode("A", "1");
    var b = new StringIntrusiveNode("B", "2");

    table.Insert(a);
    table.Insert(b);

    Assert.IsTrue(table.Remove(b));

    var found = table.Find(a.Hash, n => n.Key == "A");
    Assert.IsNotNull(found);
  }

  [TestMethod]
  public void Remove_Middle_Node_Works()
  {
    var table = new FixedSizeHashTable<StringIntrusiveNode>(4);

    var a = Substitute.For<StringIntrusiveNode>("A", "1");
    var b = Substitute.For<StringIntrusiveNode>("B", "2");
    var c = Substitute.For<StringIntrusiveNode>("C", "3");

    a.Hash.Returns(1);
    b.Hash.Returns(1);
    c.Hash.Returns(1);

    table.Insert(a);
    table.Insert(b);
    table.Insert(c);

    // Chain: c -> b -> a
    Assert.IsTrue(table.Remove(b));

    var head = table.Find(1, n => true);

    Assert.IsNotNull(head);
    Assert.AreEqual("C", head!.Key);
    Assert.AreEqual("A", head.Next!.Key);
  }

  [TestMethod]
  public void Remove_Nonexistent_Node_Returns_False()
  {
    var table = new FixedSizeHashTable<StringIntrusiveNode>(4);

    var a = new StringIntrusiveNode("A", "1");
    var b = new StringIntrusiveNode("B", "2");

    table.Insert(a);

    Assert.IsFalse(table.Remove(b));
  }

  [TestMethod]
  public void EnsureThat_Capacity_Must_Be_Power_Of_Two()
  {
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable<StringIntrusiveNode>(3));
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable<StringIntrusiveNode>(0));
    Assert.ThrowsException<ArgumentException>(() => new FixedSizeHashTable<StringIntrusiveNode>(-4));
  }

  [TestMethod]
  public void Ensure_That_Hash_Is_Always_Positive()
  {
    var node1 = new StringIntrusiveNode("test", "value");
    var node2 = new StringIntrusiveNode("a", "137");
    var node3 = new StringIntrusiveNode("bde6", "this is a long word");
    var node4 = new StringIntrusiveNode("test", "_ and some weird stuff!");

    Assert.IsTrue(node1.Hash >= 0);
    Assert.IsTrue(node2.Hash >= 0);
    Assert.IsTrue(node3.Hash >= 0);
    Assert.IsTrue(node4.Hash >= 0);
  }
}

