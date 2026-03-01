using AdRedis.DataStructures.Aof;

namespace AdRedis.DataStructures;

internal class FixedSizeHashTable : IHashTable<IntrusiveNode> 
{
  private readonly IntrusiveNode[] buckets;
  private readonly int mask;

  private const string AofFilePath = "data.aof";
  private readonly IAofWriter aofWriter;
  private readonly IAofReader aofReader;

  public FixedSizeHashTable(int capacityPowerOfTwo, IAofWriter writer)
  {
    if (capacityPowerOfTwo <= 0 || (capacityPowerOfTwo & (capacityPowerOfTwo - 1)) != 0)
    {
      throw new ArgumentException("Capacity must be a power of two.", nameof(capacityPowerOfTwo));
    }
    aofWriter = writer;

    buckets = new IntrusiveNode[capacityPowerOfTwo];
    mask = capacityPowerOfTwo - 1;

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

  private int IndexForHash(int hash) => hash & mask;

  public void Insert(IntrusiveNode node)
  {
    int index = IndexForHash(node.Hash);
    node.Next = buckets[index];
    buckets[index] = node;
    aofWriter.AppendSetCommand(node.Key, node.Value);
  }

  public bool Remove(IntrusiveNode node)
  {
    int index = IndexForHash(node.Hash);
    
    IntrusiveNode? current = buckets[index];
    IntrusiveNode? previous = null;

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

        aofWriter.AppendDelCommand(node.Key);
        return true;
      }
      previous = current;
      current = current.Next;
    }
    return false;
  }

  public IntrusiveNode? Find(int hash, Predicate<IntrusiveNode> match)
  {
    int index = IndexForHash(hash);
    IntrusiveNode? current = buckets[index];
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

  public IEnumerable<IntrusiveNode> EnumerateAll()
  {
    var idx = 0;
    while (idx < buckets.Length)
    {
      var current = buckets[idx];
      while (current != null)
      {
        yield return current;
        current = current.Next;
      }
      idx++;
    }
  }
}