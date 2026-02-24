namespace AdRedis.DataStructures;

public interface IIntrusiveHashNode<T>
{
  T? Next { get; set; }
  int Hash { get; }
}
