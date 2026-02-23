namespace AdRedis.Server;

internal static class Database
{
  private static readonly Dictionary<string, string> data = new();

  public static string? Get(string key)
  {
    return data.TryGetValue(key, out var value) ? value : null;
  }

  public static int Set(string key, string value)
  {
    data[key] = value;
    return 1; // AdRedis returns 1 for successful set
  }
}
