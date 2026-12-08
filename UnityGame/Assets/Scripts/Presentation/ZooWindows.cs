using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        sealed class ZooWindow
        {
            public int Id, SpeciesIndex = -1, SelectedAnimal = -1, VisibleAnimals = -1, VisibleLevel = -1;
            public int PreviewFrames;
            public ZooPlace Place;
            public Rect Bounds;
            public bool Minimized;
            public bool PreviewInitialized;
            public Vector3 PreviewFocus;
            public Vector2 Scroll;
            public Transform PreviewRoot;
            public Camera PreviewCamera;
            public RenderTexture Texture;
            public Texture2D Photo;
            public NatureEntry Media;
            public UnityEngine.Video.VideoPlayer Video;
            public bool VideoRequested, VideoFailed, PhotoZoom;
            public Transform[] SourceParts, CopyParts;
            public readonly List<AnimalMotion> Animals = new List<AnimalMotion>();
            public float Angle, ShownAngle;
        }
        readonly List<ZooWindow> zooWindows = new List<ZooWindow>();
        int nextFocusWindow = -1, closingWindow = -1;
        float panelWidth = 1000;
        float RowLabelWidth => Mathf.Max(160, panelWidth - 210);

        ZooWindow OpenZooWindow(ZooPlace place, int speciesIndex = -1)
        {
            if (place == ZooPlace.Habitat && (speciesIndex < 0 || speciesIndex >= simulation.State.habitats.Length)) return null;
            int id = place == ZooPlace.Habitat ? 100 + speciesIndex : (int)place;
            var existing = zooWindows.FirstOrDefault(w => w.Id == id);
            if (existing != null)
            {
                existing.Minimized = false; nextFocusWindow = id;
                zooWindows.Remove(existing); zooWindows.Add(existing); return existing;
            }
            if (zooWindows.Count >= 6) { SetNotice("Sechs Fenster sind geöffnet. Bitte eines schließen."); return null; }
            float width = place == ZooPlace.Habitat ? 800 : place == ZooPlace.Warehouse ? 420 : place == ZooPlace.Entrance || place == ZooPlace.Field ? 520 : 950;
            var window = new ZooWindow
            {
                Id = id, Place = place, SpeciesIndex = speciesIndex,
                Bounds = new Rect(place == ZooPlace.Habitat ? 20 : 1260 - width, 115 + zooWindows.Count * 18, width, place == ZooPlace.Habitat ? 535 : 520)
            };
            window.Bounds = ClampWindow(window.Bounds, window.Minimized);
            zooWindows.Add(window); nextFocusWindow = id;
            if (place == ZooPlace.Habitat || place == ZooPlace.Warehouse || place == ZooPlace.Entrance || place == ZooPlace.Field) EnsurePreview(window);
            return window;
        }

        string WindowTitle(ZooWindow window)
        {
            switch (window.Place)
            {
                case ZooPlace.Habitat: return simulation.Species(window.SpeciesIndex).name + " · Gehege";
                case ZooPlace.Warehouse: return "Futterlager & Waren";
                case ZooPlace.Entrance: return "Besucherkasse & Zooeingang";
                case ZooPlace.Field: return "Futterbeet";
                case ZooPlace.Production: return "Betriebe";
                case ZooPlace.Orders: return "Aufträge";
                case ZooPlace.Staff: return "Personal";
                case ZooPlace.Events: return "Ereignisse";
                case ZooPlace.Online: return "Online-Zoo";
                case ZooPlace.Market: return "Flohmarkt";
                case ZooPlace.Credits: return "Bild- und Videoquellen";
                default: return "Zoo-Verbund";
            }
        }

        Rect DisplayBounds(ZooWindow window) => new Rect(window.Bounds.x, window.Bounds.y, window.Bounds.width, window.Minimized ? 40 : window.Bounds.height);
        Rect ClampWindow(Rect bounds, bool minimized)
        {
            bounds.x = Mathf.Clamp(bounds.x, 8, 1272 - bounds.width);
            bounds.y = Mathf.Clamp(bounds.y, 100, 670 - (minimized ? 40 : bounds.height));
            return bounds;
        }

        void DrawZooWindows()
        {
            var drawn = zooWindows.ToArray();
            foreach (var window in drawn)
            {
                var displayed = GUI.Window(window.Id, DisplayBounds(window), _ => DrawZooWindow(window), "", dashboardSkin.box);
                window.Bounds.x = displayed.x; window.Bounds.y = displayed.y;
                window.Bounds = ClampWindow(window.Bounds, window.Minimized);
            }
            if (nextFocusWindow >= 0 && drawn.Any(w => w.Id == nextFocusWindow))
            { GUI.BringWindowToFront(nextFocusWindow); GUI.FocusWindow(nextFocusWindow); nextFocusWindow = -1; }
            if (closingWindow >= 0) { CloseZooWindow(closingWindow); closingWindow = -1; }
        }

        void CloseZooWindow(int id)
        {
            var window = zooWindows.FirstOrDefault(w => w.Id == id);
            if (window == null) return;
            ReleasePreview(window); zooWindows.Remove(window);
        }

        void DrawZooWindow(ZooWindow window)
        {
            float width = window.Bounds.width;
            GUI.Label(new Rect(15, 8, width - 110, 28), WindowTitle(window));
            if (GUI.Button(new Rect(width - 82, 6, 32, 27), window.Minimized ? "+" : "−")) window.Minimized = !window.Minimized;
            if (GUI.Button(new Rect(width - 43, 6, 32, 27), "×")) closingWindow = window.Id;
            GUI.DragWindow(new Rect(0, 0, width - 90, 38));
            if (window.Minimized) return;
            panelWidth = width - 40;
            if (window.Place == ZooPlace.Habitat) { DrawHabitatWindow(window); return; }
            float contentTop = 44;
            if (natureOverview != null && (window.Place == ZooPlace.Warehouse || window.Place == ZooPlace.Entrance || window.Place == ZooPlace.Field))
            {
                DrawNatureCrop(new Rect(15, 42, width - 30, 180), NatureRegion(window.Place));
                contentTop = 230;
            }
            else if (window.Texture != null)
            {
                GUI.DrawTexture(new Rect(15, 42, width - 30, 180), window.Texture, ScaleMode.ScaleToFit, false);
                contentTop = 230;
            }
            GUILayout.BeginArea(new Rect(18, contentTop, width - 36, window.Bounds.height - contentTop - 15));
            window.Scroll = GUILayout.BeginScrollView(window.Scroll);
            switch (window.Place)
            {
                case ZooPlace.Warehouse: InventoryPanel(); break;
                case ZooPlace.Entrance: EntrancePanel(); break;
                case ZooPlace.Field: FieldPanel(); break;
                case ZooPlace.Production: ProductionPanel(); break;
                case ZooPlace.Orders: OrdersPanel(); break;
                case ZooPlace.Staff: StaffPanel(); break;
                case ZooPlace.Events: EventsPanel(); break;
                case ZooPlace.Online: OnlinePanel(); break;
                case ZooPlace.Market: MarketPanel(); break;
                case ZooPlace.Guild: GuildPanel(); break;
                case ZooPlace.Credits: NatureCredits(); break;
            }
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        void DrawHabitatWindow(ZooWindow window)
        {
            int index = window.SpeciesIndex; var h = simulation.State.habitats[index]; var s = simulation.Species(index);
            var preview = new Rect(15, 44, 390, 260);
            if (window.Photo != null) DrawNatureAnimal(window, preview);
            else if (window.Texture != null) GUI.DrawTexture(preview, window.Texture, ScaleMode.StretchToFill, false);
            HandlePreviewClick(window, preview);
            GUILayout.BeginArea(new Rect(420, 47, 360, 270));
            GUILayout.Label(s.name + " · " + (window.Photo != null ? "Naturaufnahme" : window.SelectedAnimal < 0 ? "Herde" : "Tier " + (window.SelectedAnimal + 1)));
            GUILayout.Label($"{s.climate} · {h.animals}/{h.capacity} Tiere · Gehegestufe {h.level}/5", mutedStyle);
            DrawBar(GUILayoutUtility.GetRect(340, 22), h.mood / 100f, "Laune: " + h.mood + "%", Accent);
            if (h.readyAt > 0) DrawBar(GUILayoutUtility.GetRect(340, 22), TimerProgress(h.readyAt, simulation.ProductionSeconds(index)), h.readyAt <= simulation.State.lastSeen ? "Produkt ist fertig" : Remaining(h.readyAt), Gold);
            ActionButton(h.readyAt == 0 ? $"Gehege füttern · {(long)s.feedCost * h.animals} Futter" : "Produkte einsammeln", h.readyAt == 0 ? "feed" : "collect", index: index);
            string hint = simulation.CommandHint(new GameCommand { action = h.readyAt == 0 ? "feed" : "collect", index = index });
            if (!string.IsNullOrEmpty(hint) && (h.readyAt == 0 || h.readyAt <= simulation.State.lastSeen)) GUILayout.Label(hint, mutedStyle);
            ActionButton($"Tier kaufen · {(long)s.price * (h.animals + 1)} Taler", "buy", index: index);
            GUILayout.BeginHorizontal();
            if (window.Photo != null) NatureControls(window);
            else {
            if (GUILayout.Button("Herde zeigen")) window.SelectedAnimal = -1;
            if (GUILayout.Button("Ansicht drehen")) window.Angle += 45;
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(window.Photo != null ? "Referenzaufnahme · kein Livebild. Fotoklick vergrößert die Ansicht." : "Tiere in der Nahansicht anklicken, um sie einzeln zu betrachten.", mutedStyle);
            GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(18, 340, window.Bounds.width - 36, window.Bounds.height - 354));
            window.Scroll = GUILayout.BeginScrollView(window.Scroll);
            GUILayout.BeginHorizontal();
            ActionButton($"Reinigen · {simulation.Rules.progression.carePrice} Taler", "care", index: index);
            ActionButton("Spielen · 1 Futterball + Pflegekosten", "care", index: index, flag: true);
            ActionButton("Tierarzt · 1 Medizin", "treat", index: index); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            ActionButton($"Ausbauen · {simulation.Rules.progression.habitatPrice * h.level} Taler", "habitat", index: index);
            ActionButton($"Training ({simulation.AnimalLevel(index)}/10) · {simulation.Rules.progression.trainingPrice} Taler", "train", index: index); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            ActionButton(h.breedingReadyAt == 0 ? $"Züchten · {simulation.Rules.progression.breedingPrice} Taler" : h.breedingReadyAt <= simulation.State.lastSeen ? "Jungtier begrüßen" : Remaining(h.breedingReadyAt), "breed", index: index);
            ActionButton("Sofort fertig · 1 Edelstein", "speed", index: index); GUILayout.EndHorizontal();
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        void EntrancePanel()
        {
            var state = simulation.State;
            GUILayout.Label($"Besucher insgesamt: {state.visitors}");
            GUILayout.Label($"Eintritt: {simulation.Rules.ticketPrice + simulation.BuildingLevel("school")} Taler je Besucher", mutedStyle);
            DrawBar(GUILayoutUtility.GetRect(panelWidth - 20, 23), state.cash / (float)simulation.Rules.maxCash, $"Kasse: {state.cash}/{simulation.Rules.maxCash} Taler", Gold);
            ActionButton($"Kasse leeren · {state.cash} Taler", "cash");
            ActionButton("Förderverein: Tageszuschuss abholen", "daily");
            GUILayout.Label("Besucher kommen automatisch. Die Kasse regelmäßig leeren; eine Zooschule erhöht die Einnahmen.", mutedStyle);
        }

        void FieldPanel()
        {
            var state = simulation.State;
            GUILayout.Label("Kostenloses Saatgut · " + state.feed + " Futter im Lager");
            if (state.cropReadyAt > 0) DrawBar(GUILayoutUtility.GetRect(panelWidth - 20, 23), TimerProgress(state.cropReadyAt, simulation.Rules.cropSeconds), state.cropReadyAt <= state.lastSeen ? "Futter ist erntereif" : Remaining(state.cropReadyAt), Accent);
            ActionButton(state.cropReadyAt == 0 ? "Futter säen" : "Ernten · +" + simulation.Rules.harvestYield + " Futter", state.cropReadyAt == 0 ? "plant" : "harvest");
            if (GUILayout.Button(managerMode ? "Weg zum Lager markieren" : "Lager parallel öffnen")) VisitPlace(ZooPlace.Warehouse);
        }
    }
}
