namespace AdRedis.DataStructures;

public interface IIntrusiveHashNode<T>
{
  string Key { get; }
  byte ValueType { get; }
  object? Value { get; }

  T? Next { get; set; }
  int Hash { get; }
}
