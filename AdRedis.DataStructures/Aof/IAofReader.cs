namespace AdRedis.DataStructures.Aof;

internal interface IAofReader
{
  void ReplayInto(IHashTable<IntrusiveNode> hashTable);
}
