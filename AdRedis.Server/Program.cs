using AdRedis.Server;

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (sender, e) =>
{
  Console.WriteLine("Shutting down server...");
  cts.Cancel();
  e.Cancel = true;
};


int port = 5001;
//var server = new Server(port);
//await server.StartAsync(cts.Token);

var server = new EventLoopServer(System.Net.IPAddress.Loopback, port);
server.Start();
