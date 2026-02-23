namespace AdRedis.Server;

internal interface IExecutor
{
  string Execute(AstNode command);
}
