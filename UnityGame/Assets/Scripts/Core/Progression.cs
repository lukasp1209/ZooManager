using System;
using System.Linq;

namespace ZooRummel
{
    [Serializable] public class BuildingDefinition { public string id, name; public int level, price, maxLevel; }
    [Serializable] public class RecipeDefinition { public string id, name, buildingId, inputId, outputId; public int inputCount, outputCount, sellPrice; public double seconds; }
    [Serializable] public class OrderDefinition { public string id, name, itemId, requiredBuilding; public int level, count, coins, xp, conservation; public double cooldown; }
    [Serializable] public class EventDefinition { public string id, name, joke, itemId; public int level, count, coins, xp, gems, month; }
    [Serializable] public class Stock { public string id; public int count; }
    [Serializable] public class BuildingState { public string id; public int level; }
    [Serializable] public class ProductionJob { public string recipeId; public double readyAt; }
    [Serializable] public class OrderState { public string id; public double nextAt; }
    [Serializable] public class EventClaim { public string id; public int day; }
    [Serializable] public class StaffState { public string role; public int speciesIndex = -1; }
    [Serializable] public class ProgressionRules
    {
        public int xpPerLevel, storageBase, storageIncrement, storagePrice, landPrice, habitatPrice,
            carePrice, careMood, moodLoss, hirePrice, staffLevel, staffWage, breedingLevel, breedingPrice,
            breedingConservation, guildLevel, marketLevel, listingFee, dailyCoins, dailyXp,
            guildGoal, guildCoins, guildConservation, trainingLevel, trainingPrice, trainingXp, feedSellPrice;
        public double staffSeconds, breedingSeconds;
    }

    public partial class GameRules
    {
        partial void ValidateContent()
        {
            if (string.IsNullOrWhiteSpace(contentVersion) || progression == null || buildings == null || recipes == null || orders == null || events == null ||
                buildings.Any(b => b == null) || recipes.Any(r => r == null) || orders.Any(o => o == null) || events.Any(e => e == null) ||
                progression.xpPerLevel < 1 || progression.storageBase < startingFeed || progression.storageIncrement < 1 ||
                progression.storagePrice < 1 || progression.landPrice < 1 || progression.habitatPrice < 1 ||
                progression.carePrice < 1 || progression.careMood < 1 || progression.moodLoss < 0 ||
                progression.hirePrice < 1 || progression.staffWage < 0 || progression.staffLevel < 1 ||
                progression.breedingLevel < 1 || progression.breedingPrice < 1 || progression.breedingConservation < 1 ||
                progression.guildLevel < 1 || progression.marketLevel < 1 ||
                progression.listingFee < 0 || progression.dailyCoins < 1 || progression.dailyXp < 1 ||
                progression.guildGoal < 1 || progression.guildCoins < 1 || progression.guildConservation < 1 ||
                progression.trainingLevel < 1 || progression.trainingPrice < 1 || progression.trainingXp < 1 || progression.feedSellPrice < 1 ||
                !Finite(progression.staffSeconds) || progression.staffSeconds < 1 || maxOfflineSeconds / progression.staffSeconds > 1000 ||
                !Finite(progression.breedingSeconds) || progression.breedingSeconds < 1)
                throw new ArgumentException("Ungültige Ausbau-Regeln.");
            Unique(buildings.Select(b => b.id)); Unique(recipes.Select(r => r.id));
            Unique(orders.Select(o => o.id)); Unique(events.Select(e => e.id));
            foreach (var b in buildings)
                if (b.price < 1 || b.level < 1 || b.level > 100 || b.maxLevel < 1 || b.maxLevel > 5)
                    throw new ArgumentException("Ungültiges Gebäude.");
            var items = species.Select(s => s.id).Concat(recipes.Select(r => r.outputId)).Concat(new[] { "feed" }).ToArray();
            foreach (var r in recipes)
                if (!buildings.Any(b => b.id == r.buildingId) || !items.Contains(r.inputId) ||
                    string.IsNullOrWhiteSpace(r.outputId) || r.inputCount < 1 || r.outputCount < 1 || r.sellPrice < 1 ||
                    !Finite(r.seconds) || r.seconds <= 0)
                    throw new ArgumentException("Ungültiges Rezept.");
            foreach (var o in orders)
                if (!items.Contains(o.itemId) || o.count < 1 || o.coins < 0 || o.xp < 1 || o.level < 1 ||
                    o.conservation < 0 || !Finite(o.cooldown) || o.cooldown < 1 ||
                    (!string.IsNullOrEmpty(o.requiredBuilding) && !buildings.Any(b => b.id == o.requiredBuilding)))
                    throw new ArgumentException("Ungültiger Auftrag.");
            foreach (var e in events)
                if (!items.Contains(e.itemId) || e.count < 1 || e.coins < 0 || e.xp < 1 || e.gems < 0 ||
                    e.level < 1 || e.month < 0 || e.month > 12)
                    throw new ArgumentException("Ungültiges Ereignis.");
        }

