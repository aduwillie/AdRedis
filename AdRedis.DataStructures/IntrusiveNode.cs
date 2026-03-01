namespace AdRedis.DataStructures;

internal class IntrusiveNode : IIntrusiveHashNode<IntrusiveNode>
{
  public string Key { get; }
  public byte ValueType { get; } 
  public object? Value { get; }

  public IntrusiveNode? Next { get; set; }

  public virtual int Hash { get; }

  public IntrusiveNode(string key)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    this.Key = key;
    this.ValueType = 0x00; // Null value type
    Hash = key.GetHashCode() & 0x7fffffff; // Ensure non-negative hash
  }

  public IntrusiveNode(string key, int value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    this.Key = key;
    this.Value = value;
    this.ValueType = 0x01; // Integer value type

    Hash = key.GetHashCode() & 0x7fffffff; // Ensure non-negative hash
  }

  public IntrusiveNode(string key, string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    ArgumentException.ThrowIfNullOrWhiteSpace(value, nameof(value));

    this.Key = key;
    this.Value = value;
    this.ValueType = 0x02; // String value type

    Hash = key.GetHashCode() & 0x7fffffff; // Ensure non-negative hash
  }

  public IntrusiveNode(string key, bool value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(key));
    this.Key = key;
    this.Value = value;
    this.ValueType = 0x03; // Boolean value type

    Hash = key.GetHashCode() & 0x7fffffff; // Ensure non-negative hash
  }

  override public string ToString() => $"{Key}:{Value}";
}
