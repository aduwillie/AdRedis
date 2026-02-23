namespace AdRedis.Server;

internal class Executor : IExecutor
{
  public string Execute(AstNode command)
    => command switch
    {
      SetCommandNode setCommand => ExecuteSet(setCommand),
      GetCommandNode getCommand => ExecuteGet(getCommand),
      _ => throw new InvalidOperationException("Unknown command type.")
    };

  private string ExecuteSet(SetCommandNode command)
  {
    Database.Set(command.Key, command.Value);
    return "1";
  }

  private string ExecuteGet(GetCommandNode command)
  {
    string? value = Database.Get(command.Key);
    return value ?? "(nil)";
  }
}
