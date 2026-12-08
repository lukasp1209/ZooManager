using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        Vector3 overviewTarget = new Vector3(0, 0, 1), overviewShown = new Vector3(0, 0, 1);
        Vector2 worldPress, lastPan;
        ZooHotspot pressedPlace;
        bool panning;

        bool IsUiBlocked(Vector2 point) => new Rect(20, 15, 1240, 80).Contains(point) ||
            new Rect(20, 680, 1240, 105).Contains(point) || zooWindows.Any(w => DisplayBounds(w).Contains(point));

        ZooHotspot HitWorld(Vector2 screenMouse)
        {
            if (natureOverview != null) return HitNature((screenMouse - UiOffset) / UiScale);
            Physics.SyncTransforms();
            var ray = view.ScreenPointToRay(new Vector3(screenMouse.x, Screen.height - screenMouse.y, 0));
            return Physics.Raycast(ray, out var hit, 200, ~(1 << 31)) ? hit.collider.GetComponentInParent<ZooHotspot>() : null;
        }

        void HandleWorldInput(Vector2 screenMouse)
            => HandleWorldInputEvent(Event.current, screenMouse);

        void HandleWorldInputEvent(Event input, Vector2 screenMouse)
        {
            if (input.rawType == EventType.MouseDown && input.button == 0) pressedPlace = null;
            if (input.rawType == EventType.MouseUp && input.button == 0 && input.type != EventType.MouseUp) pressedPlace = null;
            if (input.rawType == EventType.MouseUp && input.button == 1) panning = false;
            var point = (screenMouse - UiOffset) / UiScale;
            if (input.type == EventType.KeyDown && input.keyCode == KeyCode.F11) { ToggleFullscreen(); input.Use(); return; }
            if (input.type == EventType.KeyDown && input.keyCode == KeyCode.Escape && zooWindows.Count > 0) { CloseZooWindow(zooWindows[zooWindows.Count - 1].Id); input.Use(); return; }
            bool blocked = IsUiBlocked(point);
            if (input.type == EventType.ScrollWheel && !blocked)
            { zoom = Mathf.Clamp(zoom + (input.delta.y < 0 ? 1 : -1), 0, ZoomSizes.Length - 1); input.Use(); }
            if (input.type == EventType.MouseDown && input.button == 1 && !blocked)
            { panning = true; lastPan = screenMouse; input.Use(); }
            if (input.type == EventType.MouseDrag && input.button == 1 && panning)
            {
                var delta = screenMouse - lastPan; lastPan = screenMouse;
                if (natureOverview != null) {
                    naturePan += delta / UiScale;
                    naturePan.x = Mathf.Clamp(naturePan.x, -MapRect.width * .4f, MapRect.width * .4f);
                    naturePan.y = Mathf.Clamp(naturePan.y, -MapRect.height * .4f, MapRect.height * .4f);
                    input.Use(); return;
                }
                Vector3 right = view.transform.right, up = view.transform.up; right.y = 0; up.y = 0;
                overviewTarget += (-right * delta.x + up * delta.y) * (view.orthographicSize * 2 / Screen.height);
                overviewTarget.x = Mathf.Clamp(overviewTarget.x, -14, 14); overviewTarget.z = Mathf.Clamp(overviewTarget.z, -14, 14);
                input.Use();
            }
            if (input.type == EventType.MouseUp && input.button == 1) panning = false;
            if (input.type == EventType.MouseDown && input.button == 0 && !blocked)
            { pressedPlace = HitWorld(screenMouse); worldPress = screenMouse; }
            if (input.type == EventType.MouseUp && input.button == 0)
            {
                if (!blocked && pressedPlace != null && (screenMouse - worldPress).sqrMagnitude < 36 && HitWorld(screenMouse) == pressedPlace)
                    OpenZooWindow(pressedPlace.Place, pressedPlace.SpeciesIndex);
                pressedPlace = null;
            }
        }

        void FocusWindowAt(Vector2 point)
        {
            var window = zooWindows.LastOrDefault(w => DisplayBounds(w).Contains(point));
            if (window == null) return;
            zooWindows.Remove(window); zooWindows.Add(window); nextFocusWindow = window.Id;
        }

        void UpdateOverviewCamera()
        {
            view.rect = new Rect(0, 0, 1, 1);
            overviewShown = reducedMotion ? overviewTarget : Vector3.Lerp(overviewShown, overviewTarget, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
            view.transform.position = overviewShown + new Vector3(17, 22, -25); view.transform.LookAt(overviewShown);
        }

        void ToggleFullscreen()
        {
            bool fullscreen = !Screen.fullScreen;
            if (fullscreen) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            SetNotice(fullscreen ? "Vollbild · F11 wechselt zurück zum Fenster." : "Fenstermodus · F11 öffnet das Vollbild.");
        }
    }
}
