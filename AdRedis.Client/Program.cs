using AdRedis.Client;
using System.Net;

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (sender, e) =>
{
  Console.WriteLine("Shutting down client...");
  cts.Cancel();
  e.Cancel = true;
};


var ipAddress = IPAddress.Loopback;
var port = 5001;

var client = new Client(ipAddress, port);

await Task.Delay(2000);

await client.ConnectAsync(cts.Token);

while (!cts.Token.IsCancellationRequested)
{
  Console.Write("Enter message to send (or 'exit' to quit): ");
  var input = Console.ReadLine();
  if (input == null || input.Trim().ToLower() == "exit")
  {
    break;
  }
  try
  {
    var messages = input.Split(';').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToArray();
    await foreach (var response in client.SendAsync(cts.Token, messages))
    {
      Console.WriteLine("Received from server: {0}", response);
    }
  }
  catch (Exception ex)
  {
    Console.WriteLine("Error: {0}", ex.Message);
    break;
  }
}