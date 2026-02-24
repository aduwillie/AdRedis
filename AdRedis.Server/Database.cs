using AdRedis.DataStructures;

namespace AdRedis.Server;

internal static class Database
{
  private static readonly ProgressiveHashTable<StringIntrusiveNode> data = new(4);

  public static string? Get(string key)
  {
    var hash = GetPositiveHash(key);
    var node = data.Find(hash, n => Predicate(n, key));
    return node?.Value;
  }

  public static int Set(string key, string value)
  {
    var node = new StringIntrusiveNode(key, value);
    data.Insert(node);
    return 1; // AdRedis returns 1 for successful set
  }

  private static int GetPositiveHash(string key)
    => key.GetHashCode() & 0x7FFFFFFF; // Ensure non-negative hash for indexing

  private static bool Predicate(StringIntrusiveNode? node, string key) 
    => node is not null && node.Key == key;
}
