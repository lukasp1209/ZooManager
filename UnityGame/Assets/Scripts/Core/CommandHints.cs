using System;
using System.Linq;

namespace ZooRummel
{
    public sealed partial class ZooSimulation
    {
        // Read-only UI advice; execution still checks the authoritative state, including server time.
        public string CommandHint(GameCommand c)
        {
            if (c == null) return "Keine Aktion ausgewählt.";
            var p = Rules.progression;
            bool animalAction = new[] { "feed", "collect", "buy", "habitat", "care", "train", "treat", "breed", "speed" }.Contains(c.action);
            if (animalAction && !ValidIndex(c.index)) return "Bitte ein Gehege auswählen.";
            var h = animalAction ? State.habitats[c.index] : null;
            var s = animalAction ? Species(c.index) : null;
            if (animalAction && c.action != "buy" && h.animals == 0) return "Zuerst ein Tier für dieses Gehege kaufen.";
            switch (c.action)
            {
                case "plant": return State.cropReadyAt != 0 ? "Auf diesem Beet wächst bereits Futter. Erst ernten." : "";
                case "harvest": return State.cropReadyAt == 0 ? "Zuerst Futter säen." : WaitHint(State.cropReadyAt) ?? RoomHint(Rules.harvestYield);
                case "cash": return State.cash == 0 ? "Die Kasse ist noch leer. Besucher zahlen automatisch Eintritt." : CoinLimit(State.cash);
                case "feed": return h.readyAt != 0 ? "Dieses Gehege ist schon versorgt. Erst das Produkt einsammeln." : LevelHint(s.unlockLevel) ?? ItemHint("feed", (long)s.feedCost * h.animals);
                case "collect": return h.readyAt == 0 ? "Zuerst füttern, dann das Produkt einsammeln." : WaitHint(h.readyAt) ?? NotEmpty(RoomHint(h.producingAnimals)) ?? CoinLimit((long)s.reward * h.producingAnimals);
                case "buy": return LevelHint(s.unlockLevel) ??
                    (h.animals == 0 && OwnedHabitats >= HabitatLimit ? "Zuerst im Lager-Reiter das Gelände erweitern." : null) ??
                    (!IsSuitable(s, h, h.animals + 1 + (h.breedingReadyAt > 0 ? 1 : 0)) ? "Gehege voll. Laufende Zucht reserviert ebenfalls einen Platz. Gehege ausbauen." : null) ??
                    (State.conservation < s.conservationCost ? $"Es fehlen {s.conservationCost - State.conservation} Artenschutzpunkte. Zucht und Partnerzoo-Aufträge helfen." : null) ?? MoneyHint((long)s.price * (h.animals + 1));
                case "habitat": return h.level >= 5 ? "Das Gehege hat bereits die höchste Stufe." : MoneyHint((long)p.habitatPrice * h.level);
                case "storage": return State.storageLevel >= 100 ? "Das Lager ist vollständig ausgebaut." : MoneyHint((long)p.storagePrice * State.storageLevel);
                case "land": return State.landLevel >= 20 ? "Das gesamte Gelände ist freigeschaltet." : MoneyHint((long)p.landPrice * State.landLevel);
                case "care": return h.mood >= 100 ? "Das Tier ist bereits rundum zufrieden." : (c.flag ? NotEmpty(ItemHint("toy", 1)) : null) ?? MoneyHint(p.carePrice);
                case "train": return LevelHint(p.trainingLevel) ?? (AnimalLevel(c.index) >= 10 ? "Höchste Tierstufe erreicht." : null) ?? MoneyHint(p.trainingPrice);
                case "treat": return h.mood >= 100 ? "Eine Behandlung ist gerade nicht nötig." : BuildingHint("clinic") ?? ItemHint("medicine", 1);
                case "breed":
                    if (h.breedingReadyAt > 0) return WaitHint(h.breedingReadyAt) ?? "";
                    return LevelHint(p.breedingLevel) ?? BuildingHint("clinic") ?? BuildingHint("breeding") ??
                        (h.animals < 2 ? "Für Nachwuchs braucht dieses Gehege zwei erwachsene Tiere." : null) ??
                        (!IsSuitable(s, h, h.animals + 1) ? "Für ein Jungtier fehlt ein freier Gehegeplatz." : null) ?? MoneyHint(p.breedingPrice);
                case "speed": return h.readyAt == 0 || h.readyAt <= State.lastSeen ? "Keine laufende Tierproduktion zum Beschleunigen." : State.gems < 1 ? "Ein Edelstein fehlt. Zoo-Levelaufstiege bringen Edelsteine." : "";
                case "build":
                    var b = Rules.buildings.FirstOrDefault(d => d.id == c.key);
                    return b == null ? "Dieses Gebäude ist nicht verfügbar." : LevelHint(b.level) ??
                        (BuildingLevel(b.id) >= b.maxLevel ? "Höchste Gebäudestufe erreicht." : null) ?? MoneyHint((long)b.price * (BuildingLevel(b.id) + 1));
                case "produce":
                    var r = Rules.recipes.FirstOrDefault(d => d.id == c.key);
                    if (r == null) return "Dieses Rezept ist nicht verfügbar.";
                    return BuildingHint(r.buildingId) ??
                        (State.jobs.Count(j => Rules.recipes.First(d => d.id == j.recipeId).buildingId == r.buildingId) >= BuildingLevel(r.buildingId) ? "Warteschlange voll. Fertige Waren abholen oder Gebäude ausbauen." : null) ?? ItemHint(r.inputId, r.inputCount);
                case "job":
                    if (c.index < 0 || c.index >= State.jobs.Length) return "Keine Produktion ausgewählt.";
                    var job = State.jobs[c.index]; var recipe = Rules.recipes.First(d => d.id == job.recipeId);
                    return WaitHint(job.readyAt) ?? RoomHint(recipe.outputCount);
                case "deliver":
                    var o = Rules.orders.FirstOrDefault(d => d.id == c.key);
                    if (o == null) return "Auftrag nicht verfügbar.";
                    return LevelHint(o.level) ?? (string.IsNullOrEmpty(o.requiredBuilding) ? null : BuildingHint(o.requiredBuilding)) ??
                        WaitHint(State.orders.FirstOrDefault(d => d.id == o.id)?.nextAt ?? 0) ?? NotEmpty(ItemHint(o.itemId, o.count)) ?? CoinLimit(o.coins);
                case "hire": return LevelHint(p.staffLevel) ?? (State.staff.Length >= 10 ? "Bereits zehn Mitarbeiter eingestellt." : null) ??
                    (c.key == "vet" ? BuildingHint("clinic") : null) ?? MoneyHint(p.hirePrice);
                case "daily": return State.events.Any(e => e.id == "daily" && e.day == (int)(State.lastSeen / 86400)) ? "Heute bereits abgeholt. Neuer Zuschuss um 00:00 UTC." : CoinLimit(p.dailyCoins);
                case "event":
                    var e = ActiveEvents(State.lastSeen).FirstOrDefault(d => d.id == c.key);
                    return e == null ? "Dieses Ereignis ist heute nicht aktiv." : State.events.Any(done => done.id == e.id && done.day == (int)(State.lastSeen / 86400)) ? "Heute bereits abgeschlossen." : ItemHint(e.itemId, e.count);
                case "sell": return c.count < 1 ? "Eine positive Menge auswählen." : ItemHint(c.key, c.count);
                default: return ""; // Online-only commands are checked against the shared market and guild snapshot.
            }
        }

