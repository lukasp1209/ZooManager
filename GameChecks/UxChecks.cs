using System;
using System.Linq;
using System.Text.Json;
using ZooRummel;

static partial class Program
{
    static void UxChecks(GameRules rules, double start)
    {
        var game = new ZooSimulation(rules, start);
        string before = JsonSerializer.Serialize(game.State, Json);
        Check(game.CommandHint(new GameCommand { action = "plant" }) == "" && game.CommandHint(new GameCommand { action = "feed", index = 0 }) == "", "Verfügbare Startaktionen werden freigegeben");
        Check(game.CommandHint(new GameCommand { action = "buy", index = 3 }).Contains("Level 3"), "Gesperrte Tierart nennt konkretes Freischaltlevel");
        Check(game.CommandHint(new GameCommand { action = "collect", index = 0 }).Contains("füttern"), "Produktaktion erklärt den nächsten nötigen Schritt");
        Check(game.CommandHint(new GameCommand { action = "cash" }).Contains("leer"), "Leere Kasse erklärt ausbleibende Aktion");
        Check(game.CommandHint(new GameCommand { action = "produce", key = "mix" }).Contains("Futterküche"), "Produktionshinweis benennt fehlendes Gebäude");
        Check(JsonSerializer.Serialize(game.State, Json) == before, "Aktionshinweise verändern weder Zeit noch Spielstand");
        game.State.feed = 0;
        Check(game.CommandHint(new GameCommand { action = "feed", index = 0 }).Contains("2 × Futter"), "Fütterung nennt die exakt fehlende Futtermenge");
        game.Plant(start);
        Check(game.CommandHint(new GameCommand { action = "harvest" }).Contains("15 Sekunden"), "Timerhinweis nennt Restzeit");
        game.State.feed = game.StorageCapacity; game.Advance(start + 15);
        Check(game.CommandHint(new GameCommand { action = "harvest" }).Contains("6 Lagerplätze"), "Volles Lager nennt nötigen Platz und Ausweg");
        game.State.feed = 6; game.State.xp = 1000; game.State.coins = 0;
        Check(game.CommandHint(new GameCommand { action = "build", key = "kitchen" }).Contains("100 Taler"), "Kaufhinweis nennt fehlenden Betrag");
        game.State.coins = 10000; game.Build("kitchen"); game.Produce("mix", start + 15);
        Check(game.CommandHint(new GameCommand { action = "produce", key = "mix" }).Contains("Warteschlange voll"), "Warteschlange erklärt Abholen oder Ausbau");
        game.Daily(start + 15);
        Check(game.CommandHint(new GameCommand { action = "daily" }).Contains("Heute bereits"), "Tagesbelohnung zeigt erledigten Zustand");
        Check(game.CommandHint(new GameCommand { action = "care", index = 0 }).Contains("zufrieden"), "Unnötige Pflege ist als solche erkennbar");
        Check(game.CommandHint(new GameCommand { action = "breed", index = 0 }).Contains("Tierklinik"), "Zuchthinweis führt zur fehlenden Infrastruktur");
        var commands = new[]
        {
            new GameCommand { action = "plant" }, new GameCommand { action = "harvest" }, new GameCommand { action = "feed", index = 0 },
            new GameCommand { action = "collect", index = 0 }, new GameCommand { action = "cash" }, new GameCommand { action = "buy", index = 3 },
            new GameCommand { action = "build", key = "kitchen" }, new GameCommand { action = "produce", key = "mix" },
            new GameCommand { action = "care", index = 0 }, new GameCommand { action = "daily" }, new GameCommand { action = "job", index = 0 },
            new GameCommand { action = "storage" }, new GameCommand { action = "land" }, new GameCommand { action = "train", index = 0 }
        };
        Check(commands.All(c =>
        {
            var copy = new ZooSimulation(rules, game.State.lastSeen, Clone(game.State));
            return string.IsNullOrEmpty(copy.CommandHint(c)) == copy.Execute(c, copy.State.lastSeen);
        }), "Hinweise stimmen für typische verfügbare und gesperrte Aktionen mit der Ausführung überein");
    }
}
