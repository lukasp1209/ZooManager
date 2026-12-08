using System;

namespace ZooRummel
{
    [Serializable] public class GameCommand
    {
        public string requestId, action, key;
        public long expectedRevision;
        public int index, count, price;
        public bool flag;
    }
    [Serializable] public class MarketListing
    {
        public string id, seller, itemId;
        public int count, price;
    }
    [Serializable] public class GuildMember { public string playerId; public int contribution; }
    [Serializable] public class GuildState
    {
        public string id, name;
        public int week;
        public GuildMember[] members = new GuildMember[0];
    }
    [Serializable] public class CloudSnapshot
    {
        public string playerId, guildId;
        public string contentVersion;
        public long revision;
        public GameState state;
        public MarketListing[] market;
        public GuildState[] guilds;
        public int rewardWeek;
    }

    public sealed partial class ZooSimulation
    {
        public bool Execute(GameCommand command, double now)
        {
            if (command == null || !GameRules.Finite(now) || now <= 0) return false;
            Advance(now);
            switch (command.action)
            {
                case "plant": return Plant(now);
                case "harvest": return Harvest(now);
                case "feed": return ValidIndex(command.index) && Feed(command.index, now);
                case "collect": return ValidIndex(command.index) && Collect(command.index, now);
                case "cash": return CollectCash(now);
                case "buy": return BuyAnimal(command.index, now);
                case "habitat": return UpgradeHabitat(command.index);
                case "storage": return UpgradeStorage();
                case "land": return ExpandLand();
                case "build": return Build(command.key);
                case "produce": return Produce(command.key, now);
                case "job": return ClaimJob(command.index, now);
                case "deliver": return Deliver(command.key, now);
                case "care": return Care(command.index, command.flag);
                case "hire": return Hire(command.key, command.index, now);
                case "breed": return Breed(command.index, now);
                case "event": return ResolveEvent(command.key, now);
                case "daily": return Daily(now);
                case "speed": return SpeedUp(command.index, now);
                case "train": return Train(command.index);
                case "treat": return Treat(command.index);
                case "sell": return Sell(command.key, command.count);
                default: return false;
            }
        }
        bool ValidIndex(int index) => index >= 0 && index < State.habitats.Length;
    }
}
