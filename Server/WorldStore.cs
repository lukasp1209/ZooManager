using System.Text.Json;
using ZooRummel;

namespace ZooRummel.Server;

public sealed class AccountState
{
    public string id = "", guildId = "", lastRequestId = "";
    public long revision;
    public int rewardWeek = -1;
    public GameState state = null!;
}
public sealed class WorldData
{
    public int version = 1;
    public AccountState[] accounts = Array.Empty<AccountState>();
    public MarketListing[] market = Array.Empty<MarketListing>();
    public GuildState[] guilds = Array.Empty<GuildState>();
}
public sealed class CommandRejected : Exception
{
    public int Status { get; }
    public CommandRejected(string message, int status = 400) : base(message) { Status = status; }
}

// shortcut: one locked JSON world for small private playtests; use a transactional database before scaling out.
public sealed class WorldStore : IDisposable
{
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true, PropertyNameCaseInsensitive = true };
    readonly object gate = new();
    readonly GameRules rules;
    readonly string path;
    readonly Func<double> clock;
    readonly FileStream lease;
    WorldData world = new();

    public WorldStore(GameRules rules, string path, Func<double>? clock = null)
    {
        rules.Validate(); this.rules = rules; this.path = path;
        this.clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        lease = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            Exception? failure = null;
            foreach (string candidate in new[] { path, path + ".backup" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    string json = File.ReadAllText(candidate);
                    using var document = JsonDocument.Parse(json);
                    if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("version", out _) || !document.RootElement.TryGetProperty("accounts", out _) ||
                        !document.RootElement.TryGetProperty("market", out _) || !document.RootElement.TryGetProperty("guilds", out _))
                        throw new InvalidDataException("Unvollständige Weltdatei.");
                    var loaded = JsonSerializer.Deserialize<WorldData>(json, Json) ?? throw new InvalidDataException();
                    Validate(loaded); world = loaded; return;
                }
                catch (Exception ex) when (ex is IOException or JsonException or ArgumentException or NullReferenceException)
                { failure = ex; }
            }
            if (failure != null) throw new InvalidDataException("Weltdatei und Sicherung sind beschädigt. Start abgebrochen.", failure);
        }
        catch { lease.Dispose(); throw; }
    }

    void Validate(WorldData data)
    {
        if (data.version != 1 || data.accounts == null || data.market == null || data.guilds == null ||
            data.accounts.Any(a => a == null || string.IsNullOrWhiteSpace(a.id) || a.state == null || a.revision < 0) ||
            data.accounts.Select(a => a.id).Distinct().Count() != data.accounts.Length ||
            data.market.Select(l => l.id).Distinct().Count() != data.market.Length ||
            data.guilds.Select(g => g.id).Distinct().Count() != data.guilds.Length)
            throw new InvalidDataException("Ungültige Serverwelt.");
        foreach (var a in data.accounts) _ = new ZooSimulation(rules, a.state.lastSeen, a.state);
        var catalog = new ZooSimulation(rules, clock());
        foreach (var listing in data.market)
            if (!data.accounts.Any(a => a.id == listing.seller) || !catalog.IsItem(listing.itemId) || listing.count < 1 || listing.price < 1)
                throw new InvalidDataException("Ungültiges Marktangebot.");
        foreach (var guild in data.guilds)
            if (guild.members == null || guild.members.Length > 30 || guild.members.Any(m => m.contribution < 0 || !data.accounts.Any(a => a.id == m.playerId && a.guildId == guild.id)) ||
                guild.members.Select(m => m.playerId).Distinct().Count() != guild.members.Length)
                throw new InvalidDataException("Ungültiger Verbund.");
        foreach (var a in data.accounts.Where(a => a.guildId.Length > 0))
            if (!data.guilds.Any(g => g.id == a.guildId && g.members.Any(m => m.playerId == a.id)))
                throw new InvalidDataException("Ungültige Verbundzugehörigkeit.");
    }

    WorldData Copy() => JsonSerializer.Deserialize<WorldData>(JsonSerializer.Serialize(world, Json), Json)!;
    void Commit(WorldData next)
    {
        SaveStore.SaveText(path, JsonSerializer.Serialize(next, Json));
        world = next;
    }
    AccountState Account(WorldData data, string player, double now)
    {
        var a = data.accounts.FirstOrDefault(a => a.id == player);
        if (a == null)
        {
            a = new AccountState { id = player, state = new ZooSimulation(rules, now).State };
            data.accounts = data.accounts.Append(a).ToArray();
        }
        return a;
    }
    static int Week(double now) => (int)((now + 259200) / 604800);
    static void Rollover(WorldData data, double now)
    {
        foreach (var guild in data.guilds.Where(g => g.week != Week(now)))
        { guild.week = Week(now); foreach (var member in guild.members) member.contribution = 0; }
    }
    CloudSnapshot Snapshot(WorldData data, AccountState account) => new()
    {
        playerId = account.id, revision = account.revision, state = account.state,
        guildId = account.guildId, rewardWeek = account.rewardWeek, market = data.market, guilds = data.guilds, contentVersion = rules.contentVersion
    };

    public CloudSnapshot Get(string player)
    {
        lock (gate)
        {
            double now = clock(); var next = Copy(); var a = Account(next, player, now);
            _ = new ZooSimulation(rules, now, a.state); a.revision++;
            Rollover(next, now); Commit(next); return Snapshot(next, a);
        }
    }

    public CloudSnapshot Execute(string player, GameCommand command)
    {
        lock (gate)
        {
            if (command == null || !Guid.TryParse(command.requestId, out _) || string.IsNullOrEmpty(command.action))
                throw new CommandRejected("Ungültiger Befehl.");
            double now = clock(); var next = Copy(); var a = Account(next, player, now);
            if (a.lastRequestId == command.requestId) return Snapshot(next, a);
            if (command.expectedRevision != a.revision) throw new CommandRejected("Spielstand wurde geändert. Bitte aktualisieren.", 409);
            var game = new ZooSimulation(rules, now, a.state); Rollover(next, now);
            bool success = command.action switch
            {
                "list" => List(next, a, game, command),
                "buy-listing" => Buy(next, a, game, command),
                "cancel-listing" => Cancel(next, a, game, command),
                "guild-create" => Join(next, a, game, command, true, now),
                "guild-join" => Join(next, a, game, command, false, now),
                "guild-leave" => Leave(next, a),
                "guild-donate" => Donate(next, a, game, command),
                "guild-claim" => Claim(next, a, game, now),
                _ => game.Execute(command, now)
            };
            if (!success) throw new CommandRejected("Aktion nicht möglich: Freischaltung, Timer, Platz und Ressourcen prüfen.");
            a.revision++; a.lastRequestId = command.requestId;
            Commit(next); return Snapshot(next, a);
        }
    }

    bool List(WorldData data, AccountState a, ZooSimulation game, GameCommand c)
    {
        if (game.Level < rules.progression.marketLevel || c.count < 1 || c.count > 1000 || c.price < 1 || c.price > 1000000 ||
            !game.IsItem(c.key) || data.market.Length >= 1000 || data.market.Count(l => l.seller == a.id) >= 10 ||
            a.state.coins < rules.progression.listingFee || !game.RemoveItem(c.key, c.count)) return false;
        a.state.coins -= rules.progression.listingFee;
        data.market = data.market.Append(new MarketListing { id = Guid.NewGuid().ToString("N"), seller = a.id, itemId = c.key, count = c.count, price = c.price }).ToArray();
        return true;
    }

    bool Buy(WorldData data, AccountState a, ZooSimulation game, GameCommand c)
    {
        var listing = data.market.FirstOrDefault(l => l.id == c.key);
        if (game.Level < rules.progression.marketLevel || listing == null || listing.seller == a.id ||
            a.state.coins < listing.price || !game.HasRoom(listing.count)) return false;
        var seller = data.accounts.First(s => s.id == listing.seller);
        if (seller.state.coins > int.MaxValue - listing.price) return false;
        a.state.coins -= listing.price; seller.state.coins += listing.price; seller.revision++;
        game.AddItem(listing.itemId, listing.count);
        data.market = data.market.Where(l => l.id != listing.id).ToArray(); return true;
    }

    static bool Cancel(WorldData data, AccountState a, ZooSimulation game, GameCommand c)
    {
        var listing = data.market.FirstOrDefault(l => l.id == c.key && l.seller == a.id);
        if (listing == null || !game.HasRoom(listing.count)) return false;
        game.AddItem(listing.itemId, listing.count); data.market = data.market.Where(l => l.id != listing.id).ToArray(); return true;
    }

    bool Join(WorldData data, AccountState a, ZooSimulation game, GameCommand c, bool create, double now)
    {
        if (game.Level < rules.progression.guildLevel || a.guildId.Length > 0) return false;
        GuildState? guild;
        if (create)
        {
            string name = (c.key ?? "").Trim();
            if (name.Length < 3 || name.Length > 32 || name.Any(char.IsControl) || data.guilds.Length >= 100 ||
                data.guilds.Any(g => string.Equals(g.name, name, StringComparison.OrdinalIgnoreCase))) return false;
            guild = new GuildState { id = Guid.NewGuid().ToString("N"), name = name, week = Week(now) };
            data.guilds = data.guilds.Append(guild).ToArray();
        }
        else guild = data.guilds.FirstOrDefault(g => g.id == c.key);
        if (guild == null || guild.members.Length >= 30) return false;
        guild.members = guild.members.Append(new GuildMember { playerId = a.id }).ToArray(); a.guildId = guild.id; return true;
    }

    static bool Leave(WorldData data, AccountState a)
    {
        var guild = data.guilds.FirstOrDefault(g => g.id == a.guildId);
        if (guild == null) return false;
        guild.members = guild.members.Where(m => m.playerId != a.id).ToArray(); a.guildId = "";
        data.guilds = data.guilds.Where(g => g.members.Length > 0).ToArray(); return true;
    }

    static bool Donate(WorldData data, AccountState a, ZooSimulation game, GameCommand c)
    {
        var guild = data.guilds.FirstOrDefault(g => g.id == a.guildId);
        var member = guild?.members.FirstOrDefault(m => m.playerId == a.id);
        if (member == null || c.count < 1 || c.count > 1000 || member.contribution > 1000000 - c.count || !game.RemoveItem("feed", c.count)) return false;
        member.contribution += c.count; return true;
    }

    bool Claim(WorldData data, AccountState a, ZooSimulation game, double now)
    {
        var guild = data.guilds.FirstOrDefault(g => g.id == a.guildId);
        if (guild == null || guild.members.Sum(m => m.contribution) < rules.progression.guildGoal ||
            guild.members.First(m => m.playerId == a.id).contribution == 0 || a.rewardWeek == Week(now) ||
            a.state.coins > int.MaxValue - rules.progression.guildCoins || a.state.conservation > int.MaxValue - rules.progression.guildConservation) return false;
        a.state.coins += rules.progression.guildCoins; a.state.conservation += rules.progression.guildConservation;
        a.rewardWeek = Week(now); return true;
    }
    public void Dispose() => lease.Dispose();
}
