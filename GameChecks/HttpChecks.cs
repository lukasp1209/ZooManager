using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ZooRummel;

static partial class Program
{
    static async Task HttpChecks()
    {
        string folder = Path.Combine(Path.GetTempPath(), "ZooRummel-http-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var reservation = new TcpListener(IPAddress.Loopback, 0); reservation.Start();
        int port = ((IPEndPoint)reservation.LocalEndpoint).Port; reservation.Stop();
        string aliceToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        string bobToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = folder };
        info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Server.dll"));
        info.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:" + port;
        info.Environment["ZOORUMMEL_PLAYERS"] = "alice:" + aliceToken + ";bob:" + bobToken;
        info.Environment["ZOORUMMEL_DATA"] = Path.Combine(folder, "world.json");
        using var server = Process.Start(info) ?? throw new Exception("Testserver startet nicht.");
        Task<string> output = server.StandardOutput.ReadToEndAsync(); Task<string> error = server.StandardError.ReadToEndAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:" + port), Timeout = TimeSpan.FromSeconds(5) };
            bool ready = false;
            for (int attempt = 0; attempt < 50; attempt++)
            {
                if (server.HasExited) throw new Exception("Testserver vorzeitig beendet: " + await error);
                try { using var response = await client.GetAsync("/api/state"); ready = true; break; }
                catch (HttpRequestException) { await Task.Delay(100); }
            }
            Check(ready, "HTTP-Dienst startet mit eigener Testwelt");
            using (var response = await client.GetAsync("/api/state")) Check(response.StatusCode == HttpStatusCode.Unauthorized, "HTTP ohne Token verweigert");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
            using (var response = await client.GetAsync("/api/state")) Check(response.StatusCode == HttpStatusCode.Unauthorized, "HTTP mit falschem Token verweigert");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", aliceToken);
            var state = JsonSerializer.Deserialize<CloudSnapshot>(await client.GetStringAsync("/api/state"), Json);
            Check(state.playerId == "alice" && state.state.habitats.Length == 25, "HTTP lädt nur das authentifizierte Spielerkonto");
            var command = new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = state.revision, action = "plant" };
            async Task<HttpResponseMessage> Post(GameCommand c) => await client.PostAsync("/api/command", new StringContent(JsonSerializer.Serialize(c, Json), Encoding.UTF8, "application/json"));
            using (var response = await Post(command)) Check(response.IsSuccessStatusCode, "HTTP führt gültige Aktion aus");
            using (var response = await Post(command)) Check(response.IsSuccessStatusCode, "HTTP wiederholte Request-ID sicher");
            command.requestId = Guid.NewGuid().ToString(); command.action = "cash";
            using (var response = await Post(command)) Check(response.StatusCode == HttpStatusCode.Conflict, "HTTP meldet Revisionskonflikt mit 409");
            state = JsonSerializer.Deserialize<CloudSnapshot>(await client.GetStringAsync("/api/state"), Json);
            command.expectedRevision = state.revision; command.action = "sell"; command.key = "feed"; command.count = -5;
            using (var response = await Post(command)) Check(response.StatusCode == HttpStatusCode.BadRequest, "HTTP lehnt negative Handelsmenge ab");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobToken);
            state = JsonSerializer.Deserialize<CloudSnapshot>(await client.GetStringAsync("/api/state"), Json);
            Check(state.playerId == "bob" && state.state.cropReadyAt == 0, "Zweites Konto bleibt von fremden Aktionen getrennt");
        }
        finally
        {
            if (!server.HasExited) server.Kill(true);
            await server.WaitForExitAsync(); await output; await error;
            Directory.Delete(folder, true);
        }
    }
}
