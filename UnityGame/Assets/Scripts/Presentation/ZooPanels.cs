using System;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        string guildName = "Mein Zoo-Verbund";
        string marketItem = "feed", marketCount = "1", marketPrice = "10";
        int marketSelection;
        bool showFutureBuildings;


        void ActionButton(string text, string action, string key = "", int index = 0, bool flag = false, int count = 0, int price = 0)
        {
            var command = new GameCommand { action = action, key = key, index = index, flag = flag, count = count, price = price };
            string hint = cloudBusy ? "Die letzte Anfrage läuft noch." : mustSync ? "Im Online-Reiter zuerst den Status abgleichen." : ActionHint(command);
            bool enabled = GUI.enabled; GUI.enabled = enabled && string.IsNullOrEmpty(hint);
            Texture2D icon = text.Contains("Taler") ? coinIcon : text.Contains("Futter") || action == "feed" || action == "plant" || action == "harvest" ? feedIcon : null;
            if (GUILayout.Button(new GUIContent(text, icon, hint), GUILayout.MinHeight(36))) Command(command);
            GUI.enabled = enabled;
        }

        void Command(GameCommand command)
        {
            if (cloudBusy || mustSync) return;
            if (cloudConnected)
            {
                command.requestId = Guid.NewGuid().ToString(); command.expectedRevision = cloud.revision;
                StartCoroutine(CloudRequest(command)); return;
            }
            var before = new FeedbackSnapshot(simulation);
            bool success = simulation.Execute(command, Now);
            if (success) { Save(); RefreshHabitats(); ShowSuccess(command, before); }
            else SetNotice(string.IsNullOrEmpty(simulation.CommandHint(command)) ? "Der Stand hat sich geändert. Bitte die Aktion erneut prüfen." : simulation.CommandHint(command), true);
        }

        void ProductionPanel()
        {
            showFutureBuildings = GUILayout.Toggle(showFutureBuildings, "Auch spätere Gebäude anzeigen");
            int nextLevel = simulation.Rules.buildings.Where(b => b.level > simulation.Level).Select(b => b.level).DefaultIfEmpty(101).Min();
            foreach (var b in simulation.Rules.buildings.Where(b => showFutureBuildings || b.level <= simulation.Level || b.level == nextLevel))
            {
                GUILayout.BeginHorizontal(); int level = simulation.BuildingLevel(b.id);
                GUILayout.Label($"{b.name} · ab Lv {b.level} · Stufe {level}/{b.maxLevel}", GUILayout.Width(RowLabelWidth));
                ActionButton($"{(level == 0 ? "Bauen" : "Ausbauen")} · {b.price * (level + 1)} Taler", "build", b.id); GUILayout.EndHorizontal();
            }
            if (!simulation.State.buildings.Any()) GUILayout.Label("Füttere Tiere und sammle ihre Produkte für XP. Ab Level 2 kannst du deine Futterküche bauen.", mutedStyle);
            foreach (var r in simulation.Rules.recipes.Where(r => simulation.BuildingLevel(r.buildingId) > 0))
            {
                GUILayout.BeginHorizontal(); GUILayout.Label($"{r.name}: {r.inputCount} {simulation.ItemName(r.inputId)} → {r.outputCount} · {r.seconds}s", GUILayout.Width(RowLabelWidth));
                ActionButton("In Warteschlange", "produce", r.id); GUILayout.EndHorizontal();
            }
            var jobs = simulation.State.jobs;
            for (int i = 0; i < jobs.Length; i++)
            {
                GUILayout.BeginHorizontal(); GUILayout.Label(simulation.Rules.recipes.First(r => r.id == jobs[i].recipeId).name + " · " + Remaining(jobs[i].readyAt), GUILayout.Width(RowLabelWidth));
                ActionButton("Abholen", "job", index: i); GUILayout.EndHorizontal();
            }
        }

        void OrdersPanel()
        {
            foreach (var o in simulation.Rules.orders)
            {
                double next = simulation.State.orders.FirstOrDefault(d => d.id == o.id)?.nextAt ?? 0;
                GUILayout.BeginHorizontal(); GUILayout.Label($"{o.name} · Lv {o.level} · {simulation.Amount(o.itemId)}/{o.count} {simulation.ItemName(o.itemId)} · +{o.coins} Taler, {o.xp} XP, {o.conservation} Artenschutz", GUILayout.Width(RowLabelWidth));
                ActionButton(next > simulation.State.lastSeen ? Remaining(next) : "Liefern", "deliver", o.id); GUILayout.EndHorizontal();
            }
        }

        void StaffPanel()
        {
            GUILayout.Label($"Personal ab Zoo-Level {simulation.Rules.progression.staffLevel} · Einstellung: {simulation.Rules.progression.hirePrice} Taler");
            GUILayout.Label("Personal arbeitet jede Minute, auch offline. Pfleger betreuen ihre gewählte Tierart; Gärtner bewirtschaften das Beet. Tierärzte brauchen eine Klinik und verbessern die Laune. Löhne sind durch Kasseneinnahmen begrenzt.");
            GUILayout.BeginHorizontal(); ActionButton("Gärtner einstellen", "hire", "gardener", -1); ActionButton("Tierarzt einstellen", "hire", "vet", -1); GUILayout.EndHorizontal();
            for (int i = 0; i < simulation.Rules.species.Length; i++)
                if (simulation.State.habitats[i].animals > 0) ActionButton("Pfleger für " + simulation.Species(i).name + " einstellen", "hire", "keeper", i);
            foreach (var worker in simulation.State.staff) GUILayout.Label((worker.role == "keeper" ? "Tierpfleger" : worker.role == "gardener" ? "Gärtner" : "Tierarzt") + " · " + (worker.speciesIndex < 0 ? "gesamter Zoo" : simulation.Species(worker.speciesIndex).name));
        }

        void EventsPanel()
        {
            GUILayout.Label("Täglich wechselnde Aufgaben; Saisonfeste im April, Oktober und Dezember. Belohnung einmal pro UTC-Tag.");
            foreach (var e in simulation.ActiveEvents(simulation.State.lastSeen))
            {
                GUILayout.BeginHorizontal(); GUILayout.Label($"{e.name}: {e.count} {simulation.ItemName(e.itemId)} → {e.coins} Taler, {e.xp} XP. {e.joke}", GUILayout.Width(RowLabelWidth));
                ActionButton("Erledigen", "event", e.id); GUILayout.EndHorizontal();
            }
        }

        void InventoryPanel()
        {
            GUILayout.Label($"Platz {simulation.StorageUsed}/{simulation.StorageCapacity} · Gehege {simulation.OwnedHabitats}/{simulation.HabitatLimit}");
            bool compact = panelWidth < 600;
            if (!compact) GUILayout.BeginHorizontal();
            ActionButton($"Lager erweitern · {simulation.Rules.progression.storagePrice * simulation.State.storageLevel} Taler", "storage");
            ActionButton($"Gelände erweitern · {simulation.Rules.progression.landPrice * simulation.State.landLevel} Taler", "land");
            if (!compact) GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label(new GUIContent(" Futter: " + simulation.State.feed, feedIcon, "Vorrat zum Füttern deiner Tiere"), GUILayout.Width(RowLabelWidth));
            ActionButton("1 Futter verkaufen", "sell", "feed", count: 1); GUILayout.EndHorizontal();
            foreach (var item in simulation.State.stock.Where(s => s.count > 0).ToArray())
            {
                GUILayout.BeginHorizontal(); GUILayout.Label(simulation.ItemName(item.id) + ": " + item.count, GUILayout.Width(RowLabelWidth));
                ActionButton("1 verkaufen", "sell", item.id, count: 1); GUILayout.EndHorizontal();
            }
        }

        void MarketPanel()
        {
            if (!cloudConnected) { GUILayout.Label("Flohmarkt ab Level 26: im Online-Reiter mit deinem Server verbinden."); return; }
            GUILayout.Label("Ware wählen, Menge und Gesamtpreis eingeben. Gebühren: " + simulation.Rules.progression.listingFee + " Taler. Eingestellte Waren werden reserviert.");
            var items = new[] { "feed" }.Concat(simulation.State.stock.Where(s => s.count > 0).Select(s => s.id)).ToArray();
            marketSelection = Math.Min(marketSelection, items.Length - 1);
            marketSelection = GUILayout.SelectionGrid(marketSelection, items.Select(simulation.ItemName).ToArray(), 4);
            marketItem = items[marketSelection];
            GUILayout.BeginHorizontal(); GUILayout.Label("Menge", GUILayout.Width(80));
            marketCount = GUILayout.TextField(marketCount, 6, GUILayout.Width(100)); GUILayout.Label("Gesamtpreis", GUILayout.Width(150)); marketPrice = GUILayout.TextField(marketPrice, 8, GUILayout.Width(150));
            if (int.TryParse(marketCount, out int count) && int.TryParse(marketPrice, out int price)) ActionButton("Anbieten", "list", marketItem, count: count, price: price);
            else GUILayout.Label("Menge und Preis als ganze Zahlen eingeben.", mutedStyle);
            GUILayout.EndHorizontal();
            foreach (var listing in cloud.market)
            {
                GUILayout.BeginHorizontal(); GUILayout.Label($"{listing.seller}: {listing.count} {simulation.ItemName(listing.itemId)} · {listing.price} Taler", GUILayout.Width(RowLabelWidth));
                ActionButton(listing.seller == cloud.playerId ? "Zurücknehmen" : "Kaufen", listing.seller == cloud.playerId ? "cancel-listing" : "buy-listing", listing.id); GUILayout.EndHorizontal();
            }
        }

        void GuildPanel()
        {
            if (!cloudConnected) { GUILayout.Label("Zoo-Verbund ab Level 25: im Online-Reiter verbinden. Bis zu 30 Mitglieder, wöchentliche Artenschutz-Aufgabe und Rangliste."); return; }
            var own = cloud.guilds.FirstOrDefault(g => g.id == cloud.guildId);
            if (own == null)
            {
                guildName = GUILayout.TextField(guildName, 32); ActionButton("Verbund gründen", "guild-create", guildName);
                foreach (var guild in cloud.guilds)
                {
                    GUILayout.BeginHorizontal(); GUILayout.Label(guild.name + " · " + guild.members.Length + "/30", GUILayout.Width(RowLabelWidth));
                    ActionButton("Beitreten", "guild-join", guild.id); GUILayout.EndHorizontal();
                }
                return;
            }
            GUILayout.Label($"{own.name} · Wochenziel {own.members.Sum(m => m.contribution)}/{simulation.Rules.progression.guildGoal} Futter · neue Woche montags 00:00 UTC");
            GUILayout.BeginHorizontal(); ActionButton("5 Futter spenden", "guild-donate", count: 5); ActionButton("Wochenbelohnung", "guild-claim"); ActionButton("Austreten", "guild-leave"); GUILayout.EndHorizontal();
            foreach (var member in own.members.OrderByDescending(m => m.contribution)) GUILayout.Label(member.playerId + ": " + member.contribution + " Punkte");
        }
    }
}
