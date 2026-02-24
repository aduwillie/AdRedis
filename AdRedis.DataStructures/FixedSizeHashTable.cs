namespace AdRedis.DataStructures;

internal class FixedSizeHashTable<T> where T : class, IIntrusiveHashNode<T>
{
  private readonly T[] buckets;
  private readonly int mask;

  public FixedSizeHashTable(int capacityPowerOfTwo)
  {
    if (capacityPowerOfTwo <= 0 || (capacityPowerOfTwo & (capacityPowerOfTwo - 1)) != 0)
    {
      throw new ArgumentException("Capacity must be a power of two.", nameof(capacityPowerOfTwo));
    }

    buckets = new T[capacityPowerOfTwo];
    mask = capacityPowerOfTwo - 1;
  }

  private int IndexForHash(int hash) => hash & mask;

  public void Insert(T node)
  {
    int index = IndexForHash(node.Hash);
    node.Next = buckets[index];
    buckets[index] = node;
  }

  public bool Remove(T node)
  {
    int index = IndexForHash(node.Hash);
    
    T? current = buckets[index];
    T? previous = null;

    while (current != null)
    {
      if (current == node)
      {
        if (previous == null)
        {
          buckets[index] = current.Next!;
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

  public T? Find(int hash, Predicate<T> match)
  {
    int index = IndexForHash(hash);
    T? current = buckets[index];
    while (current != null)
    {
      if (match(current))
      {
        return current;
      }
      current = current.Next;
    }
    return null;
  }
}