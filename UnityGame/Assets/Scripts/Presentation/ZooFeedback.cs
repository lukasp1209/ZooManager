using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        struct FeedbackSnapshot
        {
            public readonly int Coins, Feed, Xp, Gems, Level;
            public FeedbackSnapshot(ZooSimulation game) { Coins = game.State.coins; Feed = game.State.feed; Xp = game.State.xp; Gems = game.State.gems; Level = game.Level; }
        }
        sealed class RewardPopup { public Vector3 Position; public string Text; public float Started; }
        readonly List<RewardPopup> popups = new List<RewardPopup>();
        float noticeUntil, gardenReactionAt = -100, lastSavedAt = -1;
        bool noticeError, saveProblem;
        const string SaveFailureText = "Speichern fehlgeschlagen. Bitte freien Speicher und Zugriffsrechte prüfen.";

        void SetNotice(string text, bool error = false)
        { message = text; noticeError = error; noticeUntil = Time.unscaledTime + (error ? 10 : 6); }

        void ShowSuccess(GameCommand command, FeedbackSnapshot before)
        {
            var state = simulation.State;
            string title;
            switch (command.action)
            {
                case "feed": title = "Mahlzeit! Die Tiere fressen."; break;
                case "collect": title = "Produkte eingesammelt!"; break;
                case "plant": title = "Frisches Futter wächst."; break;
                case "harvest": title = "Ernte im Lager!"; break;
                case "cash": title = "Danke für euren Besuch!"; break;
                case "care": title = command.flag ? "Spielzeit!" : "Frisch geputzt!"; break;
                case "train": title = "Gut gemacht! Training abgeschlossen."; break;
                case "treat": title = "Dr. Pfote hat sich gekümmert."; break;
                case "buy": title = "Willkommen im Zoo!"; break;
                case "breed": title = state.habitats[command.index].breedingReadyAt == 0 ? "Willkommen, kleiner Nachwuchs!" : "Ein Jungtier ist unterwegs."; break;
                case "deliver": title = "Auftrag geliefert!"; break;
                case "produce": title = "Produktion eingereiht."; break;
                case "job": title = "Waren abgeholt!"; break;
                case "event": title = "Ereignis abgeschlossen!"; break;
                case "daily": title = "Dein Förderverein unterstützt dich."; break;
                case "habitat": title = "Mehr Platz für deine Tiere!"; break;
                case "storage": title = "Das Lager ist jetzt größer!"; break;
                case "build": title = "Gebäude bereit!"; break;
                case "speed": title = "Produktion fertig – jetzt einsammeln."; break;
                case "buy-listing": title = "Einkauf geliefert!"; break;
                case "list": title = "Dein Angebot steht auf dem Flohmarkt."; break;
                case "cancel-listing": title = "Waren wieder im Lager."; break;
                default: title = "Erledigt!"; break;
            }
            var rewards = new List<string>();
            if (state.coins > before.Coins) rewards.Add("+" + (state.coins - before.Coins) + " Taler");
            if (state.feed > before.Feed) rewards.Add("+" + (state.feed - before.Feed) + " Futter");
            if (state.xp > before.Xp) rewards.Add("+" + (state.xp - before.Xp) + " XP");
            if (state.gems > before.Gems) rewards.Add("+" + (state.gems - before.Gems) + " Edelsteine");
            if (simulation.Level > before.Level) title = "Level " + simulation.Level + " erreicht! " + title;
            SetNotice(title + (rewards.Count > 0 ? "  " + string.Join(" · ", rewards) : ""));
            foreach (var actor in animalMotions.Where(a => a.SpeciesIndex == command.index)) actor.React(command.action);
            foreach (var window in zooWindows.Where(w => w.Place == ZooPlace.Habitat && w.SpeciesIndex == command.index))
                foreach (var actor in window.Animals) actor.React(command.action);
            if (command.action == "harvest" || command.action == "sell" || command.action == "storage") warehouseReactionAt = Time.unscaledTime;
            if (command.action == "cash") entranceReactionAt = Time.unscaledTime;
            if (command.action == "cash" || command.action == "event" || command.action == "deliver") foreach (var visitor in visitors) visitor.Cheer();
            if (command.action == "plant" || command.action == "harvest") gardenReactionAt = Time.unscaledTime;
            if (reducedMotion) return;
            Vector3 position = command.action == "plant" || command.action == "harvest" ? new Vector3(-7, 1, -7) : command.action == "cash" ? new Vector3(5, 2, -8) : new Vector3(0, 1, 0);
            if (new[] { "feed", "collect", "care", "train", "treat", "buy", "breed", "habitat", "speed" }.Contains(command.action) && command.index / 3 == page)
                position = centers[command.index % 3] + Vector3.up * 1.8f;
            if (popups.Count >= 8) popups.RemoveAt(0);
            popups.Add(new RewardPopup { Position = position, Text = rewards.Count > 0 ? string.Join("  ", rewards) : title, Started = Time.unscaledTime });
        }

        void UpdateGarden()
        {
            var state = simulation.State;
            float growth = state.cropReadyAt == 0 ? .08f : Mathf.Lerp(.15f, 1, TimerProgress(state.cropReadyAt, simulation.Rules.cropSeconds));
            for (int i = 0; i < plants.Count; i++)
            {
                float sway = reducedMotion ? 0 : Mathf.Sin(Time.unscaledTime * 2 + i) * 4;
                float bounce = reducedMotion ? 0 : Mathf.Max(0, 1 - (Time.unscaledTime - gardenReactionAt) / .7f) * Mathf.Abs(Mathf.Sin((Time.unscaledTime - gardenReactionAt) * 10)) * .2f;
                plants[i].localScale = new Vector3(.5f, .6f + bounce, .5f) * growth;
                plants[i].localRotation = Quaternion.Euler(0, 0, sway);
            }
        }

        void DrawPopups()
        {
            popups.RemoveAll(p => Time.unscaledTime - p.Started > 2.2f);
            if (reducedMotion) return;
            for (int i = 0; i < popups.Count; i++)
            {
                var popup = popups[i];
                float age = Time.unscaledTime - popup.Started;
                var point = UiPoint(popup.Position + Vector3.up * age * .35f);
                point.y -= popups.Take(i).Count(p => (p.Position - popup.Position).sqrMagnitude < 4) * 32;
                if (!MapRect.Contains(point)) continue;
                Color previous = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(2.2f - age));
                float width = Mathf.Clamp(mutedStyle.CalcSize(new GUIContent(popup.Text)).x + 24, 160, 400);
                GUI.Box(new Rect(point.x - width / 2, point.y - 14, width, 30), "");
                GUI.Label(new Rect(point.x - width / 2 + 10, point.y - 12, width - 20, 28), popup.Text, mutedStyle); GUI.color = previous;
            }
        }

        void DrawFooter()
        {
            GUI.Box(new Rect(20, 740, 1240, 45), "");
            string text = !cloudConnected && saveProblem ? SaveFailureText : !cloudConnected && savingBlocked ? "Gast-Zoo: Änderungen werden nicht gespeichert. Dein ursprünglicher Spielstand bleibt erhalten." :
                !string.IsNullOrEmpty(GUI.tooltip) ? GUI.tooltip :
                mustSync ? "Verbindung unterbrochen: Im Online-Reiter den Status abgleichen." :
                cloudBusy ? "Deine Anfrage läuft. Bitte kurz warten …" : Time.unscaledTime < noticeUntil ? message : NextTip();
            Color previous = GUI.contentColor;
            if ((noticeError && Time.unscaledTime < noticeUntil) || saveProblem) GUI.contentColor = new Color(.65f, .16f, .1f);
            GUI.Label(new Rect(32, 747, 1210, 35), text); GUI.contentColor = previous;
        }

        string NextTip()
        {
            var s = simulation.State;
            if (simulation.StorageUsed >= simulation.StorageCapacity) return "Lager voll? Im Lager-Reiter Waren verkaufen oder Platz ausbauen.";
            if (ReadyCount("Zoo") > 0) return "Fertige Produkte warten auf dich. Ein Gehege anklicken und in der Nahansicht abholen.";
            if (ReadyCount("Betriebe") > 0) return "In den Betrieben sind Waren fertig. Jetzt abholen.";
            if (s.feed < 2) return s.cropReadyAt == 0 ? "Nächster Schritt: kostenlos Futter säen, anschließend ernten." : "Dein Futter wächst. Nach Ablauf der Zeit ernten.";
            if (s.habitats.Any(h => h.animals > 0 && h.readyAt == 0)) return "Nächster Schritt: ein hungriges Tier auswählen und füttern.";
            if (ReadyCount("Aufträge") > 0) return "Du hast genug Waren für einen Auftrag. Schau am Auftragsbrett vorbei.";
            return "Gehege, Kasse, Lager und Futterbeet anklicken. Fenster am Titel verschieben; F11: Vollbild, Esc: Fenster schließen.";
        }

        string ActionHint(GameCommand command)
        {
            if (!cloudConnected || !new[] { "list", "buy-listing", "cancel-listing", "guild-create", "guild-join", "guild-leave", "guild-donate", "guild-claim" }.Contains(command.action)) return simulation.CommandHint(command);
            var p = simulation.Rules.progression; var state = simulation.State;
            var own = cloud.guilds.FirstOrDefault(g => g.id == cloud.guildId);
            var listing = cloud.market.FirstOrDefault(l => l.id == command.key);
            switch (command.action)
            {
                case "list":
                    if (simulation.Level < p.marketLevel) return "Flohmarkt ab Zoo-Level " + p.marketLevel + ".";
                    if (command.count < 1 || command.count > 1000 || command.price < 1 || command.price > 1000000) return "Menge: 1–1.000, Gesamtpreis: 1–1.000.000 Taler.";
                    if (simulation.Amount(command.key) < command.count) return "Nicht genug Waren im Lager.";
                    if (state.coins < p.listingFee) return "Nicht genug Taler für die Angebotsgebühr.";
                    return cloud.market.Count(l => l.seller == cloud.playerId) >= 10 ? "Bereits zehn eigene Angebote aktiv." : "";
                case "buy-listing":
                    if (simulation.Level < p.marketLevel) return "Flohmarkt ab Zoo-Level " + p.marketLevel + ".";
                    if (listing == null) return "Angebot nicht mehr verfügbar. Status aktualisieren.";
                    if (!simulation.HasRoom(listing.count)) return "Nicht genug Lagerplatz für diese Lieferung.";
                    return state.coins < listing.price ? "Nicht genug Taler für diesen Einkauf." : "";
                case "cancel-listing": return listing == null ? "Angebot nicht mehr verfügbar." : !simulation.HasRoom(listing.count) ? "Für die Rücknahme fehlt Lagerplatz." : "";
                case "guild-create": case "guild-join":
                    if (simulation.Level < p.guildLevel) return "Zoo-Verbund ab Level " + p.guildLevel + ".";
                    if (own != null) return "Du gehörst bereits zu einem Verbund.";
                    if (command.action == "guild-create") return string.IsNullOrWhiteSpace(command.key) || command.key.Trim().Length < 3 ? "Ein Verbundname braucht mindestens drei Zeichen." : "";
                    var target = cloud.guilds.FirstOrDefault(g => g.id == command.key);
                    return target == null || target.members.Length >= 30 ? "Dieser Verbund hat keinen freien Platz." : "";
                case "guild-leave": return own == null ? "Du gehörst keinem Verbund an." : "";
                case "guild-donate": return own == null ? "Zuerst einem Verbund beitreten." : state.feed < command.count ? "Nicht genug Futter für diese Spende." : "";
                case "guild-claim":
                    if (own == null) return "Zuerst einem Verbund beitreten.";
                    if (cloud.rewardWeek == own.week) return "Wochenbelohnung bereits abgeholt.";
                    if (!own.members.Any(m => m.playerId == cloud.playerId && m.contribution > 0)) return "Erst selbst Futter zum Wochenziel beitragen.";
                    return own.members.Sum(m => m.contribution) < p.guildGoal ? "Das gemeinsame Wochenziel ist noch nicht erreicht." : "";
                default: return "";
            }
        }
    }
}
