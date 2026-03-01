using AdRedis.DataStructures;
using AdRedis.DataStructures.Aof;

namespace AdRedis.Server;

internal static class Database
{
  private static readonly ProgressiveHashTable data = new(4);

  public static string? Get(string key)
  {
    var hash = GetPositiveHash(key);
    var node = data.Find(hash, n => Predicate(n, key));
    if (node?.ValueType is not AofDefaults.StringValueType)
      return null; // Key exists but is not a string, return null as per Redis behavior

    return node?.Value as string;
  }

  public static int Set(string key, string value)
  {
    var node = new IntrusiveNode(key, value);
    data.Insert(node);
    return 1; // AdRedis returns 1 for successful set
  }

  private static int GetPositiveHash(string key)
    => key.GetHashCode() & 0x7FFFFFFF; // Ensure non-negative hash for indexing

  private static bool Predicate(IntrusiveNode? node, string key) 
    => node is not null && node.Key == key;
}
