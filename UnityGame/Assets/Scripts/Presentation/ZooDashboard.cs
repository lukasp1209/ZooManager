using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        bool reducedMotion;
        int selectedIndex;
        GUISkin dashboardSkin;
        GUIStyle selectedStyle, mutedStyle;
        readonly List<Texture2D> uiTextures = new List<Texture2D>();
        static readonly Color Ink = new Color(.12f, .22f, .17f), Accent = new Color(.19f, .43f, .3f), Gold = new Color(.95f, .72f, .27f);
        Rect MapRect => new Rect(-UiOffset.x / UiScale, -UiOffset.y / UiScale, Screen.width / UiScale, Screen.height / UiScale);
        float UiScale => Mathf.Min(Screen.width / 1280f, Screen.height / 800f);
        Vector2 UiOffset => new Vector2((Screen.width - 1280 * UiScale) / 2, (Screen.height - 800 * UiScale) / 2);

        Texture2D UiTexture(Color color)
        {
            var texture = new Texture2D(1, 1); texture.SetPixel(0, 0, color); texture.Apply();
            uiTextures.Add(texture); return texture;
        }

        void PrepareSkin()
        {
            if (dashboardSkin != null) return;
            PrepareResourceIcons();
            dashboardSkin = Instantiate(GUI.skin);
            dashboardSkin.label.fontSize = 17; dashboardSkin.label.wordWrap = true; dashboardSkin.label.normal.textColor = Ink;
            foreach (var state in new[] { dashboardSkin.toggle.normal, dashboardSkin.toggle.onNormal, dashboardSkin.toggle.hover, dashboardSkin.toggle.onHover, dashboardSkin.toggle.active, dashboardSkin.toggle.onActive, dashboardSkin.toggle.focused, dashboardSkin.toggle.onFocused }) state.textColor = Ink;
            dashboardSkin.box.normal.background = UiTexture(new Color(.96f, .96f, .9f));
            dashboardSkin.box.padding = new RectOffset(12, 12, 10, 10);
            dashboardSkin.button.fontSize = 16; dashboardSkin.button.wordWrap = true;
            dashboardSkin.button.padding = new RectOffset(10, 10, 7, 7);
            dashboardSkin.button.normal.background = UiTexture(Accent); dashboardSkin.button.normal.textColor = Color.white;
            dashboardSkin.button.hover.background = UiTexture(new Color(.26f, .55f, .37f)); dashboardSkin.button.hover.textColor = Color.white;
            dashboardSkin.button.active.background = UiTexture(new Color(.12f, .32f, .22f)); dashboardSkin.button.active.textColor = Color.white;
            dashboardSkin.button.focused.background = dashboardSkin.button.hover.background; dashboardSkin.button.focused.textColor = Color.white;
            selectedStyle = new GUIStyle(dashboardSkin.button); selectedStyle.normal.background = UiTexture(Gold); selectedStyle.normal.textColor = Ink;
            mutedStyle = new GUIStyle(dashboardSkin.label) { fontSize = 15 }; mutedStyle.normal.textColor = new Color(.32f, .4f, .35f);
        }

        void ChangePage(int delta)
        {
            int count = (simulation.State.habitats.Length + 2) / 3;
            page = (page + delta + count) % count; selectedIndex = page * 3; popups.Clear();
            hasDestination = false;
            if (navigationLine != null) navigationLine.enabled = false;
            RefreshHabitats();
        }

        int ReadyCount(string title)
        {
            var s = simulation.State;
            switch (title)
            {
                case "Zoo": return s.habitats.Count(h => h.readyAt > 0 && h.readyAt <= s.lastSeen || h.breedingReadyAt > 0 && h.breedingReadyAt <= s.lastSeen);
                case "Betriebe": return s.jobs.Count(j => j.readyAt <= s.lastSeen);
                case "Aufträge": return simulation.Rules.orders.Count(o => string.IsNullOrEmpty(simulation.CommandHint(new GameCommand { action = "deliver", key = o.id })));
                case "Ereignisse": return simulation.ActiveEvents(s.lastSeen).Count(e => string.IsNullOrEmpty(simulation.CommandHint(new GameCommand { action = "event", key = e.id })));
                default: return 0;
            }
        }

        float TimerProgress(double until, double seconds) => Mathf.Clamp01(1 - (float)((until - simulation.State.lastSeen) / Math.Max(1, seconds)));
        void DrawBar(Rect rect, float progress, string label, Color color)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.82f, .86f, .8f); GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color; GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 4, rect.width * Mathf.Clamp01(progress), 4), Texture2D.whiteTexture);
            GUI.color = previous; GUI.Label(rect, label, mutedStyle);
        }

        Vector2 UiPoint(Vector3 world)
        {
            if (natureOverview != null && !managerMode) {
                ZooPlace place = world.z < -5 ? world.x > 0 ? ZooPlace.Entrance : ZooPlace.Field : ZooPlace.Habitat;
                int slot = world.x < -3 ? 0 : world.x > 3 ? 2 : 1;
                return NaturePoint(NatureAnchor(place, slot)) - Vector2.up * world.y * 8;
            }
            var point = view.WorldToScreenPoint(world);
            return (new Vector2(point.x, Screen.height - point.y) - UiOffset) / UiScale;
        }

    }
}
