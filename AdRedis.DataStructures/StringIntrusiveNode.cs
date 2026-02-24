namespace AdRedis.DataStructures;

internal class StringIntrusiveNode : IIntrusiveHashNode<StringIntrusiveNode>
{
  public string Key { get; }
  public string Value { get; }

  public StringIntrusiveNode? Next { get; set; }

  public virtual int Hash { get; }

  public StringIntrusiveNode(string key, string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(value));

    this.Key = key;
    this.Value = value;

    Hash = key.GetHashCode() & 0x7fffffff; // Ensure non-negative hash
  }

  override public string ToString() => $"{Key}:{Value}";
}
