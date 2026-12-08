using System;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Event.current.type == EventType.Repaint) smokeGuiFrames++;
#endif
            Vector2 screenMouse = Event.current.mousePosition;
            PrepareSkin(); GUI.skin = dashboardSkin;
            GUI.matrix = Matrix4x4.TRS(new Vector3(UiOffset.x, UiOffset.y, 0), Quaternion.identity, Vector3.one * UiScale);
            DrawNatureOverview();
            GUI.Box(new Rect(20, 15, 1240, 80), "");
            string owner = cloudConnected ? cloud.playerId.Length > 18 ? cloud.playerId.Substring(0, 18) + "…" : cloud.playerId : "Mein Zoo";
            GUI.Label(new Rect(35, 22, 340, 28), "ZOO RUMMEL · " + owner);
            if (simulation == null) { GUI.Label(new Rect(35, 110, 1200, 100), message); return; }
            var state = simulation.State;
            ResourceBadge(new Rect(35, 55, 155, 30), coinIcon, $"{state.coins} Taler", "Taler: Tiere und Gebäude kaufen, Gehege pflegen und ausbauen.");
            ResourceBadge(new Rect(195, 55, 145, 30), feedIcon, $"{state.feed} Futter", "Futter: Tiere versorgen. Im Futterbeet kostenlos säen und ernten.");
            GUI.Label(new Rect(345, 55, 495, 30), $"{state.gems} Edelsteine     {state.conservation} Artenschutz     Lager {simulation.StorageUsed}/{simulation.StorageCapacity}");
            DrawBar(new Rect(650, 25, 235, 21), simulation.Level == 100 ? 1 : (state.xp % simulation.Rules.progression.xpPerLevel) / (float)simulation.Rules.progression.xpPerLevel, "Zoo-Level " + simulation.Level, Gold);
            GUI.Label(new Rect(900, 23, 160, 30), cloudConnected ? cloudBusy ? "Wird aktualisiert …" : "Online verbunden" : savingBlocked ? "Gast-Zoo" : saveProblem ? "Speichern fehlgeschlagen" : "Lokal gespeichert", mutedStyle);
            if (GUI.Button(new Rect(1070, 25, 175, 27), reducedMotion ? "Bewegung: reduziert" : "Bewegung: normal"))
            {
                reducedMotion = !reducedMotion; PlayerPrefs.SetInt("ZooRummel.ReducedMotion", reducedMotion ? 1 : 0); PlayerPrefs.Save();
                SetNotice(reducedMotion ? "Weniger Bewegung eingeschaltet." : "Animationen wieder eingeschaltet.");
            }
            if (GUI.Button(new Rect(1070, 59, 175, 27), Screen.fullScreen ? "Fenstermodus · F11" : "Vollbild · F11")) ToggleFullscreen();
            if (GUI.Button(new Rect(380, 23, 40, 28), "◀")) ChangePage(-1);
            GUI.Label(new Rect(430, 25, 150, 26), $"Bereich {page + 1}/{(state.habitats.Length + 2) / 3}");
            if (GUI.Button(new Rect(585, 23, 40, 28), "▶")) ChangePage(1);
            if (GUI.Button(new Rect(850, 59, 38, 27), "−")) { if (managerMode) managerDistance = Mathf.Min(7, managerDistance + .5f); else zoom = Math.Max(0, zoom - 1); }
            if (GUI.Button(new Rect(893, 59, 125, 27), managerMode ? "Karte · M" : "Rundgang · M")) SetManagerMode(!managerMode);
            if (GUI.Button(new Rect(1023, 59, 38, 27), "+")) { if (managerMode) managerDistance = Mathf.Max(2.5f, managerDistance - .5f); else zoom = Math.Min(ZoomSizes.Length - 1, zoom + 1); }
            DrawManagerHud();
            DrawPlaceSigns(); DrawPopups();
            GUI.Box(new Rect(20, 680, 1240, 50), "");
            GUILayout.BeginArea(new Rect(29, 687, 1222, 36)); GUILayout.BeginHorizontal();
            DockButton("Kasse", ZooPlace.Entrance); DockButton("Lager", ZooPlace.Warehouse); DockButton("Futter", ZooPlace.Field);
            DockButton("Betriebe", ZooPlace.Production, ReadyCount("Betriebe")); DockButton("Aufträge", ZooPlace.Orders, ReadyCount("Aufträge"));
            DockButton("Personal", ZooPlace.Staff); DockButton("Ereignisse", ZooPlace.Events, ReadyCount("Ereignisse"));
            DockButton("Online", ZooPlace.Online); DockButton("Handel", ZooPlace.Market); DockButton("Verbund", ZooPlace.Guild);
            DockButton("Quellen", ZooPlace.Credits);
            GUILayout.EndHorizontal(); GUILayout.EndArea();
            if (Event.current.type == EventType.MouseDown) FocusWindowAt((screenMouse - UiOffset) / UiScale);
            DrawZooWindows();
            HandleWorldInput(screenMouse);
            DrawFooter();
        }

        void DockButton(string title, ZooPlace place, int ready = 0)
        {
            if (GUILayout.Button(title + (ready > 0 ? " (" + ready + ")" : ""), GUILayout.Height(35))) VisitPlace(place);
        }

        void DrawPlaceSigns()
        {
            for (int i = 0; i < 3; i++)
            {
                int index = page * 3 + i; if (index >= simulation.State.habitats.Length) break;
                var habitat = simulation.State.habitats[index];
                DrawPlaceSign(simulation.Species(index).name + (habitat.readyAt > 0 && habitat.readyAt <= simulation.State.lastSeen ? " · Fertig!" : ""), centers[i] + Vector3.up * 2.8f, ZooPlace.Habitat, index);
            }
            DrawPlaceSign("Besucherkasse", new Vector3(5, 2.7f, -8), ZooPlace.Entrance);
            DrawPlaceSign("Lager", warehouseRoot.position + Vector3.up * 3.1f, ZooPlace.Warehouse);
            DrawPlaceSign("Futterbeet", new Vector3(-7, 1, -7), ZooPlace.Field);
        }

        void DrawPlaceSign(string title, Vector3 position, ZooPlace place, int index = -1)
        {
            if (managerMode) {
                position = StationPoint(place, index) + Vector3.up * 2.5f;
                if (view.WorldToScreenPoint(position).z <= 0) return;
            }
            var point = natureOverview != null && !managerMode ? NaturePoint(NatureAnchor(place, index)) : UiPoint(position);
            float width = Mathf.Clamp(dashboardSkin.button.CalcSize(new GUIContent(title)).x + 16, 90, 190);
            var bounds = new Rect(point.x - width / 2, point.y - 16, width, 32);
            if (!MapRect.Contains(point) || IsUiBlocked(point) || zooWindows.Any(w => DisplayBounds(w).Overlaps(bounds))) return;
            if (GUI.Button(bounds, new GUIContent(title, managerMode ? "In der Nähe öffnen; sonst Weg markieren" : "Anklicken: " + title + " öffnen"))) VisitPlace(place, index);
        }
    }
}
