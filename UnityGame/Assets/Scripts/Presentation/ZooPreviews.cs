using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        void SetPreviewLayer(Transform root)
        { foreach (var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = 31; }

        void EnsurePreview(ZooWindow window)
        {
            if (natureOverview != null) { EnsureNaturePreview(window); return; }
            if (window.Place == ZooPlace.Habitat)
            {
                var habitat = simulation.State.habitats[window.SpeciesIndex];
                if (window.Texture != null && window.VisibleAnimals == habitat.animals && window.VisibleLevel == habitat.level) return;
                int oldCount = Mathf.Max(0, window.VisibleAnimals);
                ReleasePreview(window);
                window.PreviewRoot = new GameObject("Nahansicht " + WindowTitle(window)).transform;
                window.PreviewRoot.SetParent(transform, false);
                window.PreviewRoot.localPosition = new Vector3(1000 + window.Id * 40, 0, 1000);
                BuildHabitatContent(window.SpeciesIndex, 0, window.PreviewRoot, oldCount, window.Animals);
                window.VisibleAnimals = habitat.animals; window.VisibleLevel = habitat.level;
                if (window.SelectedAnimal >= habitat.animals) window.SelectedAnimal = -1;
            }
            else
            {
                if (window.Texture != null) return;
                Transform source = window.Place == ZooPlace.Warehouse ? warehouseRoot : window.Place == ZooPlace.Entrance ? entranceRoot : fieldRoot;
                if (source == null) return;
                window.PreviewRoot = Instantiate(source.gameObject, transform).transform;
                window.PreviewRoot.position = source.position + new Vector3(1000 + window.Id * 40, 0, 1000);
                window.SourceParts = source.GetComponentsInChildren<Transform>().Where(p => p != source).ToArray();
                window.CopyParts = window.PreviewRoot.GetComponentsInChildren<Transform>().Where(p => p != window.PreviewRoot).ToArray();
            }
            SetPreviewLayer(window.PreviewRoot);
            window.Texture = new RenderTexture(window.Place == ZooPlace.Habitat ? 780 : 768, window.Place == ZooPlace.Habitat ? 520 : 256, 24);
            window.Texture.name = WindowTitle(window); window.Texture.Create();
            window.PreviewCamera = new GameObject("Nahkamera " + window.Id).AddComponent<Camera>();
            window.PreviewCamera.transform.SetParent(transform, false);
            window.PreviewCamera.enabled = false; window.PreviewCamera.orthographic = true;
            window.PreviewCamera.cullingMask = 1 << 31;
            window.PreviewCamera.clearFlags = CameraClearFlags.SolidColor;
            window.PreviewCamera.backgroundColor = new Color(.8f, .87f, .77f);
            window.PreviewCamera.targetTexture = window.Texture;
            window.PreviewCamera.aspect = window.Texture.width / (float)window.Texture.height;
            window.PreviewCamera.farClipPlane = 60;
        }

        void ReleasePreview(ZooWindow window)
        {
            if (window.Video != null) { window.Video.Stop(); Destroy(window.Video.gameObject); window.Video = null; }
            window.Photo = null;
            if (window.PreviewCamera != null) Destroy(window.PreviewCamera.gameObject);
            if (window.PreviewRoot != null) Destroy(window.PreviewRoot.gameObject);
            if (window.Texture != null) { window.Texture.Release(); Destroy(window.Texture); }
            window.Animals.Clear(); window.SourceParts = null; window.CopyParts = null;
            window.Texture = null; window.PreviewCamera = null; window.PreviewRoot = null;
            window.PreviewInitialized = false;
        }

        void LateUpdate()
        {
            if (simulation == null) return;
            foreach (var window in zooWindows)
            {
                if (natureOverview != null) { TickNatureVideo(window); continue; }
                if (window.Minimized) continue;
                if (window.Place != ZooPlace.Habitat && window.Place != ZooPlace.Warehouse && window.Place != ZooPlace.Entrance && window.Place != ZooPlace.Field) continue;
                EnsurePreview(window);
                if (window.PreviewCamera == null) continue;
                Vector3 target; float size;
                if (window.Place == ZooPlace.Habitat)
                {
                    var state = simulation.State.habitats[window.SpeciesIndex];
                    foreach (var actor in window.Animals) actor.Tick(state.readyAt > simulation.State.lastSeen, state.readyAt > 0 && state.readyAt <= simulation.State.lastSeen, state.mood < 30, reducedMotion);
                    bool individual = window.SelectedAnimal >= 0 && window.SelectedAnimal < window.Animals.Count;
                    target = individual ? window.Animals[window.SelectedAnimal].Root.position + Vector3.up * .7f : window.PreviewRoot.position + centers[0] + new Vector3(-.2f, .6f, -.3f);
                    size = individual ? 1.25f : 3.2f;
                }
                else
                {
                    for (int i = 0; i < window.SourceParts.Length; i++)
                    {
                        window.CopyParts[i].localPosition = window.SourceParts[i].localPosition;
                        window.CopyParts[i].localRotation = window.SourceParts[i].localRotation;
                        window.CopyParts[i].localScale = window.SourceParts[i].localScale;
                    }
                    var renderers = window.PreviewRoot.GetComponentsInChildren<Renderer>();
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    target = bounds.center; size = Mathf.Max(1.8f, bounds.size.y * .75f + .5f);
                }
                window.ShownAngle = reducedMotion ? window.Angle : Mathf.LerpAngle(window.ShownAngle, window.Angle, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
                window.PreviewFocus = !window.PreviewInitialized || reducedMotion ? target : Vector3.Lerp(window.PreviewFocus, target, 1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
                window.PreviewInitialized = true;
                var offset = Quaternion.Euler(0, window.ShownAngle, 0) * new Vector3(7, 5, -8);
                window.PreviewCamera.transform.position = window.PreviewFocus + offset; window.PreviewCamera.transform.LookAt(window.PreviewFocus);
                window.PreviewCamera.orthographicSize = reducedMotion ? size : Mathf.Lerp(window.PreviewCamera.orthographicSize, size, 1 - Mathf.Exp(-10 * Time.unscaledDeltaTime));
                window.PreviewCamera.Render();
                window.PreviewFrames++;
            }
        }

        void HandlePreviewClick(ZooWindow window, Rect preview)
        {
            var input = Event.current;
            if (window.Photo != null && input.type == EventType.MouseDown && input.button == 0 && preview.Contains(input.mousePosition))
            { window.PhotoZoom = !window.PhotoZoom; input.Use(); return; }
            if (input.type != EventType.MouseDown || input.button != 0 || !preview.Contains(input.mousePosition) || window.PreviewCamera == null) return;
            var normalized = new Vector3((input.mousePosition.x - preview.x) / preview.width, 1 - (input.mousePosition.y - preview.y) / preview.height, 0);
            SelectPreviewAnimal(window, normalized);
            input.Use();
        }

        void SelectPreviewAnimal(ZooWindow window, Vector3 normalized)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(window.PreviewCamera.ViewportPointToRay(normalized), out var hit, 60, 1 << 31))
                for (int i = 0; i < window.Animals.Count; i++)
                    if (hit.transform.IsChildOf(window.Animals[i].Root))
                    { window.SelectedAnimal = i; window.Animals[i].React("train"); break; }
        }
    }
}