        string MoneyHint(long price) => State.coins < price ? $"Es fehlen {price - State.coins} Taler. Kasse, Aufträge oder Tageszuschuss nutzen." : "";
        string ItemHint(string id, long count) => Amount(id) < count ? $"Es fehlen {count - Amount(id)} × {ItemName(id)}." : "";
        string LevelHint(int level) => Level < level ? $"Ab Zoo-Level {level} verfügbar (aktuell {Level})." : null;
        string BuildingHint(string id) => BuildingLevel(id) == 0 ? "Zuerst " + (Rules.buildings.FirstOrDefault(b => b.id == id)?.name ?? id) + " bauen." : null;
        string RoomHint(int count) => !HasRoom(count) ? $"Es fehlen {Math.Max(0, (long)StorageUsed + count - StorageCapacity)} Lagerplätze. Waren verkaufen, liefern oder Lager ausbauen." : "";
        string CoinLimit(long reward) => reward > int.MaxValue - State.coins ? "Talerlimit erreicht. Erst Taler ausgeben." : "";
        string WaitHint(double until) => until > State.lastSeen ? "Noch " + Math.Ceiling(until - State.lastSeen) + " Sekunden warten." : null;
        static string NotEmpty(string text) => string.IsNullOrEmpty(text) ? null : text;
    }
}