        static void Unique(System.Collections.Generic.IEnumerable<string> values)
        {
            var ids = values.ToArray();
            if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct().Count() != ids.Length)
                throw new ArgumentException("Inhalts-IDs müssen eindeutig sein.");
        }
    }

    public sealed partial class ZooSimulation
    {
        public int StorageCapacity => Rules.progression.storageBase + (State.storageLevel - 1) * Rules.progression.storageIncrement;
        public int StorageUsed => State.feed + State.stock.Sum(s => s.count);
        public int OwnedHabitats => State.habitats.Count(h => h.animals > 0);
        public int HabitatLimit => 3 + State.landLevel * 2;
        public bool HasRoom(int count) => count >= 0 && (long)StorageUsed + count <= StorageCapacity;
        public int Amount(string id) => id == "feed" ? State.feed : State.stock.FirstOrDefault(s => s.id == id)?.count ?? 0;
        public int BuildingLevel(string id) => State.buildings.FirstOrDefault(b => b.id == id)?.level ?? 0;
        public int AnimalLevel(int index) => Math.Min(10, 1 + State.habitats[index].experience / 10);
        public double ProductionSeconds(int index) => Species(index).productionSeconds * (State.habitats[index].mood < 30 ? 1.5 : 1) / (1 + (AnimalLevel(index) - 1) * .05);
        public bool IsItem(string id) => id == "feed" || Rules.species.Any(s => s.id == id) || Rules.recipes.Any(r => r.outputId == id);
        public string ItemName(string id) => id == "feed" ? "Futter" :
            Rules.species.FirstOrDefault(s => s.id == id)?.product ?? Rules.recipes.FirstOrDefault(r => r.outputId == id)?.name ?? id;

        void MigrateState()
        {
            // Catalog additions are append-only so saved staff assignments retain their indices.
            if (State.version == 2 && State.habitats != null && State.habitats.Length < Rules.species.Length)
            {
                if (State.habitats.Where((h, i) => h == null || h.speciesId != Species(i).id).Any())
                    throw new ArgumentException("Inhalts-Update hat bestehende Tier-IDs verändert.");
                State.habitats = State.habitats.Concat(Rules.species.Skip(State.habitats.Length).Select(s => new HabitatState
                { speciesId = s.id, climate = s.climate, hasWater = s.needsWater, capacity = s.capacity, area = s.capacity * s.areaPerAnimal })).ToArray();
            }
            if (State.version != 1) return;
            if (State.habitats == null || State.habitats.Length != 3 ||
                State.habitats.Where((h, i) => h == null || h.speciesId != Species(i).id).Any())
                throw new ArgumentException("Alter Spielstand hat unbekannte Tierzuordnungen.");
            State.habitats = State.habitats.Concat(Rules.species.Skip(3).Select(s => new HabitatState
            {
                speciesId = s.id, climate = s.climate, hasWater = s.needsWater,
                animals = 0, capacity = s.capacity, area = s.capacity * s.areaPerAnimal
            })).ToArray();
            foreach (var h in State.habitats) { h.level = 1; h.mood = 100; h.producingAnimals = h.readyAt > 0 ? h.animals : 0; }
            State.storageLevel = Math.Max(1, State.storageLevel);
            while (StorageCapacity < State.feed && State.storageLevel < 100) State.storageLevel++;
            State.landLevel = 1;
            State.stock = new Stock[0]; State.buildings = new BuildingState[0]; State.jobs = new ProductionJob[0];
            State.orders = new OrderState[0]; State.events = new EventClaim[0]; State.staff = new StaffState[0];
            State.version = 2;
        }

        void ValidateProgress()
        {
            if (State.gems < 0 || State.conservation < 0 || State.storageLevel < 1 || State.storageLevel > 100 ||
                State.landLevel < 1 || State.landLevel > 20 || State.stock == null || State.buildings == null ||
                State.jobs == null || State.orders == null || State.events == null || State.staff == null ||
                !GameRules.Finite(State.nextStaffAt) || State.nextStaffAt < 0 || (State.staff.Length > 0 && State.nextStaffAt == 0) ||
                State.stock.Any(s => s == null || !IsItem(s.id) || s.id == "feed" || s.count < 0) ||
                State.stock.Select(s => s.id).Distinct().Count() != State.stock.Length ||
                State.buildings.Any(b => b == null || b.level < 1 || !Rules.buildings.Any(d => d.id == b.id && d.maxLevel >= b.level)) ||
                State.buildings.Select(b => b.id).Distinct().Count() != State.buildings.Length ||
                State.jobs.Any(j => j == null || !GameRules.Finite(j.readyAt) || j.readyAt <= 0 ||
                    !Rules.recipes.Any(r => r.id == j.recipeId && BuildingLevel(r.buildingId) > 0)) ||
                State.orders.Any(o => o == null || !Rules.orders.Any(d => d.id == o.id) || !GameRules.Finite(o.nextAt) || o.nextAt < 0) ||
                State.orders.Select(o => o.id).Distinct().Count() != State.orders.Length ||
                State.events.Any(e => e == null || (e.id != "daily" && e.id != "season" && !Rules.events.Any(d => d.id == e.id)) || e.day < 0) ||
                State.events.Select(e => e.id).Distinct().Count() != State.events.Length ||
                State.staff.Length > 10 || State.staff.Any(s => s == null || (s.role != "keeper" && s.role != "gardener" && s.role != "vet") ||
                    s.speciesIndex < -1 || s.speciesIndex >= Rules.species.Length))
                throw new ArgumentException("Ungültiger Ausbau-Spielstand.");
            long used = (long)State.feed + State.stock.Sum(s => (long)s.count);
            if (used > StorageCapacity) throw new ArgumentException("Lagerinhalt überschreitet Kapazität.");
        }

        public void AddItem(string id, int count)
        {
            if (!IsItem(id) || count < 0 || !HasRoom(count)) throw new ArgumentException("Ungültige Lagerbuchung.");
            if (id == "feed") { State.feed += count; return; }
            var item = State.stock.FirstOrDefault(s => s.id == id);
            if (item == null) { item = new Stock { id = id }; State.stock = State.stock.Concat(new[] { item }).ToArray(); }
            item.count += count;
        }

        public bool RemoveItem(string id, int count)
        {
            if (count < 1 || Amount(id) < count) return false;
            if (id == "feed") State.feed -= count;
            else State.stock.First(s => s.id == id).count -= count;
            return true;
        }

        void AddXp(int count)
        {
            int previous = Level;
            State.xp = (int)Math.Min(int.MaxValue, (long)State.xp + count);
            State.gems = (int)Math.Min(int.MaxValue, (long)State.gems + Math.Max(0, Level - previous));
        }

        public bool BuyAnimal(int index, double now)
        {
            Advance(now);
            if (index < 0 || index >= State.habitats.Length) return false;
            var s = Species(index); var h = State.habitats[index];
            long price = (long)s.price * (h.animals + 1);
            if (Level < s.unlockLevel || State.coins < price || State.conservation < s.conservationCost ||
                (h.animals == 0 && OwnedHabitats >= HabitatLimit) || !IsSuitable(s, h, h.animals + 1 + (h.breedingReadyAt > 0 ? 1 : 0))) return false;
            State.coins -= (int)price; State.conservation -= s.conservationCost; h.animals++;
            return true;
        }

        public bool UpgradeHabitat(int index)
        {
            if (index < 0 || index >= State.habitats.Length) return false;
            var h = State.habitats[index];
            int price = Rules.progression.habitatPrice * h.level;
            if (h.animals == 0 || h.level >= 5 || State.coins < price) return false;
            State.coins -= price; h.level++;
            h.capacity = Species(index).capacity * h.level;
            h.area = Species(index).areaPerAnimal * h.capacity;
            return true;
        }

        public bool UpgradeStorage()
        {
            int price = Rules.progression.storagePrice * State.storageLevel;
            if (State.storageLevel >= 100 || State.coins < price) return false;
            State.coins -= price; State.storageLevel++; return true;
        }

        public bool ExpandLand()
        {
            int price = Rules.progression.landPrice * State.landLevel;
            if (State.landLevel >= 20 || State.coins < price) return false;
            State.coins -= price; State.landLevel++; return true;
        }

        public bool Build(string id)
        {
            var definition = Rules.buildings.FirstOrDefault(b => b.id == id);
            if (definition == null) return false;
            int level = BuildingLevel(id);
            long price = (long)definition.price * (level + 1);
            if (Level < definition.level || level >= definition.maxLevel || State.coins < price) return false;
            State.coins -= (int)price;
            var building = State.buildings.FirstOrDefault(b => b.id == id);
            if (building == null) State.buildings = State.buildings.Concat(new[] { new BuildingState { id = id, level = 1 } }).ToArray();
            else building.level++;
            return true;
        }

        public bool Produce(string recipeId, double now)
        {
            Advance(now);
            var r = Rules.recipes.FirstOrDefault(recipe => recipe.id == recipeId);
            if (r == null) return false;
            int level = BuildingLevel(r.buildingId);
            var queue = State.jobs.Where(j => Rules.recipes.First(d => d.id == j.recipeId).buildingId == r.buildingId).ToArray();
            if (level == 0 || queue.Length >= level || Amount(r.inputId) < r.inputCount) return false;
            RemoveItem(r.inputId, r.inputCount);
            double begin = queue.Length == 0 ? State.lastSeen : Math.Max(State.lastSeen, queue.Max(j => j.readyAt));
            State.jobs = State.jobs.Concat(new[] { new ProductionJob { recipeId = r.id, readyAt = begin + r.seconds / (1 + (level - 1) * .1) } }).ToArray();
            return true;
        }

        public bool ClaimJob(int index, double now)
        {
            Advance(now);
            if (index < 0 || index >= State.jobs.Length) return false;
            var job = State.jobs[index]; var r = Rules.recipes.First(d => d.id == job.recipeId);
            if (State.lastSeen < job.readyAt || !HasRoom(r.outputCount)) return false;
            AddItem(r.outputId, r.outputCount);
            State.jobs = State.jobs.Where((_, i) => i != index).ToArray(); return true;
        }

        public bool Deliver(string id, double now)
        {
            Advance(now);
            var o = Rules.orders.FirstOrDefault(d => d.id == id);
            if (o == null || Level < o.level || Amount(o.itemId) < o.count ||
                (!string.IsNullOrEmpty(o.requiredBuilding) && BuildingLevel(o.requiredBuilding) == 0) ||
                State.coins > int.MaxValue - o.coins || State.conservation > int.MaxValue - o.conservation) return false;
            var done = State.orders.FirstOrDefault(d => d.id == id);
            if (done != null && done.nextAt > State.lastSeen) return false;
            RemoveItem(o.itemId, o.count); State.coins += o.coins; AddXp(o.xp); State.conservation += o.conservation;
            if (done == null) { done = new OrderState { id = id }; State.orders = State.orders.Concat(new[] { done }).ToArray(); }
            done.nextAt = State.lastSeen + o.cooldown; return true;
        }

        public bool Care(int index, bool enrichment)
        {
            if (index < 0 || index >= State.habitats.Length || State.habitats[index].animals == 0) return false;
            var h = State.habitats[index];
            if (h.mood >= 100 || State.coins < Rules.progression.carePrice || (enrichment && Amount("toy") < 1)) return false;
            State.coins -= Rules.progression.carePrice;
            if (enrichment) RemoveItem("toy", 1);
            h.mood = Math.Min(100, h.mood + Rules.progression.careMood * (enrichment ? 2 : 1)); return true;
        }

        public bool Hire(string role, int speciesIndex, double now)
        {
            Advance(now);
            if (Level < Rules.progression.staffLevel || State.staff.Length >= 10 || State.coins < Rules.progression.hirePrice ||
                (role != "keeper" && role != "gardener" && role != "vet") || speciesIndex < -1 || speciesIndex >= Rules.species.Length ||
                (role == "vet" && BuildingLevel("clinic") == 0)) return false;
            State.coins -= Rules.progression.hirePrice;
            State.staff = State.staff.Concat(new[] { new StaffState { role = role, speciesIndex = speciesIndex } }).ToArray();
            if (State.nextStaffAt == 0) State.nextStaffAt = State.lastSeen + Rules.progression.staffSeconds;
            return true;
        }

        void AdvanceStaff(double from, double now)
        {
            if (State.staff.Length == 0) { AccrueVisitors(now - from); return; }
            double tick = Math.Max(State.nextStaffAt, from);
            int cycles = Math.Min(1000, (int)Math.Max(0, Math.Floor((now - tick) / Rules.progression.staffSeconds) + 1));
            double previous = from;
            for (int step = 0; step < cycles; step++, tick += Rules.progression.staffSeconds)
            {
                AccrueVisitors(tick - previous); previous = tick;
                // Wages are capped by current receipts: unattended operation cannot bankrupt the zoo.
                int wage = Math.Min(State.cash / 3, Rules.progression.staffWage * State.staff.Length);
                State.cash -= wage;
                foreach (var worker in State.staff)
                {
                    if (worker.role == "gardener")
                    {
                        if (State.cropReadyAt > 0 && tick >= State.cropReadyAt && HasRoom(Rules.harvestYield))
                        { State.feed += Rules.harvestYield; State.cropReadyAt = 0; }
                        if (State.cropReadyAt == 0) State.cropReadyAt = tick + Rules.cropSeconds;
                    }
                    for (int i = 0; i < State.habitats.Length; i++)
                    {
                        if (worker.speciesIndex >= 0 && worker.speciesIndex != i) continue;
                        var h = State.habitats[i]; var s = Species(i);
                        if (h.animals == 0) continue;
                        if (worker.role == "vet") h.mood = Math.Min(100, h.mood + Rules.progression.careMood);
                        if (worker.role != "keeper") continue;
                        if (h.readyAt > 0 && h.readyAt <= tick && HasRoom(h.producingAnimals) && (long)s.reward * h.producingAnimals <= int.MaxValue - State.coins)
                        {
                            h.readyAt = 0; State.coins += s.reward * h.producingAnimals; AddXp(s.xp); AddItem(s.id, h.producingAnimals);
                            h.producingAnimals = 0; h.mood = Math.Max(0, h.mood - Rules.progression.moodLoss);
                        }
                        long cost = (long)s.feedCost * h.animals;
                        if (h.readyAt == 0 && State.feed >= cost)
                        { State.feed -= (int)cost; h.producingAnimals = h.animals; h.experience = Math.Min(90, h.experience + 1); h.readyAt = tick + ProductionSeconds(i); }
                    }
                }
            }
            State.nextStaffAt = tick > now ? tick : now + Rules.progression.staffSeconds;
            AccrueVisitors(now - previous);
        }

        public bool Breed(int index, double now)
        {
            Advance(now);
            if (index < 0 || index >= State.habitats.Length) return false;
            var h = State.habitats[index];
            if (h.breedingReadyAt != 0)
            {
                if (State.lastSeen < h.breedingReadyAt || !IsSuitable(Species(index), h, h.animals + 1) ||
                    State.conservation > int.MaxValue - Rules.progression.breedingConservation) return false;
                h.animals++; h.experience = Math.Min(90, h.experience + 3); h.breedingReadyAt = 0; State.conservation += Rules.progression.breedingConservation; return true;
            }
            if (Level < Rules.progression.breedingLevel || BuildingLevel("breeding") == 0 || BuildingLevel("clinic") == 0 ||
                h.animals < 2 || !IsSuitable(Species(index), h, h.animals + 1) || State.coins < Rules.progression.breedingPrice) return false;
            State.coins -= Rules.progression.breedingPrice; h.breedingReadyAt = State.lastSeen + Rules.progression.breedingSeconds;
            return true;
        }

        public EventDefinition[] ActiveEvents(double now)
        {
            var date = DateTimeOffset.FromUnixTimeSeconds((long)now).UtcDateTime;
            int day = (int)(now / 86400);
            var normal = Rules.events.Where(e => e.month == 0 && e.level <= Level).ToArray();
            return Enumerable.Range(0, Math.Min(3, normal.Length)).Select(i => normal[(day + i) % normal.Length])
                .Concat(Rules.events.Where(e => e.month == date.Month && e.level <= Level)).ToArray();
        }

        public bool ResolveEvent(string id, double now)
        {
            Advance(now);
            var e = ActiveEvents(State.lastSeen).FirstOrDefault(d => d.id == id);
            int day = (int)(State.lastSeen / 86400);
            if (e == null || State.events.Any(c => c.id == id && c.day == day) || Amount(e.itemId) < e.count ||
                State.coins > int.MaxValue - e.coins || State.gems > int.MaxValue - e.gems) return false;
            RemoveItem(e.itemId, e.count); State.coins += e.coins; AddXp(e.xp); State.gems += e.gems;
            MarkEvent(id, day); return true;
        }

        void MarkEvent(string id, int day)
        {
            var claim = State.events.FirstOrDefault(c => c.id == id);
            if (claim == null) State.events = State.events.Concat(new[] { new EventClaim { id = id, day = day } }).ToArray();
            else claim.day = day;
        }

        public bool Daily(double now)
        {
            Advance(now); int day = (int)(State.lastSeen / 86400);
            if (State.events.Any(e => e.id == "daily" && e.day == day) || State.coins > int.MaxValue - Rules.progression.dailyCoins) return false;
            State.coins += Rules.progression.dailyCoins; AddXp(Rules.progression.dailyXp); MarkEvent("daily", day); return true;
        }

        public bool SpeedUp(int index, double now)
        {
            Advance(now);
            if (index < 0 || index >= State.habitats.Length || State.gems == 0 || State.habitats[index].readyAt <= State.lastSeen) return false;
            State.gems--; State.habitats[index].readyAt = State.lastSeen; return true;
        }

        public bool Train(int index)
        {
            if (!ValidIndex(index) || State.habitats[index].animals == 0 || AnimalLevel(index) == 10 ||
                Level < Rules.progression.trainingLevel || State.coins < Rules.progression.trainingPrice) return false;
            State.coins -= Rules.progression.trainingPrice;
            State.habitats[index].experience = Math.Min(90, State.habitats[index].experience + Rules.progression.trainingXp); return true;
        }

        public bool Treat(int index)
        {
            if (!ValidIndex(index) || State.habitats[index].animals == 0 || State.habitats[index].mood >= 100 ||
                BuildingLevel("clinic") == 0 || !RemoveItem("medicine", 1)) return false;
            State.habitats[index].mood = 100; return true;
        }

        public bool Sell(string id, int count)
        {
            int price = id == "feed" ? Rules.progression.feedSellPrice :
                Rules.species.FirstOrDefault(s => s.id == id)?.reward ?? Rules.recipes.FirstOrDefault(r => r.outputId == id)?.sellPrice ?? 0;
            long total = (long)price * count;
            if (price == 0 || count < 1 || total > int.MaxValue - State.coins || !RemoveItem(id, count)) return false;
            State.coins += (int)total; return true;
        }
    }
}
