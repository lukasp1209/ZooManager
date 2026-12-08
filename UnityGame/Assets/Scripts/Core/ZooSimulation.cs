using System;
using System.Linq;

namespace ZooRummel
{
    [Serializable]
    public class SpeciesDefinition
    {
        public string id, name, product, climate;
        public bool needsWater;
        public int feedCost, reward, xp, capacity;
        public int unlockLevel = 1, price = 100, conservationCost;
        public double productionSeconds, areaPerAnimal;
    }

    [Serializable]
    public partial class GameRules
    {
        public string contentVersion;
        public int startingCoins, startingFeed, harvestYield, ticketPrice, maxCash;
        public double cropSeconds, visitorSeconds, maxOfflineSeconds;
        public SpeciesDefinition[] species;
        public BuildingDefinition[] buildings;
        public RecipeDefinition[] recipes;
        public OrderDefinition[] orders;
        public EventDefinition[] events;
        public ProgressionRules progression;

        public void Validate()
        {
            if (startingCoins < 0 || startingFeed < 0 || harvestYield <= 0 || ticketPrice <= 0 || maxCash <= 0 ||
                cropSeconds <= 0 || visitorSeconds <= 0 || maxOfflineSeconds <= 0 ||
                !Finite(cropSeconds) || !Finite(visitorSeconds) || !Finite(maxOfflineSeconds) ||
                species == null || species.Length < 3 || species.Any(s => s == null) ||
                species.Select(s => s.id).Distinct().Count() != species.Length)
                throw new ArgumentException("Ungültige Spielregeln.");
            foreach (var s in species)
                if (string.IsNullOrWhiteSpace(s.id) || string.IsNullOrWhiteSpace(s.name) ||
                    string.IsNullOrWhiteSpace(s.product) || string.IsNullOrWhiteSpace(s.climate) ||
                    s.feedCost <= 0 || s.reward <= 0 || s.xp <= 0 || s.capacity <= 0 ||
                    s.productionSeconds <= 0 || s.areaPerAnimal <= 0 ||
                    !Finite(s.productionSeconds) || !Finite(s.areaPerAnimal) || s.unlockLevel < 1 ||
                    s.unlockLevel > 100 || s.price < 0 || s.conservationCost < 0)
                    throw new ArgumentException("Ungültige Tierart.");
            ValidateContent();
        }

        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        partial void ValidateContent();
    }

    [Serializable]
    public class HabitatState
    {
        public string speciesId, climate;
        public bool hasWater;
        public int animals, capacity, producingAnimals;
        public int level = 1, mood = 100, experience;
        public double breedingReadyAt;
        public double area, readyAt;
    }

    [Serializable]
    public class GameState
    {
        public int version = 2;
        public int coins, feed, xp, cash, visitors;
        public double lastSeen, cropReadyAt, visitorProgress;
        public HabitatState[] habitats;
        public int gems, conservation, storageLevel = 1, landLevel = 1;
        public Stock[] stock = new Stock[0];
        public BuildingState[] buildings = new BuildingState[0];
        public ProductionJob[] jobs = new ProductionJob[0];
        public OrderState[] orders = new OrderState[0];
        public EventClaim[] events = new EventClaim[0];
        public StaffState[] staff = new StaffState[0];
        public double nextStaffAt;
    }

    public sealed partial class ZooSimulation
    {
        public GameRules Rules { get; }
        public GameState State { get; }
        public int Level => Math.Min(100, 1 + State.xp / Rules.progression.xpPerLevel);

        public ZooSimulation(GameRules rules, double now, GameState state = null)
        {
            rules.Validate();
            if (!GameRules.Finite(now) || now <= 0) throw new ArgumentException("Ungültige Uhrzeit.");
            Rules = rules;
            State = state ?? new GameState
            {
                coins = rules.startingCoins, feed = rules.startingFeed, lastSeen = now,
                habitats = rules.species.Select((s, i) => new HabitatState
                {
                    speciesId = s.id, climate = s.climate, hasWater = s.needsWater,
                    animals = i < 3 ? 1 : 0, capacity = s.capacity, area = s.areaPerAnimal * s.capacity
                }).ToArray()
            };
            MigrateState();
            ValidateState();
            Advance(now);
        }

        // Same climate, water, space and capacity rules as EnclosureValidationService in the WPF app.
        public static bool IsSuitable(SpeciesDefinition species, HabitatState habitat, int count) =>
            count > 0 && habitat.climate == species.climate && (!species.needsWater || habitat.hasWater) &&
            count <= habitat.capacity && species.areaPerAnimal * count <= habitat.area;

        public SpeciesDefinition Species(int index) => Rules.species[index];

