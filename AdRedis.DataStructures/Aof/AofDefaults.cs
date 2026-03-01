namespace AdRedis.DataStructures.Aof;

internal class AofDefaults
{
  internal const byte SetCommandOpcode = 0x01;
  internal const byte DelCommandOpcode = 0x02;

  internal const byte NullValueType = 0x00;
  internal const byte IntValueType = 0x01;
  internal const byte StringValueType = 0x02;
  internal const byte BoolValueType = 0x03;
}
