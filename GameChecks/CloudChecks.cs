using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ZooRummel;
using ZooRummel.Server;

static partial class Program
{
    static void CloudChecks(GameRules rules, double start)
    {
        string folder = Path.Combine(Path.GetTempPath(), "ZooRummel-cloud-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder); string path = Path.Combine(folder, "world.json"); double time = start;
        var seeded = new WorldData();
        foreach (string id in new[] { "alice", "bob", "carol" })
        {
            var state = new ZooSimulation(rules, time).State; state.xp = 2000; state.coins = 10000; state.feed = 60;
            seeded.accounts = seeded.accounts.Append(new AccountState { id = id, state = state }).ToArray();
        }
        File.WriteAllText(path, JsonSerializer.Serialize(seeded, WorldStore.Json));
        try
        {
            using (var store = new WorldStore(rules, path, () => time))
            {
                CloudSnapshot Send(string player, string action, string key = "", int count = 0, int price = 0)
                {
                    var state = store.Get(player);
                    return store.Execute(player, new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = state.revision, action = action, key = key, count = count, price = price });
                }
                bool Reject(string player, GameCommand c)
                {
                    try { store.Execute(player, c); return false; }
                    catch (CommandRejected) { return true; }
                }
                var alice = store.Get("alice");
                var command = new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = alice.revision, action = "list", key = "feed", count = 3, price = 30 };
                alice = store.Execute("alice", command);
                string listing = alice.market[0].id;
                Check(alice.state.feed == 57 && alice.state.coins == 9998, "Handelsangebot reserviert Waren und bucht Gebühr");
                var repeated = store.Execute("alice", command);
                Check(repeated.market.Length == 1 && repeated.state.coins == alice.state.coins, "Wiederholte Anfrage wird nicht doppelt gebucht");
                Check(Reject("alice", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = 0, action = "cash" }), "Veraltete Cloud-Revision wird zurückgewiesen");
                var full = store.Get("carol");
                Check(Reject("carol", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = full.revision, action = "buy-listing", key = listing }) && store.Get("alice").market.Length == 1, "Volles Käuferlager lässt Angebot und Waren bestehen");
                var bob = Send("bob", "sell", "feed", 3);
                bob = Send("bob", "buy-listing", listing);
                Check(bob.state.feed == 60 && bob.market.Length == 0 && bob.state.coins == 9973, "Handel überträgt Ware und Gesamtpreis");
                Check(store.Get("alice").state.coins == 10028, "Verkäufer bekommt Erlös");
                var state = store.Get("carol");
                Check(Reject("carol", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = state.revision, action = "buy-listing", key = listing }), "Verkauftes Angebot nicht erneut kaufbar");
                alice = Send("alice", "list", "feed", 1, 10); listing = alice.market[0].id;
                Check(Send("alice", "cancel-listing", listing).state.feed == 57, "Storno gibt reservierte Ware zurück");
                alice = Send("alice", "guild-create", "Tierfreunde"); string guild = alice.guildId;
                bob = Send("bob", "guild-join", guild);
                Check(bob.guilds[0].members.Length == 2, "Zoo-Verbund mit zwei Spielern");
                alice = Send("alice", "guild-donate", count: 25); bob = Send("bob", "guild-donate", count: 25);
                Check(bob.guilds[0].members.Sum(m => m.contribution) == 50 && bob.state.feed == 35, "Gemeinsames Wochenziel verbraucht echte Vorräte");
                alice = Send("alice", "guild-claim"); int rewarded = alice.state.coins;
                state = store.Get("alice");
                Check(Reject("alice", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = state.revision, action = "guild-claim" }), "Wochenbelohnung nicht doppelt abrufbar");
                Send("alice", "guild-leave"); Send("alice", "guild-join", guild); Send("alice", "guild-donate", count: 1);
                state = store.Get("alice");
                Check(Reject("alice", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = state.revision, action = "guild-claim" }) && state.state.coins == rewarded, "Verbundwechsel umgeht Belohnungssperre nicht");
                time += 604800;
                Check(store.Get("bob").guilds[0].members.All(m => m.contribution == 0), "Neue Woche setzt Beiträge zurück");
                Send("bob", "list", "feed", 1, 20);
                listing = store.Get("bob").market[0].id;
                Send("alice", "sell", "feed", 1); Send("carol", "sell", "feed", 1);
                var buyers = new[] { "alice", "carol" }.Select(player =>
                {
                    var current = store.Get(player);
                    return (player, cmd: new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = current.revision, action = "buy-listing", key = listing });
                }).ToArray();
                int winners = 0;
                Parallel.ForEach(buyers, buyer => { try { store.Execute(buyer.player, buyer.cmd); System.Threading.Interlocked.Increment(ref winners); } catch (CommandRejected) { } });
                Check(winners == 1, "Gleichzeitige Käufe haben genau einen Gewinner");
                var before = store.Get("alice");
                Directory.CreateDirectory(path + ".tmp");
                bool writeFailed = false;
                try { store.Execute("alice", new GameCommand { requestId = Guid.NewGuid().ToString(), expectedRevision = before.revision, action = "sell", key = "feed", count = 1 }); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { writeFailed = true; }
                finally { Directory.Delete(path + ".tmp"); }
                var after = store.Get("alice");
                Check(writeFailed && after.state.feed == before.state.feed && after.state.coins == before.state.coins, "Fehlgeschlagener Dateischreibzugriff bucht keine Transaktion");
            }
            using (var reloaded = new WorldStore(rules, path, () => time))
                Check(reloaded.Get("alice").guildId.Length > 0, "Cloudwelt über Dienst-Neustart erhalten");
            File.WriteAllText(path, "broken");
            using (var backup = new WorldStore(rules, path, () => time))
                Check(backup.Get("bob").guildId.Length > 0, "Server lädt Sicherung bei beschädigter Hauptdatei");
            File.WriteAllText(path, "{}"); File.WriteAllText(path + ".backup", "{}");
            bool invalid = false;
            try { using var broken = new WorldStore(rules, path, () => time); }
            catch (InvalidDataException) { invalid = true; }
            Check(invalid && File.ReadAllText(path) == "{}", "Unvollständige Cloudwelt startet nicht als leerer Ersatz");
        }
        finally { Directory.Delete(folder, true); }
    }
}
