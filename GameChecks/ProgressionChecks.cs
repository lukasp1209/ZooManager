using System;
using System.Linq;
using System.Text.Json;
using ZooRummel;

static partial class Program
{
    static GameState Clone(GameState state) => JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(state, Json), Json);

    static void ProgressionChecks(GameRules rules, double start)
    {
        var game = new ZooSimulation(rules, start);
        Check(rules.species.Count(s => s.unlockLevel <= 20) == 12 && rules.events.Count(e => e.month == 0) == 25, "Zwölf MVP-Tierarten und 25 reguläre Events");
        Check(!game.BuyAnimal(3, start) && !game.Build("kitchen"), "Tiere und Gebäude durch Level gesperrt");
        game.State.xp = 100; game.State.coins = 10000;
        Check(game.BuyAnimal(3, start) && game.State.habitats[3].animals == 1, "Freigeschaltete Tierart kaufen");
        Check(game.BuyAnimal(4, start) == false, "Nächste Levelgrenze bleibt gesperrt");
        Check(game.Build("kitchen") && game.Produce("mix", start) && !game.Produce("mix", start), "Produktionsplätze begrenzen Warteschlange");
        Check(!game.ClaimJob(0, start + 19) && game.ClaimJob(0, start + 20) && !game.ClaimJob(0, start + 20), "Produktion zeitgesteuert und ohne Doppelbelohnung");
        Check(game.Amount("mix") == 1 && game.State.feed == 4, "Produktion verbucht Ein- und Ausgang");
        Check(game.Build("kitchen") && game.Produce("mix", start + 20) && game.Produce("mix", start + 20), "Ausbau fügt Produktionsslot hinzu");
        Check(game.State.jobs[1].readyAt > game.State.jobs[0].readyAt, "Warteschlange produziert seriell");
        Check(!game.Produce("missing", start + 20), "Unbekanntes Rezept abgewiesen");
        game.AddItem("rabbit", 2);
        Check(game.Deliver("class", start + 20) && !game.Deliver("class", start + 20) && game.Amount("rabbit") == 0, "Auftrag verbraucht Waren genau einmal");
        game.AddItem("rabbit", 2);
        Check(!game.Deliver("class", start + 79) && game.Deliver("class", start + 80), "Auftrag-Cooldown wird eingehalten");
        game.State.feed = game.StorageCapacity - game.State.stock.Sum(s => s.count);
        game.Plant(start + 80);
        Check(!game.Harvest(start + 100), "Volles Lager blockiert Ernte ohne Verlust des Timers");
        Check(game.UpgradeStorage() && game.Harvest(start + 100), "Lagerausbau hebt Blockade auf");
        Check(game.Sell("mix", 1) && !game.Sell("mix", -1), "Warenverkauf und negative Mengen");

        var breed = new ZooSimulation(rules, start); breed.State.coins = 10000; breed.State.xp = 700;
        Check(breed.Build("clinic") && breed.Build("breeding") && breed.BuyAnimal(0, start), "Zuchtgebäude und Elternpaar aufbauen");
        Check(breed.Breed(0, start) && !breed.Breed(0, start + 119), "Zucht benötigt Zeit");
        Check(!breed.BuyAnimal(0, start + 119), "Laufende Zucht reserviert den letzten Gehegeplatz");
        Check(breed.Breed(0, start + 120) && breed.State.habitats[0].animals == 3 && breed.State.conservation == rules.progression.breedingConservation, "Geburt verleiht Artenschutzpunkte");
        Check(!breed.Breed(0, start + 120) && breed.UpgradeHabitat(0) && breed.Breed(0, start + 120), "Zucht respektiert Gehegekapazität");
        breed.State.habitats[0].mood = 10;
        Check(breed.Care(0, false) && breed.State.habitats[0].mood > 10, "Reinigung verbessert Tierlaune");
        Check(!breed.Treat(0), "Tierarzt benötigt Medizin");
        breed.AddItem("medicine", 1);
        Check(breed.Treat(0) && breed.State.habitats[0].mood == 100 && breed.Amount("medicine") == 0, "Medizinverbrauch heilt Tierlaune");
        for (int i = 0; i < 4; i++) breed.Train(0);
        Check(breed.AnimalLevel(0) == 2, "Training steigert Tierartstufe");
        breed.State.gems = 1; breed.Feed(1, start + 120);
        Check(breed.SpeedUp(1, start + 120) && breed.State.gems == 0 && !breed.SpeedUp(1, start + 120), "Edelsteinbeschleunigung kostet genau einen Stein");
        var locked = new ZooSimulation(rules, start); locked.State.xp = 5000; locked.State.coins = 100000;
        Check(locked.Level == 100 && !locked.BuyAnimal(22, start), "Leveldeckel und Artenschutzkosten für seltene Arten");
        locked.State.conservation = 20;
        Check(locked.BuyAnimal(22, start) && locked.State.conservation == 0, "Seltene Tierart über Artenschutz freischalten");
        locked.AddItem("medicine", 3);
        Check(!locked.Deliver("protection", start) && locked.Build("conservation") && locked.Deliver("protection", start), "Artenschutz-Auftrag erfordert das Artenschutz-Zentrum");
        Check(locked.Build("school"), "Zooschule bauen"); locked.Advance(start + 8);
        Check(locked.State.cash == rules.ticketPrice + 1, "Zooschule erhöht Besuchereinnahmen");

        var staff = new ZooSimulation(rules, start); staff.State.xp = 500; staff.State.coins = 10000;
        Check(staff.Hire("gardener", -1, start) && staff.Hire("keeper", 0, start), "Personal mit Aufgaben einstellen");
        var stepped = new ZooSimulation(rules, start, Clone(staff.State));
        staff.Advance(start + 600);
        for (int i = 1; i <= 600; i++) stepped.Advance(start + i);
        Check(JsonSerializer.Serialize(staff.State, Json) == JsonSerializer.Serialize(stepped.State, Json), "Personal und Einnahmen unabhängig von Frame-Schritten");
        Check(staff.Amount("goat") > 0 && staff.State.coins >= 0 && staff.State.cash >= 0, "Automatischer Kreislauf und begrenzte Löhne");
        var old = new ZooSimulation(rules, start).State; old.version = 1; old.habitats = old.habitats.Take(3).ToArray();
        var migrated = new ZooSimulation(rules, start, old);
        Check(migrated.State.version == 2 && migrated.State.habitats.Length == rules.species.Length && migrated.OwnedHabitats == 3, "Phase-1-Spielstand ohne Tierverlust migriert");
        var events = new ZooSimulation(rules, start); events.State.xp = 1000; events.State.coins = 0;
        Check(events.ActiveEvents(start).Length == 3, "Drei wechselnde tägliche Ereignisse");
        var active = events.ActiveEvents(start)[0];
        Check(events.ResolveEvent(active.id, start) && !events.ResolveEvent(active.id, start), "Ereignisbelohnung nur einmal täglich");
        Check(events.Daily(start) && !events.Daily(start) && events.Daily(start + 86400), "Tageszuschuss über Tageswechsel");
        double december = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        Check(events.ActiveEvents(december).Any(e => e.month == 12) && !events.ActiveEvents(start).Any(e => e.month == 12), "Saisonkalender aktiviert Winterfest nur im Dezember");
        var reload = new ZooSimulation(rules, staff.State.lastSeen, Clone(staff.State));
        Check(reload.State.staff.Length == 2 && reload.Amount("goat") == staff.Amount("goat"), "Ausbau-Spielstand mit Personal und Lager lädt");
        Check(!game.Execute(new GameCommand { action = "feed", index = -1 }, start + 100), "Ungültiger Befehlsindex wird abgewiesen");
        var futureRules = JsonSerializer.Deserialize<GameRules>(JsonSerializer.Serialize(rules, Json), Json);
        futureRules.species = futureRules.species.Concat(new[] { new SpeciesDefinition
        { id = "future", name = "Neue Tierart", product = "Neues Foto", climate = "Bauernhof", feedCost = 1, reward = 10, xp = 5, capacity = 3, productionSeconds = 10, areaPerAnimal = 2, unlockLevel = 100 }
        }).ToArray();
        var expanded = new ZooSimulation(futureRules, staff.State.lastSeen, Clone(staff.State));
        Check(expanded.State.habitats.Length == 26 && expanded.Amount("goat") == staff.Amount("goat") && expanded.State.staff[1].speciesIndex == 0, "Katalog-Erweiterung erhält Waren und Personalzuordnung");
        var cohort = new ZooSimulation(rules, start); cohort.State.coins = 10000;
        cohort.Feed(0, start); cohort.BuyAnimal(0, start);
        Check(cohort.Collect(0, start + 20) && cohort.Amount("goat") == 1, "Später gekaufte Tiere verdoppeln laufende Produktion nicht");
        Check(cohort.Feed(0, start + 20) && cohort.State.feed == 0, "Futterkosten gelten pro Tier");
    }
}
