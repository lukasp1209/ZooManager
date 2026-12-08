using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Net;
using System.Threading.RateLimiting;
using ZooRummel;
using ZooRummel.Server;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 4096);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.IncludeFields = true);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("commands", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
string configured = Environment.GetEnvironmentVariable("ZOORUMMEL_PLAYERS") ?? "";
var credentials = configured.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(entry =>
{
    var pair = entry.Split(':', 2);
    if (pair.Length != 2 || pair[0].Length < 1 || pair[0].Length > 32 || !pair[0].All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || pair[1].Length < 32)
        throw new InvalidOperationException("ZOORUMMEL_PLAYERS: player-id:token (mindestens 32 Zeichen), getrennt durch Semikolon.");
    return (Id: pair[0], Hash: SHA256.HashData(Encoding.UTF8.GetBytes(pair[1])));
}).ToArray();
if (credentials.Length == 0 || credentials.Length > 100 || credentials.Select(c => c.Id).Distinct().Count() != credentials.Length ||
    credentials.Select(c => Convert.ToHexString(c.Hash)).Distinct().Count() != credentials.Length)
    throw new InvalidOperationException("Eindeutige Spieler und zufällige Tokens in ZOORUMMEL_PLAYERS konfigurieren.");
var rules = JsonSerializer.Deserialize<GameRules>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "rules.json")), WorldStore.Json)!;
var store = new WorldStore(rules, Environment.GetEnvironmentVariable("ZOORUMMEL_DATA") ?? Path.Combine(builder.Environment.ContentRootPath, "data", "world.json"));
builder.Services.AddSingleton(store);
var app = builder.Build();
app.Lifetime.ApplicationStopped.Register(store.Dispose);
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (!context.Request.IsHttps && (context.Connection.RemoteIpAddress == null || !IPAddress.IsLoopback(context.Connection.RemoteIpAddress)))
    { context.Response.StatusCode = 400; return; }
    string header = context.Request.Headers.Authorization.ToString();
    if (header.Length > 512 || !header.StartsWith("Bearer ", StringComparison.Ordinal)) { context.Response.StatusCode = 401; return; }
    byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(header.Substring(7)));
    var credential = credentials.FirstOrDefault(c => CryptographicOperations.FixedTimeEquals(c.Hash, hash));
    if (credential.Id == null) { context.Response.StatusCode = 401; return; }
    context.Items["player"] = credential.Id;
    try { await next(context); }
    catch (CommandRejected ex) { context.Response.StatusCode = ex.Status; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); }
    catch (IOException) { context.Response.StatusCode = 503; await context.Response.WriteAsJsonAsync(new { error = "Speichern fehlgeschlagen. Aktion wurde nicht übernommen." }); }
    catch (UnauthorizedAccessException) { context.Response.StatusCode = 503; await context.Response.WriteAsJsonAsync(new { error = "Kein Schreibzugriff. Aktion wurde nicht übernommen." }); }
});
app.MapGet("/api/state", (HttpContext context) => store.Get((string)context.Items["player"]!)).RequireRateLimiting("commands");
app.MapPost("/api/command", (HttpContext context, GameCommand command) => store.Execute((string)context.Items["player"]!, command)).RequireRateLimiting("commands");
app.Run();