        void ValidateState()
        {
            if (State.version != 2 || State.coins < 0 || State.feed < 0 || State.xp < 0 ||
                State.cash < 0 || State.cash > Rules.maxCash || State.visitors < 0 ||
                !GameRules.Finite(State.lastSeen) || State.lastSeen <= 0 ||
                !GameRules.Finite(State.cropReadyAt) || State.cropReadyAt < 0 ||
                !GameRules.Finite(State.visitorProgress) || State.visitorProgress < 0 ||
                State.visitorProgress >= Rules.visitorSeconds || State.habitats == null ||
                State.habitats.Length != Rules.species.Length)
                throw new ArgumentException("Spielstand ist ungültig oder stammt aus einer anderen Version.");
            for (int i = 0; i < State.habitats.Length; i++)
            {
                var h = State.habitats[i];
                if (h == null || h.speciesId != Species(i).id || !GameRules.Finite(h.area) ||
                    !GameRules.Finite(h.readyAt) || h.readyAt < 0 || !GameRules.Finite(h.breedingReadyAt) ||
                    h.breedingReadyAt < 0 || h.level < 1 || h.level > 5 || h.mood < 0 || h.mood > 100 || h.experience < 0 ||
                    h.animals < 0 || h.capacity != (long)Species(i).capacity * h.level || h.animals > h.capacity ||
                    h.producingAnimals < 0 || h.producingAnimals > h.animals ||
                    (h.readyAt == 0 ? h.producingAnimals != 0 : h.producingAnimals == 0) ||
                    (h.breedingReadyAt > 0 && h.animals >= h.capacity) ||
                    (h.animals == 0 && (h.readyAt != 0 || h.breedingReadyAt != 0)) ||
                    (h.animals > 0 && !IsSuitable(Species(i), h, h.animals)))
                    throw new ArgumentException("Ungültiges Gehege im Spielstand.");
            }
            ValidateProgress();
        }

        public void Advance(double now)
        {
            if (!GameRules.Finite(now) || now <= State.lastSeen) return;
            double from = Math.Max(State.lastSeen, now - Rules.maxOfflineSeconds);
            AdvanceStaff(from, now);
            State.lastSeen = now;
        }

        void AccrueVisitors(double elapsed)
        {
            double total = elapsed + State.visitorProgress;
            int arrivals = (int)Math.Min(int.MaxValue, Math.Floor(total / Rules.visitorSeconds));
            State.visitorProgress = total % Rules.visitorSeconds;
            State.visitors = (int)Math.Min(int.MaxValue, (long)State.visitors + arrivals);
            State.cash = (int)Math.Min(Rules.maxCash, (long)State.cash + (long)arrivals * (Rules.ticketPrice + BuildingLevel("school")));
        }

        public bool Plant(double now)
        {
            Advance(now);
            if (State.cropReadyAt != 0) return false;
            State.cropReadyAt = State.lastSeen + Rules.cropSeconds;
            return true;
        }

        public bool Harvest(double now)
        {
            Advance(now);
            if (State.cropReadyAt == 0 || State.lastSeen < State.cropReadyAt ||
                State.feed > int.MaxValue - Rules.harvestYield || !HasRoom(Rules.harvestYield)) return false;
            State.feed += Rules.harvestYield;
            State.cropReadyAt = 0;
            return true;
        }

        public bool Feed(int index, double now)
        {
            Advance(now);
            var h = State.habitats[index];
            var s = Species(index);
            long cost = (long)s.feedCost * h.animals;
            if (h.animals == 0 || h.readyAt != 0 || State.feed < cost || Level < s.unlockLevel) return false;
            State.feed -= (int)cost;
            h.producingAnimals = h.animals;
            h.experience = Math.Min(90, h.experience + 1);
            h.readyAt = State.lastSeen + ProductionSeconds(index);
            return true;
        }

        public bool Collect(int index, double now)
        {
            Advance(now);
            var h = State.habitats[index];
            var s = Species(index);
            long reward = (long)s.reward * h.producingAnimals;
            if (h.readyAt == 0 || State.lastSeen < h.readyAt || reward > int.MaxValue - State.coins ||
                State.xp > int.MaxValue - s.xp || !HasRoom(h.producingAnimals)) return false;
            State.coins += (int)reward;
            AddXp(s.xp);
            AddItem(s.id, h.producingAnimals);
            h.mood = Math.Max(0, h.mood - Rules.progression.moodLoss);
            h.readyAt = 0;
            h.producingAnimals = 0;
            return true;
        }

        public bool CollectCash(double now)
        {
            Advance(now);
            if (State.cash == 0 || State.coins > int.MaxValue - State.cash) return false;
            State.coins += State.cash;
            State.cash = 0;
            return true;
        }
    }
}
