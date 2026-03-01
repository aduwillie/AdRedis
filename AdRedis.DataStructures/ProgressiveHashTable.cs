using AdRedis.DataStructures.Aof;

namespace AdRedis.DataStructures;

internal class ProgressiveHashTable : IHashTable<IntrusiveNode>
{
  // Primary table (active buckets)
  private IntrusiveNode[] buckets;
  private int mask;

  // Secondary table (new buckets during resizing)
  private IntrusiveNode[]? newBuckets;
  private int newMask;

  // Rehash progress tracking
  // Track which old bucket we're currently rehashing from
  private int rehashIndex;

  private int count;
  private const double LoadFactorThreshold = 0.75;

  private const string AofFilePath = "data.aof";
  private readonly IAofWriter aofWriter;
  private readonly IAofReader aofReader;

  public ProgressiveHashTable(int initialCapacityPowerOfTwo)
  {
    if (initialCapacityPowerOfTwo <= 0 || (initialCapacityPowerOfTwo & (initialCapacityPowerOfTwo - 1)) != 0)
    {
      throw new ArgumentException("Capacity must be a power of two.", nameof(initialCapacityPowerOfTwo));
    }

    buckets = new IntrusiveNode[initialCapacityPowerOfTwo];
    mask = initialCapacityPowerOfTwo - 1;

    rehashIndex = -1;

    var pathToAof = Path.Combine(
      Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
      "AdRedis",
      AofFilePath);
    aofWriter = new AofWriter(pathToAof);
    aofReader = new AofReader(pathToAof);
  }

  public void Initialize()
  {
    aofReader.ReplayInto(this);
  }

  public void Insert(IntrusiveNode node)
  {
    EnsureCapacity(); // Check if we need to start resizing
    Rehash(); // Progressively rehash one bucket before inserting

    // If rehashing is in progress, insert into the new table; otherwise, insert into the old table
    IntrusiveNode?[] target = newBuckets ?? buckets;
    int targetMask = newBuckets is not null ? newMask : mask;

    int index = node.Hash & targetMask;
    node.Next = target[index];
    target[index] = node;

    // Increment count only when inserting into the active table
    count++;
    aofWriter.AppendSetCommand(node.Key, node.Value);
  }

  public IntrusiveNode? Find(int hash, Predicate<IntrusiveNode> match)
  {
    Rehash(); // Progressively rehash one bucket before searching

    // Search in the active table
    if (newBuckets is not null)
    {
      int index = hash & newMask;
      for (IntrusiveNode? node = newBuckets[index]; node is not null; node = node.Next)
      {
        if (match(node))
          return node;
      }
    }
    else
    {
      int index = hash & mask;
      for (IntrusiveNode? node = buckets[index]; node is not null; node = node.Next)
      {
        if (match(node))
          return node;
      }
    }

    return null;
  }

  public bool Remove(IntrusiveNode node)
  {
    Rehash(); // Progressively rehash one bucket before removing

    var removed = RemoveFromBucket(newBuckets, newMask, node) // Try to remove from the new table first if it exists
      || RemoveFromBucket(buckets, mask, node);               // Then try to remove from the old table

    if (removed)
    {
      count--;
      aofWriter.AppendDelCommand(node.Key);
    }

    return removed;
  }

  private bool RemoveFromBucket(IntrusiveNode?[]? bucket, int mask, IntrusiveNode node)
  {
    if (bucket is null)
      return false;

    int index = node.Hash & mask;

    IntrusiveNode? current = bucket[index];
    IntrusiveNode? previous = null;

    while (current is not null)
    {
      if (current == node)
      {
        if (previous == null)
        {
          bucket[index] = current.Next!;
        }
        else
        {
          previous.Next = current.Next;
        }
        return true;
      }
      previous = current;
      current = current.Next;
    }
    return false;
  }

  private void Rehash()
  {
    if (newBuckets is null)
      return;

    int oldLength = buckets.Length;

    // Move one bucket from the old table to the new table
    while (rehashIndex < oldLength)
    {
      IntrusiveNode? node = buckets[rehashIndex]; // Copy over the current bucket
      buckets[rehashIndex] = null!; // Clear old bucket (force non-null since array is IntrusiveNode[])

      // Move all nodes in this bucket to the new table
      while (node is not null)
      {
        IntrusiveNode? next = node.Next; // Save next node before moving

        int newIndex = node.Hash & newMask; // Calculate new index in the new table
        node.Next = newBuckets[newIndex]; // Insert at the head of the new bucket
        newBuckets[newIndex] = node; // Update new bucket head
        node = next; // Move to next node in old bucket
      }

      rehashIndex++;
      break;
    }

    if (rehashIndex >= oldLength)
    {
      // Rehashing complete, switch to new table
      buckets = newBuckets!;
      mask = newMask;

      newBuckets = null;
      rehashIndex = 0;
    }
  }

  private void EnsureCapacity()
  {
    if (newBuckets is not null)
      return;

    if (count <= buckets.Length * LoadFactorThreshold)
      return;

    // Start resizing
    newBuckets = new IntrusiveNode[buckets.Length * 2];
    newMask = newBuckets.Length - 1;
    rehashIndex = 0;
  }

  public IEnumerable<IntrusiveNode> EnumerateAll()
  {
    // Snapshot of current state to avoid issues with concurrent modifications
    var oldRef = buckets;
    var newRef = newBuckets;
    var boundary = rehashIndex;

    // Safe bounds for enumeration
    if (boundary < 0)
      boundary = 0;
    if (boundary > oldRef.Length)
      boundary = oldRef.Length;

    // Enumerate unmigrated buckets from the old table
    foreach (var node in EnumerateBucket(oldRef, boundary, oldRef.Length - 1))
      yield return node;

    // Enumerate migrated buckets from the new table
    if (newRef is not null)
    {
      foreach (var node in EnumerateBucket(newRef, 0, newRef.Length - 1))
        yield return node;
    }
  }

  public IEnumerable<IntrusiveNode> EnumerateBucket(IntrusiveNode?[]? bucket, int startIndex, int endIndex)
  {
    if (bucket is null)
      yield break;

    var idx = startIndex;
    while (idx <= endIndex)
    {
      // Use Volatile.Read to ensure we see the most up-to-date reference to the bucket head
      // The value is read from memory directly, not the cache register, ensuring visibility of changes made by other threads.
      var current = Volatile.Read(ref bucket[idx]);
      while (current != null)
      {
        yield return current;
        current = current.Next;
      }
      idx++;
    }
  }
}
