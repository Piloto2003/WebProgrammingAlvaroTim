using MyHotels.Shared.Services;

var root = new DirectoryInfo(Environment.CurrentDirectory);
while (root != null && !File.Exists(Path.Combine(root.FullName, "MyHotels.sln"))) root = root.Parent;
if (root == null)
{
    Console.Error.WriteLine("Run from the MyHotels.sln folder.");
    return 2;
}
var output = Path.Combine(root.FullName, ".vs", "MyHotels");
var settings = Path.Combine(output, "tunnel.txt");
if (args is ["--reset"])
{
    // Removing the only resource can leave an old URL in incremental builds.
    Directory.CreateDirectory(output);
    File.WriteAllText(settings, "local");
    Console.WriteLine("Debug tunnel removed. Rebuild Web and MAUI.");
    return 0;
}
bool local = args is ["--local"];
Uri address = new("https://localhost:7215/");
if (!local)
{
    Console.WriteLine("Paste only the HTTPS URL of your own MyHotels.API Dev Tunnel.");
    var raw = args.Length == 1 ? args[0] : Console.ReadLine();
    if (raw is null || !TunnelChecks.TryRoot(raw, out address))
    {
        Console.Error.WriteLine("Use https://...devtunnels.ms/ without a token or query string.");
        Console.Error.WriteLine("For localhost:7215 run dotnet run --project Documentation/TunnelQA -- --local");
        return 2;
    }
}
Console.WriteLine($"Testing {address.Host} anonymously. No bookings will be created.");
using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
{
    BaseAddress = address, Timeout = TimeSpan.FromSeconds(20)
};
var checks = await TunnelChecks.Run(client);
var log = checks.Select(check => $"{(check.Passed ? "PASS" : "FAIL")}  GET /{check.Name}  {check.Detail}").ToList();
foreach (var entry in log) Console.WriteLine(entry);
Directory.CreateDirectory(output);
var summary = Path.Combine(output, "tunnel-results.txt");
File.WriteAllLines(summary, new[] { $"MyHotels | Console | {DateTimeOffset.UtcNow:u}", local ? "Direct localhost test" : "Dev Tunnel test", "Anonymous API checks only. Web and device checks are separate." }.Concat(log));
Console.WriteLine($"Results saved in {summary}");
if (checks.Count != 8 || checks.Any(check => !check.Passed))
{
    Console.Error.WriteLine("No configuration changed. Check the API, seeded catalog or Day 5 endpoints.");
    return 1;
}
if (local)
{
    Console.WriteLine("8/8 passed locally. No tunnel was tested or configured.");
    return 0;
}
File.WriteAllText(settings, address.AbsoluteUri);
Console.WriteLine("8/8 passed. Debug URL saved. Rebuild both hosts. Keep the API running.");
return 0;
