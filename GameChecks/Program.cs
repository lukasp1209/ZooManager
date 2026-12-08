using System;
using System.IO;
using System.Text.Json;
using ZooRummel;

static partial class Program
{
    static int checks;
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        checks++;
        Console.WriteLine("PASS: " + name);
    }

    static void Main()
    {
        try { Run(); }
        catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
    }

    static void Run()
    {
        var rules = JsonSerializer.Deserialize<GameRules>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "rules.json")), Json);
        double start = 100000;
        var game = new ZooSimulation(rules, start);
        Check(game.State.habitats.Length == rules.species.Length && game.OwnedHabitats == 3 && game.State.feed == 6, "Drei Starttierarten und erweiterbarer Katalog");
        Check(game.Plant(start) && !game.Plant(start), "Ein Beet kann nur einmal bepflanzt werden");
        Check(!game.Harvest(start + 14) && game.Harvest(start + 15) && !game.Harvest(start + 15), "Ernte erst nach Timer, genau einmal");
        Check(game.State.feed == 12, "Ernte liefert konfiguriertes Futter");
        Check(game.Feed(0, start + 15) && !game.Feed(0, start + 15), "Kein doppeltes Füttern");
        Check(!game.Collect(0, start + 34), "Keine vorzeitige Belohnung");
        Check(game.Collect(0, start + 35) && !game.Collect(0, start + 35), "Produkt genau einmal einsammeln");
        Check(game.State.coins == 220 && game.State.xp == 10 && game.State.feed == 10, "Kosten und Belohnungen korrekt");
        game.State.feed = 0;
        Check(!game.Feed(1, start + 35) && game.State.feed == 0, "Futter wird nie negativ");
        Check(game.Plant(start + 35) && game.Harvest(start + 50), "Kostenloses Saatgut verhindert Sackgasse");

        var offline = new ZooSimulation(rules, start);
        offline.Feed(1, start);
        offline.Advance(start + 86400);
        Check(offline.State.visitors == 3600 && offline.State.cash == rules.maxCash, "Offline-Einnahmen auf acht Stunden und Kassenlimit begrenzt");
        Check(offline.Collect(1, start + 86400), "Produktion über Neustart und Offline-Zeit fertig");
        int visitors = offline.State.visitors;
        offline.Advance(start + 86400);
        offline.Advance(start - 100);
        Check(offline.State.visitors == visitors, "Keine doppelte Offline-Buchung und kein Uhr-Rücklauf");
        Check(offline.CollectCash(start + 86400) && !offline.CollectCash(start + 86400), "Kasse genau einmal leeren");

        var split = new ZooSimulation(rules, start);
        split.Advance(start + 3);
        split.Advance(start + 9);
        Check(split.State.visitors == 1 && split.State.visitorProgress == 1, "Besucherintervall bleibt über kleine Zeitschritte erhalten");
        var habitat = split.State.habitats[0];
        Check(ZooSimulation.IsSuitable(rules.species[0], habitat, 1), "Passendes Gehege akzeptiert");
        Check(!ZooSimulation.IsSuitable(rules.species[0], habitat, habitat.capacity + 1), "Kapazitätsgrenze eingehalten");
        habitat.climate = "Polar";
        Check(!ZooSimulation.IsSuitable(rules.species[0], habitat, 1), "Unpassendes Klima abgewiesen");
        habitat.climate = "Bauernhof";
        rules.species[0].needsWater = true;
        Check(!ZooSimulation.IsSuitable(rules.species[0], habitat, 1), "Wasserbedarf geprüft");
        rules.species[0].needsWater = false;
        habitat.area = 1;
        Check(!ZooSimulation.IsSuitable(rules.species[0], habitat, 1), "Flächenbedarf geprüft");

        string folder = Path.Combine(Path.GetTempPath(), "ZooRummel-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "save.json");
        try
        {
            GameState Read(string text)
            {
                try { return JsonSerializer.Deserialize<GameState>(text, Json); }
                catch (JsonException ex) { throw new ArgumentException("Ungültiges JSON", ex); }
            }
            void Validate(GameState state) { _ = new ZooSimulation(rules, start + 100, state); }
            SaveStore.Save(path, game.State, state => JsonSerializer.Serialize(state, Json));
            var loaded = SaveStore.Load(path, Read, Validate);
            Check(loaded.coins == game.State.coins && loaded.habitats[0].speciesId == "goat", "Spielstand-Roundtrip mit Tierzuordnung");
            SaveStore.Save(path, loaded, state => JsonSerializer.Serialize(state, Json));
            File.WriteAllText(path, "broken");
            Check(SaveStore.Load(path, Read, Validate).coins == game.State.coins, "Beschädigter Spielstand lädt Sicherung");
            File.WriteAllText(path + ".backup", "{}");
            bool rejected = false;
            try { SaveStore.Load(path, Read, Validate); }
            catch (InvalidDataException) { rejected = true; }
            Check(rejected && File.ReadAllText(path) == "broken", "Defekte Spielstände werden abgewiesen und nicht überschrieben");
        }
        finally { Directory.Delete(folder, true); }
        ProgressionChecks(rules, start);
        UxChecks(rules, start);
        CloudChecks(rules, start);
        HttpChecks().GetAwaiter().GetResult();
        Console.WriteLine($"{checks} Prüfungen erfolgreich.");
    }
}
