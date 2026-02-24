using System.Reflection;

namespace AdRedis.DataStructures.UnitTests;

[TestClass]
public class ProgressiveHashTableTests
{
  // Utility to read private fields
  private object GetPrivate(object obj, string name)
  {
    return obj.GetType()
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!
        .GetValue(obj)!;
  }


  [TestMethod]
  public void Insert_And_Find_Works()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    var a = new StringIntrusiveNode("apple", "red");
    var b = new StringIntrusiveNode("banana", "yellow");

    table.Insert(a);
    table.Insert(b);

    Assert.AreEqual("red",
        table.Find(a.Hash, n => n!.Key == "apple")!.Value);

    Assert.AreEqual("yellow",
        table.Find(b.Hash, n => n!.Key == "banana")!.Value);
  }

  [TestMethod]
  public void Resize_Starts_After_LoadFactor()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    table.Insert(new StringIntrusiveNode("A", "1"));
    table.Insert(new StringIntrusiveNode("B", "2"));
    table.Insert(new StringIntrusiveNode("C", "3"));
    table.Insert(new StringIntrusiveNode("D", "4")); // triggers resize

    // Insert triggers first rehash step
    table.Insert(new StringIntrusiveNode("E", "5"));

    int rehashIndex = (int)GetPrivate(table, "rehashIndex");
    Assert.AreEqual(1, rehashIndex);
  }

  [TestMethod]
  public void Insert_During_Rehash_Goes_To_New_Table()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    table.Insert(new StringIntrusiveNode("A", "1"));
    table.Insert(new StringIntrusiveNode("B", "2"));
    table.Insert(new StringIntrusiveNode("C", "3"));
    table.Insert(new StringIntrusiveNode("D", "4")); // triggers resize

    var e = new StringIntrusiveNode("E", "5");
    table.Insert(e);

    var newBuckets = (StringIntrusiveNode[])GetPrivate(table, "newBuckets");

    bool found = false;
    foreach (var bucket in newBuckets)
    {
      var n = bucket;
      while (n != null)
      {
        if (n.Key == "E")
          found = true;
        n = n.Next;
      }
    }

    Assert.IsTrue(found);
  }

  [TestMethod]
  public void Find_During_Rehash_Searches_Both_Tables()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    var a = new StringIntrusiveNode("A", "1");
    var b = new StringIntrusiveNode("B", "2");
    var c = new StringIntrusiveNode("C", "3");
    var d = new StringIntrusiveNode("D", "4");

    table.Insert(a);
    table.Insert(b);
    table.Insert(c);
    table.Insert(d); // triggers resize

    // A is still in old table before migration
    var found = table.Find(a.Hash, n => n.Key == "A");
    Assert.IsNotNull(found);
  }

  [TestMethod]
  public void Remove_Works_During_Rehash()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    var a = new StringIntrusiveNode("A", "1");
    var b = new StringIntrusiveNode("B", "2");
    var c = new StringIntrusiveNode("C", "3");
    var d = new StringIntrusiveNode("D", "4");

    table.Insert(a);
    table.Insert(b);
    table.Insert(c);
    table.Insert(d); // triggers resize

    Assert.IsTrue(table.Remove(b));

    var found = table.Find(b.Hash, n => n.Key == "B");
    Assert.IsNull(found);
  }

  [TestMethod]
  public void Full_Rehash_Completes_After_Enough_Operations()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    table.Insert(new StringIntrusiveNode("A", "1"));
    table.Insert(new StringIntrusiveNode("B", "2"));
    table.Insert(new StringIntrusiveNode("C", "3"));
    table.Insert(new StringIntrusiveNode("D", "4")); // triggers resize

    // Perform enough operations to migrate all 4 buckets
    table.Insert(new StringIntrusiveNode("E", "5"));
    table.Insert(new StringIntrusiveNode("F", "6"));
    table.Insert(new StringIntrusiveNode("G", "7"));
    table.Insert(new StringIntrusiveNode("H", "8"));

    var newBuckets = GetPrivate(table, "newBuckets");
    Assert.IsNull(newBuckets); // rehash completed
  }

  [TestMethod]
  public void Insert_After_Rehash_Completes_Goes_To_Main_Table()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    // Fill and trigger first resize
    table.Insert(new StringIntrusiveNode("A", "1"));
    table.Insert(new StringIntrusiveNode("B", "2"));
    table.Insert(new StringIntrusiveNode("C", "3"));
    table.Insert(new StringIntrusiveNode("D", "4"));

    // Complete first rehash (4 more rehash operations)
    table.Insert(new StringIntrusiveNode("E", "5"));
    table.Insert(new StringIntrusiveNode("F", "6"));
    table.Insert(new StringIntrusiveNode("G", "7"));
    table.Insert(new StringIntrusiveNode("H", "8"));

    // At this point, first rehash is complete and newBuckets is null
    var newBucketsAfterFirstRehash = GetPrivate(table, "newBuckets");
    Assert.IsNull(newBucketsAfterFirstRehash);

    // Now insert X - since no resize is triggered yet, it goes to the main (resized) table
    var x = new StringIntrusiveNode("X", "99");
    table.Insert(x);

    // X should be found in the table
    var found = table.Find(x.Hash, n => n.Key == "X");
    Assert.IsNotNull(found);
  }

  [TestMethod]
  public void Remove_From_New_Table_During_Rehash_Works()
  {
    var table = new ProgressiveHashTable<StringIntrusiveNode>(4);

    table.Insert(new StringIntrusiveNode("A", "1"));
    table.Insert(new StringIntrusiveNode("B", "2"));
    table.Insert(new StringIntrusiveNode("C", "3"));
    table.Insert(new StringIntrusiveNode("D", "4")); // triggers resize

    var e = new StringIntrusiveNode("E", "5");
    table.Insert(e); // goes to new table

    Assert.IsTrue(table.Remove(e));

    var found = table.Find(e.Hash, n => n.Key == "E");
    Assert.IsNull(found);
  }
}

