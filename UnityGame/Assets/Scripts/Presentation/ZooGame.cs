using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame : MonoBehaviour
    {
        ZooSimulation simulation;
        Camera view;
        string message = "Willkommen! Säe Futter und versorge deine Tiere.", savePath;
        bool savingBlocked;
        float nextSave;
        int zoom = 1;
        int page;
        readonly List<VisitorMotion> visitors = new List<VisitorMotion>();
        readonly List<AnimalMotion> animalMotions = new List<AnimalMotion>();
        readonly List<Transform> plants = new List<Transform>();
        readonly Transform[] habitatRoots = new Transform[3];
        readonly int[] visibleSpecies = { -1, -1, -1 }, visibleAnimals = new int[3], visibleLevels = new int[3];

        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        static readonly float[] ZoomSizes = { 18f, 13f, 8f };
        static readonly Color Green = new Color(.32f, .56f, .32f);
        readonly Vector3[] centers = { new Vector3(-7, 0, 3), new Vector3(0, 0, 3), new Vector3(7, 0, 3) };
        double Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<ZooGame>() == null) new GameObject("Zoo Rummel").AddComponent<ZooGame>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            reducedMotion = PlayerPrefs.GetInt("ZooRummel.ReducedMotion", 0) != 0;
            savePath = Path.Combine(Application.persistentDataPath, "zoo-rummel-v1.json");
            bool smoke = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "-zoo-smoke") >= 0;
            if (smoke)
            {
                smokeFolder = Path.Combine(Application.temporaryCachePath, "ZooRummelSmoke", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(smokeFolder); savePath = Path.Combine(smokeFolder, "save.json");
                Application.logMessageReceived += RecordSmokeError;
            }
#endif
            if (!Application.isEditor && !smoke) Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            try
            {
                var asset = Resources.Load<TextAsset>("rules");
                if (asset == null) throw new InvalidDataException("rules.json fehlt.");
                var rules = JsonUtility.FromJson<GameRules>(asset.text);
                rules.Validate();
                GameState loaded = null;
                try
                {
                    loaded = SaveStore.Load(savePath, JsonUtility.FromJson<GameState>,
                        state => { _ = new ZooSimulation(rules, Now, state); });
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
                {
                    // Preserve unreadable saves; a temporary new zoo must never overwrite them.
                    savingBlocked = true;
                    message = "Spielstand nicht lesbar. Gast-Zoo geöffnet; Original bleibt erhalten.";
                    Debug.LogWarning(ex);
                }
                simulation = new ZooSimulation(rules, Now, loaded);
                BuildWorld();
                LoadNature();
                BuildManagerWalk();
                Save();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (smoke) StartCoroutine(RunUxSmoke());
#endif
            }
            catch (Exception ex)
            {
                simulation = null;
                savingBlocked = true;
                message = "Start fehlgeschlagen: " + ex.Message;
                Debug.LogException(ex);
            }
        }

        void BuildWorld()
        {
            if (Camera.main != null) Camera.main.gameObject.SetActive(false);
            view = new GameObject("Isometrische Kamera").AddComponent<Camera>();
            view.transform.SetParent(transform);
            view.tag = "MainCamera";
            view.orthographic = true;
            view.rect = new Rect(0, 0, 1, 1);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.cullingMask = ~(1 << 31);
            view.orthographicSize = ZoomSizes[zoom];
            view.backgroundColor = new Color(.69f, .85f, .87f);
            view.transform.position = new Vector3(17, 22, -25);
            view.transform.LookAt(new Vector3(0, 0, 2.5f));
            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(transform);
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientLight = new Color(.65f, .7f, .6f);
            Shape("Wiese", PrimitiveType.Cube, new Vector3(0, -.3f, 0), new Vector3(28, .5f, 24), Green);
            Shape("Hauptweg", PrimitiveType.Cube, new Vector3(0, .01f, -3), new Vector3(24, .12f, 2), new Color(.87f, .76f, .55f));
            Shape("Eingangsweg", PrimitiveType.Cube, new Vector3(0, .01f, -7), new Vector3(2, .12f, 7), new Color(.87f, .76f, .55f));
            RefreshHabitats();
            fieldRoot = new GameObject("Futterbeet").transform; fieldRoot.SetParent(transform, false);
            AttachHotspot(fieldRoot, ZooPlace.Field);
            Shape("Futterbeet", PrimitiveType.Cube, new Vector3(-7, .05f, -7), new Vector3(5, .2f, 3), new Color(.34f, .22f, .13f), fieldRoot);
            for (int i = 0; i < 12; i++)
                plants.Add(Shape("Futterpflanze", PrimitiveType.Sphere, new Vector3(-9 + (i % 4) * 1.2f, .35f, -8 + i / 4), new Vector3(.5f, .6f, .5f), new Color(.55f, .76f, .22f), fieldRoot).transform);
            BuildEntranceAndWarehouse();
            for (int i = 0; i < 8; i++)
            {
                float x = i < 4 ? -12 : 12;
                float z = (i % 4) * 5 - 8;
                Shape("Baumstamm", PrimitiveType.Cylinder, new Vector3(x, 1, z), new Vector3(.35f, 1, .35f), new Color(.43f, .28f, .15f));
                Shape("Baumkrone", PrimitiveType.Sphere, new Vector3(x, 2.5f, z), new Vector3(2.2f, 2.7f, 2.2f), new Color(.2f, .43f, .25f));
            }
            // shortcut: fixed visitor route for the graybox; add pathfinding when paths become editable.
            for (int i = 0; i < 20; i++)
            {
                var person = new GameObject("Besucher " + (i + 1)).transform;
                person.SetParent(transform);
                Shape("Körper", PrimitiveType.Capsule, new Vector3(0, .6f, 0), new Vector3(.38f, .5f, .38f), Color.HSVToRGB(i / 20f, .6f, .9f), person);
                Shape("Kopf", PrimitiveType.Sphere, new Vector3(0, 1.25f, 0), Vector3.one * .36f, new Color(.93f, .72f, .53f), person);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape("Bein", PrimitiveType.Capsule, new Vector3(side * .1f, .25f, 0), new Vector3(.13f, .25f, .13f), new Color(.2f, .25f, .35f), person);
                    Shape("Arm", PrimitiveType.Capsule, new Vector3(side * .25f, .8f, 0), new Vector3(.13f, .3f, .13f), new Color(.93f, .72f, .53f), person);
                }
                visitors.Add(new VisitorMotion(person, i));
            }
        }

        void RefreshHabitats()
        {
            for (int i = 0; i < centers.Length; i++)
            {
                var c = centers[i];
                int speciesIndex = page * 3 + i;
                int shown = speciesIndex < simulation.Rules.species.Length ? speciesIndex : -1;
                if (shown == visibleSpecies[i] && shown >= 0 && visibleAnimals[i] == simulation.State.habitats[shown].animals && visibleLevels[i] == simulation.State.habitats[shown].level) continue;
                int oldCount = visibleSpecies[i] == shown ? visibleAnimals[i] : 0;
                if (habitatRoots[i] != null) { habitatRoots[i].gameObject.SetActive(false); Destroy(habitatRoots[i].gameObject); }
                int slot = i;
                animalMotions.RemoveAll(m => m.Slot == slot);
                visibleSpecies[i] = shown;
                if (shown < 0) continue;
                visibleAnimals[i] = simulation.State.habitats[shown].animals;
                visibleLevels[i] = simulation.State.habitats[shown].level;
                var root = new GameObject("Gehege " + simulation.Species(shown).name).transform;
                root.SetParent(transform, false); habitatRoots[i] = root;
                AttachHotspot(root, ZooPlace.Habitat, shown);
                BuildHabitatContent(speciesIndex, i, habitatRoots[i], oldCount, animalMotions);
                if (managerRoot != null) { FinishWalkingHabitat(i); navigationDirty = true; }
            }

        }

        void BuildHabitatContent(int speciesIndex, int slot, Transform parent, int oldCount, List<AnimalMotion> motions)
        {
            var c = centers[slot];
                var species = simulation.Species(speciesIndex);
                var habitat = simulation.State.habitats[speciesIndex];
                Color fence = habitat.level >= 4 ? new Color(.52f, .72f, .8f) : habitat.level >= 3 ? Color.gray : new Color(.5f, .31f, .17f);
                Color ground = species.climate == "Polar" ? new Color(.7f, .9f, .93f) :
                    species.climate == "Wüste" || species.climate == "Savanne" ? new Color(.8f, .67f, .35f) :
                    species.needsWater ? new Color(.3f, .7f, .76f) : new Color(.57f, .7f, .37f);
                Shape("Gehege " + species.name, PrimitiveType.Cube, c, new Vector3(5.5f, .14f, 6), ground, parent);
                foreach (float side in new[] { -1f, 1f })
                {
                    Shape("Zaun", PrimitiveType.Cube, c + new Vector3(side * 2.8f, .6f, 0), new Vector3(.15f, 1.1f, 6), fence, parent);
                    Shape("Zaun", PrimitiveType.Cube, c + new Vector3(0, .6f, side * 3), new Vector3(5.6f, 1.1f, .15f), fence, parent);
                }
                Shape("Unterstand", PrimitiveType.Cube, c + new Vector3(1.3f, .7f, 1.7f), new Vector3(2, 1.3f, 1.7f), new Color(.76f, .55f, .29f), parent);
                Shape("Dach", PrimitiveType.Cube, c + new Vector3(1.3f, 1.5f, 1.7f), new Vector3(2.4f, .3f, 2.1f), new Color(.68f, .26f, .19f), parent);
                for (int animal = 0; animal < habitat.animals; animal++)
                    BuildAnimal(speciesIndex, slot, c + new Vector3(-1.5f + animal % 4, .2f, -1.7f + (animal / 4) * .65f), animal >= oldCount, parent, motions);
        }

        void BuildAnimal(int index, int slot, Vector3 position, bool entering, Transform parent, List<AnimalMotion> motions)
        {
            var root = new GameObject(simulation.Species(index).name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            root.localScale = Vector3.one * .65f;
            string id = simulation.Species(index).id;
            bool bird = id == "chicken" || id == "penguin" || id == "flamingo" || id == "parrot";
            Color coat = id == "flamingo" ? new Color(.97f, .48f, .59f) : id == "parrot" ? new Color(.3f, .7f, .25f) :
                id == "crocodile" ? Green : id == "elephant" || id == "rhino" || id == "seal" ? Color.gray :
                id == "gorilla" || id == "penguin" ? new Color(.18f, .2f, .22f) :
                id == "chicken" || id == "giraffe" || id == "tiger" || id == "lion" ? new Color(.92f, .63f, .2f) : new Color(.9f, .87f, .76f);
            Shape("Körper", PrimitiveType.Sphere, new Vector3(0, .6f, 0), new Vector3(1.2f, .8f, .75f), coat, root);
            Shape("Kopf", PrimitiveType.Sphere, new Vector3(.65f, .95f, 0), Vector3.one * .65f, coat, root);
            foreach (float side in new[] { -.22f, .22f })
            {
                Shape("Bein", PrimitiveType.Cube, new Vector3(-.3f, .25f, side), new Vector3(.18f, .5f, .18f), coat, root);
                Shape("Bein", PrimitiveType.Cube, new Vector3(.3f, .25f, side), new Vector3(.18f, .5f, .18f), coat, root);
                Shape("Auge", PrimitiveType.Sphere, new Vector3(.87f, 1.03f, side), Vector3.one * .1f, Color.black, root);
                if (!bird)
                    Shape("Ohr", PrimitiveType.Sphere, new Vector3(.65f, 1.4f, side), new Vector3(.18f, index == 1 ? .75f : .3f, .18f), coat, root);
            }
            if (bird) Shape("Schnabel", PrimitiveType.Cube, new Vector3(1.03f, .9f, 0), new Vector3(.35f, .16f, .2f), new Color(.9f, .3f, .1f), root);
            if (id == "zebra" || id == "tiger" || id == "okapi")
                for (int stripe = 0; stripe < 4; stripe++)
                    Shape("Streifen", PrimitiveType.Cube, new Vector3(-.4f + stripe * .25f, .7f, -.38f), new Vector3(.1f, .5f, .04f), Color.black, root);
            if (id == "rhino") Shape("Horn", PrimitiveType.Capsule, new Vector3(.95f, 1.25f, 0), new Vector3(.15f, .25f, .15f), Color.white, root);
            if (id == "giraffe")
            {
                Shape("Langer Hals", PrimitiveType.Capsule, new Vector3(.65f, 1.8f, 0), new Vector3(.35f, 1.1f, .35f), coat, root);
                Shape("Giraffenkopf", PrimitiveType.Sphere, new Vector3(.7f, 2.9f, 0), new Vector3(.65f, .4f, .4f), coat, root);
            }
            if (id == "elephant") Shape("Rüssel", PrimitiveType.Capsule, new Vector3(1, .6f, 0), new Vector3(.25f, .6f, .25f), Color.gray, root);
            if (id == "lion") Shape("Mähne", PrimitiveType.Sphere, new Vector3(.5f, .9f, 0), Vector3.one * .95f, new Color(.55f, .28f, .12f), root);
            if (id == "panda" || id == "polar-bear" || id == "gorilla") Shape("Runder Bauch", PrimitiveType.Sphere, new Vector3(0, .7f, 0), new Vector3(1.3f, 1.3f, 1), id == "gorilla" ? Color.gray : Color.white, root);
            if (id == "penguin" || id == "flamingo" || id == "parrot") Shape("Flügel", PrimitiveType.Sphere, new Vector3(0, .85f, -.4f), new Vector3(.3f, .8f, .18f), id == "penguin" ? Color.black : new Color(.96f, .4f, .5f), root);
            if (id == "crocodile") Shape("Schnauze", PrimitiveType.Cube, new Vector3(1.2f, .65f, 0), new Vector3(1.2f, .3f, .55f), Green, root);
            motions.Add(new AnimalMotion(root, index, slot, motions.Count, entering));
        }

        GameObject Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = label;
            shape.transform.SetParent(parent == null ? transform : parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            if (!materials.TryGetValue(color, out var material))
            {
                var shader = Resources.Load<Shader>("ZooSurface");
                if (shader == null) throw new InvalidDataException("ZooSurface.shader fehlt.");
                material = new Material(shader) { color = color };
                materials.Add(color, material);
            }
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        void Update()
        {
            if (simulation == null || view == null) return;
            if (!cloudConnected) simulation.Advance(Now);
            if (cloudConnected && !cloudBusy && Time.unscaledTime >= nextCloudPoll)
            { nextCloudPoll = Time.unscaledTime + 5; StartCoroutine(CloudRequest(null)); }
            foreach (var visitor in visitors) visitor.Tick(reducedMotion);
            foreach (var animal in animalMotions)
            {
                var habitat = simulation.State.habitats[animal.SpeciesIndex];
                animal.Tick(habitat.readyAt > simulation.State.lastSeen, habitat.readyAt > 0 && habitat.readyAt <= simulation.State.lastSeen, habitat.mood < 30, reducedMotion);
            }
            UpdateGarden();
            UpdateManager();
            UpdateOverviewCamera();
            UpdateBuildings();
            view.orthographicSize = reducedMotion ? ZoomSizes[zoom] : Mathf.Lerp(view.orthographicSize, ZoomSizes[zoom], 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
            if (Time.unscaledTime >= nextSave) { Save(); nextSave = Time.unscaledTime + 10; }
        }

        string Remaining(double until) => "Bereit in " + Math.Max(0, (int)Math.Ceiling(until - simulation.State.lastSeen)) + " s";

        void Save()
        {
            if (simulation == null || savingBlocked || cloudConnected) return;
            try { SaveStore.Save(savePath, simulation.State, state => JsonUtility.ToJson(state, true)); lastSavedAt = Time.unscaledTime; saveProblem = false; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                saveProblem = true;
                SetNotice(SaveFailureText, true);
                Debug.LogWarning(ex);
            }
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() => Save();
        void OnDestroy()
        {
            foreach (var panel in zooWindows) ReleasePreview(panel);
            foreach (var material in materials.Values) Destroy(material);
            foreach (var texture in uiTextures) Destroy(texture);
            foreach (var material in walkingMaterials.Values) Destroy(material);
            foreach (var material in habitatPhotoMaterials) if (material != null) Destroy(material);
            if (dashboardSkin != null) Destroy(dashboardSkin);
        }
    }
}
