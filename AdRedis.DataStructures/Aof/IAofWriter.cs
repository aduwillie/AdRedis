namespace AdRedis.DataStructures.Aof;

internal interface IAofWriter
{
  void AppendSetCommand(string key, object? value);
  void AppendDelCommand(string key);
}
