namespace AdRedis.DataStructures;

internal class ProgressiveHashTable<T> where T : class, IIntrusiveHashNode<T>
{
  // Primary table (active buckets)
  private T?[] buckets;
  private int mask;

  // Secondary table (new buckets during resizing)
  private T[]? newBuckets;
  private int newMask;

  // Rehash progress tracking
  // Track which old bucket we're currently rehashing from
  private int rehashIndex;

  private int count;
  private const double LoadFactorThreshold = 0.75;

  public ProgressiveHashTable(int initialCapacityPowerOfTwo)
  {
    if (initialCapacityPowerOfTwo <= 0 || (initialCapacityPowerOfTwo & (initialCapacityPowerOfTwo - 1)) != 0)
    {
      throw new ArgumentException("Capacity must be a power of two.", nameof(initialCapacityPowerOfTwo));
    }

    buckets = new T[initialCapacityPowerOfTwo];
    mask = initialCapacityPowerOfTwo - 1;

    rehashIndex = -1;
  }

  public void Insert(T node)
  {
    EnsureCapacity(); // Check if we need to start resizing
    Rehash(); // Progressively rehash one bucket before inserting

    // If rehashing is in progress, insert into the new table; otherwise, insert into the old table
    T?[] target = newBuckets ?? buckets;
    int targetMask = newBuckets is not null ? newMask : mask;

    int index = node.Hash & targetMask;
    node.Next = target[index];
    target[index] = node;

    // Increment count only when inserting into the active table
    count++;
  }

  public T? Find(int hash, Predicate<T?> match)
  {
    Rehash(); // Progressively rehash one bucket before searching

    // Search in the active table
    if (newBuckets is not null)
    {
      int index = hash & newMask;
      for (T? node = newBuckets[index]; node is not null; node = node.Next)
      {
        if (match(node))
          return node;
      }
    }
    else
    {
      int index = hash & mask;
      for (T? node = buckets[index]; node is not null; node = node.Next)
      {
        if (match(node))
          return node;
      }
    }

    return null;
  }

  public bool Remove(T node)
  {
    Rehash(); // Progressively rehash one bucket before removing

    var removed = RemoveFromBucket(newBuckets, newMask, node) // Try to remove from the new table first if it exists
      || RemoveFromBucket(buckets, mask, node);               // Then try to remove from the old table

    if (removed)
      count--;

    return removed;
  }

  private bool RemoveFromBucket(T?[]? bucket, int mask, T node)
  {
    if (bucket is null)
      return false;

    int index = node.Hash & mask;

    T? current = bucket[index];
    T? previous = null;

    while (current is not null)
    {
      if (current == node)
      {
        if (previous == null)
        {
          bucket[index] = current.Next;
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
      T? node = buckets[rehashIndex]; // Copy over the current bucket
      buckets[rehashIndex] = null; // Clear old bucket

      // Move all nodes in this bucket to the new table
      while (node is not null)
      {
        T? next = node.Next; // Save next node before moving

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
      buckets = newBuckets;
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
    newBuckets = new T[buckets.Length * 2];
    newMask = newBuckets.Length - 1;
    rehashIndex = 0;
  }
}
