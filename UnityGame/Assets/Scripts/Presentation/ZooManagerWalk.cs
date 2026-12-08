using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        bool managerMode = true, managerScripted, hasDestination;
        Transform managerRoot, managerBody;
        CharacterController managerController;
        readonly Transform[] managerLegs = new Transform[2], managerKnees = new Transform[2], managerArms = new Transform[2];
        readonly Dictionary<string, Material> walkingMaterials = new Dictionary<string, Material>();
        readonly Material[] habitatPhotoMaterials = new Material[3];
        float managerYaw, managerPitch = 26, managerDistance = 5.2f, walkCycle;
        ZooPlace destinationPlace;
        int destinationIndex = -1;
        LineRenderer navigationLine;
        bool WalkingInputBlocked => zooWindows.Any(w => !w.Minimized);

        Material WalkingMaterial(string surface, Color color)
        {
            string key = surface + ColorUtility.ToHtmlStringRGB(color);
            if (walkingMaterials.TryGetValue(key, out var material)) return material;
            material = new Material(Resources.Load<Shader>("ZooNatural")) { color = color };
            if (!string.IsNullOrEmpty(surface)) material.mainTexture = Resources.Load<Texture2D>("Walking/" + surface);
            walkingMaterials.Add(key, material); return material;
        }

        void BuildManagerWalk()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>()) FinishWalkingSurface(renderer);
            // Moving visitors are scenery; their decorative colliders must not trap the player.
            foreach (var visitor in GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Besucher ")))
                foreach (var collider in visitor.GetComponentsInChildren<Collider>()) collider.enabled = false;
            for (int i = 0; i < 3; i++) FinishWalkingHabitat(i);
            var window = entranceRoot.Find("Kassenfenster"); window.localPosition = new Vector3(5, 1.15f, -6.73f);
            entranceRoot.Find("Tickettheke").localPosition = new Vector3(5, .65f, -6.5f);
            foreach (var sun in GetComponentsInChildren<Light>()) { sun.shadows = LightShadows.Soft; sun.shadowStrength = .65f; }
            QualitySettings.shadowDistance = 50;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.72f, .8f, .78f); RenderSettings.fogStartDistance = 24; RenderSettings.fogEndDistance = 70;
            WalkingPart("Außenwiese", PrimitiveType.Cube, new Vector3(0, -.45f, 0), new Vector3(110, .2f, 110), Color.white, transform, "aerial_grass_rock", true);
            WalkingPart("Seitlicher Lagerweg", PrimitiveType.Cube, new Vector3(-10.8f, .01f, -6.4f), new Vector3(1.4f, .12f, 7), Color.white, transform, "grass_path_3", true);
            WalkingPart("Kassenweg", PrimitiveType.Cube, new Vector3(4, .01f, -4.8f), new Vector3(8, .12f, 2), Color.white, transform, "grass_path_3", true);
            foreach (float side in new[] { -1f, 1f }) {
                WalkingPart("Parkgrenze", PrimitiveType.Cube, new Vector3(side * 13.8f, 1, 0), new Vector3(.2f, 2, 24), new Color(.5f,.45f,.34f), transform, "wood_planks", true);
                WalkingPart("Parkgrenze", PrimitiveType.Cube, new Vector3(0, 1, side * 11.8f), new Vector3(27.5f, 2, .2f), new Color(.5f,.45f,.34f), transform, "wood_planks", true);
            }
            managerRoot = new GameObject("Zoo-Manager").transform; managerRoot.SetParent(transform, false);
            managerRoot.position = new Vector3(0, .3f, -5.8f);
            managerBody = new GameObject("Managerfigur").transform; managerBody.SetParent(managerRoot, false);
            Color jacket = new Color(.19f,.29f,.22f), trousers = new Color(.38f,.34f,.27f), skin = new Color(.73f,.52f,.37f), shoes = new Color(.13f,.12f,.1f);
            WalkingPart("Jacke", PrimitiveType.Capsule, new Vector3(0,1.17f,0), new Vector3(.48f,.34f,.27f), jacket, managerBody);
            WalkingPart("Kragen", PrimitiveType.Cylinder, new Vector3(0,1.49f,0), new Vector3(.2f,.055f,.2f), new Color(.8f,.78f,.69f), managerBody);
            WalkingPart("Hals", PrimitiveType.Capsule, new Vector3(0,1.55f,0), new Vector3(.13f,.1f,.13f), skin, managerBody);
            WalkingPart("Kopf", PrimitiveType.Sphere, new Vector3(0,1.75f,.015f), new Vector3(.28f,.34f,.28f), skin, managerBody);
            WalkingPart("Haare", PrimitiveType.Sphere, new Vector3(0,1.87f,0), new Vector3(.29f,.15f,.28f), shoes, managerBody);
            WalkingPart("Nase", PrimitiveType.Sphere, new Vector3(0,1.75f,.155f), new Vector3(.065f,.07f,.065f), skin, managerBody);
            WalkingPart("Namensschild", PrimitiveType.Cube, new Vector3(-.12f,1.32f,.14f), new Vector3(.11f,.065f,.016f), new Color(.85f,.81f,.61f), managerBody);
            for (int i = 0; i < 2; i++) {
                float side = i == 0 ? -1 : 1;
                managerLegs[i] = Joint("Hüfte", new Vector3(side*.13f,.88f,0), managerBody);
                WalkingPart("Oberschenkel", PrimitiveType.Capsule, new Vector3(0,-.2f,0), new Vector3(.18f,.24f,.2f), trousers, managerLegs[i]);
                managerKnees[i] = Joint("Knie", new Vector3(0,-.4f,0), managerLegs[i]);
                WalkingPart("Unterschenkel", PrimitiveType.Capsule, new Vector3(0,-.19f,0), new Vector3(.15f,.23f,.16f), trousers, managerKnees[i]);
                WalkingPart("Schuh", PrimitiveType.Cube, new Vector3(0,-.39f,.045f), new Vector3(.19f,.13f,.32f), shoes, managerKnees[i]);
                managerArms[i] = Joint("Schulter", new Vector3(side*.27f,1.38f,0), managerBody);
                WalkingPart("Ärmel", PrimitiveType.Capsule, new Vector3(side*.025f,-.2f,0), new Vector3(.15f,.24f,.16f), jacket, managerArms[i]);
                WalkingPart("Hand", PrimitiveType.Capsule, new Vector3(side*.025f,-.43f,.015f), new Vector3(.105f,.09f,.12f), skin, managerArms[i]);
                WalkingPart("Auge", PrimitiveType.Sphere, new Vector3(side*.065f,1.79f,.14f), Vector3.one*.026f, shoes, managerBody);
            }
            foreach (var part in managerRoot.GetComponentsInChildren<Transform>()) part.gameObject.layer = 30;
            ReplaceWalkingVisitors();
            managerController = managerRoot.gameObject.AddComponent<CharacterController>();
            managerController.height = 1.92f; managerController.center = new Vector3(0,.96f,0);
            managerController.radius = .29f; managerController.stepOffset = .22f; managerController.skinWidth = .035f;
            navigationLine = new GameObject("Wegweiser").AddComponent<LineRenderer>(); navigationLine.transform.SetParent(transform,false);
            navigationLine.sharedMaterial = WalkingMaterial("",new Color(.94f,.71f,.2f));
            navigationLine.startWidth = .055f; navigationLine.endWidth = .055f; navigationLine.enabled = false;
            SetManagerMode(true);
        }

        Transform Joint(string name, Vector3 position, Transform parent)
        { var joint = new GameObject(name).transform; joint.SetParent(parent,false); joint.localPosition=position; return joint; }

        void ReplaceWalkingVisitors()
        {
            var roots=transform.Cast<Transform>().Where(t=>t.name.StartsWith("Besucher ")).ToArray();
            visitors.Clear();
            var coats=new[]{new Color(.25f,.31f,.36f),new Color(.38f,.31f,.25f),new Color(.28f,.36f,.25f),new Color(.48f,.42f,.34f)};
            for(int i=0;i<roots.Length;i++) {
                var root=roots[i];
                if(i>=8) {root.gameObject.SetActive(false);continue;}
                foreach(Transform child in root) {child.gameObject.SetActive(false);Destroy(child.gameObject);}
                var figure=Instantiate(managerBody.gameObject,root).transform;
                figure.localPosition=Vector3.zero;figure.localRotation=Quaternion.identity;figure.localScale=Vector3.one*(i%4==0?.74f:.96f);
                foreach(var part in figure.GetComponentsInChildren<Transform>()) {
                    part.gameObject.layer=29;
                    if(part.name=="Hüfte") part.name="Bein";
                    if(part.name=="Schulter") part.name="Arm";
                    if(part.name=="Jacke" || part.name=="Ärmel") part.GetComponent<Renderer>().sharedMaterial=WalkingMaterial("",coats[i%coats.Length]);
                }
                visitors.Add(new VisitorMotion(root,i));
            }
        }

        GameObject WalkingPart(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent, string surface = "", bool solid = false)
        {
            var part = Shape(name,type,position,scale,color,parent);
            part.GetComponent<Renderer>().sharedMaterial = WalkingMaterial(surface,color);
            part.GetComponent<Collider>().enabled = solid;
            return part;
        }

        void FinishWalkingSurface(Renderer renderer)
        {
            string name = renderer.gameObject.name;
            string surface = name == "Wiese" || name.StartsWith("Gehege ") || name == "Baumkrone" ? "aerial_grass_rock" :
                name.Contains("weg") ? "grass_path_3" : name.Contains("Lager") || name.Contains("Kassenhaus") || name.Contains("Dach") || name == "Zaun" || name == "Unterstand" || name == "Baumstamm" ? "wood_planks" : "";
            Color color = surface == "" ? renderer.sharedMaterial.color : name.Contains("Dach") ? new Color(.42f,.39f,.33f) : name == "Baumkrone" ? new Color(.3f,.42f,.25f) : surface=="aerial_grass_rock"?new Color(.52f,.65f,.43f):new Color(.78f,.75f,.68f);
            renderer.sharedMaterial = WalkingMaterial(surface,color);
        }

        void FinishWalkingHabitat(int slot)
        {
            var root=habitatRoots[slot]; if(root==null || !root.gameObject.activeSelf) return;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>()) FinishWalkingSurface(renderer);
            foreach(var actor in animalMotions.Where(a=>a.Slot==slot)) {
                foreach(var renderer in actor.Root.GetComponentsInChildren<Renderer>()) renderer.enabled=false;
                foreach(var collider in actor.Root.GetComponentsInChildren<Collider>()) collider.enabled=false;
            }
            foreach(var fence in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Zaun").ToArray()) {
                fence.GetComponent<Renderer>().enabled=false;
                bool alongZ=fence.localScale.z>fence.localScale.x;
                for(int level=0;level<2;level++) {
                    var p=fence.localPosition; p.y=.45f+level*.5f;
                    WalkingPart("Zaunholm",PrimitiveType.Cube,p,alongZ?new Vector3(.1f,.12f,6):new Vector3(5.6f,.12f,.1f),Color.white,root,"wood_planks");
                }
                for(int post=0;post<4;post++) {
                    var p=fence.localPosition+(alongZ?Vector3.forward:Vector3.right)*(-2.7f+post*1.8f);p.y=.6f;
                    WalkingPart("Zaunpfosten",PrimitiveType.Cube,p,new Vector3(.15f,1.2f,.15f),Color.white,root,"wood_planks");
                }
            }
            var media=NatureMedia(page*3+slot); if(media==null) return;
            if(habitatPhotoMaterials[slot]!=null) Destroy(habitatPhotoMaterials[slot]);
            var photo=Resources.Load<Texture2D>(media.resource);
            var board=GameObject.CreatePrimitive(PrimitiveType.Quad);board.name="Tieraufnahme · "+media.speciesId;board.transform.SetParent(root,false);
            board.transform.localPosition=centers[slot]+new Vector3(0,1.7f,.3f);
            float height=Mathf.Min(2.2f,2.7f*photo.height/photo.width);
            board.transform.localScale=new Vector3(height*photo.width/photo.height,height,1);
            habitatPhotoMaterials[slot]=new Material(Resources.Load<Shader>("ZooPhoto")){mainTexture=photo};
            board.GetComponent<Renderer>().sharedMaterial=habitatPhotoMaterials[slot];
            WalkingPart("Bilderrahmen",PrimitiveType.Cube,centers[slot]+new Vector3(0,1.7f,.36f),new Vector3(board.transform.localScale.x+.14f,height+.14f,.1f),new Color(.28f,.25f,.2f),root,"wood_planks");
            WalkingPart("Infotafel-Pfosten",PrimitiveType.Cylinder,centers[slot]+new Vector3(0,.7f,.4f),new Vector3(.1f,.7f,.1f),new Color(.35f,.3f,.23f),root,"wood_planks");
        }

        void SetManagerMode(bool walking)
        {
            managerMode=walking; pressedPlace=null;panning=false;
            if (!walking) { naturePan=Vector2.zero; zoom=1; }
            if(managerRoot==null) return;
            managerRoot.gameObject.SetActive(walking);
            view.orthographic=!walking;view.nearClipPlane=.08f;view.farClipPlane=150;view.fieldOfView=60;
            view.cullingMask=walking?~(1<<31):natureOverview!=null?0:~(1<<31);
            navigationLine.enabled=walking && hasDestination;
            if (Event.current != null) GUI.FocusControl(null);
            if(walking) UpdateManagerCamera(true); else UpdateOverviewCamera();
        }

        Vector3 StationPoint(ZooPlace place,int index=-1)
        {
            if(place==ZooPlace.Habitat) return new Vector3(centers[Mathf.Clamp(index%3,0,2)].x,0,-1.2f);
            if(place==ZooPlace.Warehouse) return new Vector3(-10.7f,0,-8.3f);
            if(place==ZooPlace.Field) return new Vector3(-7,0,-4.7f);
            return new Vector3(5,0,-5.9f);
        }
        string StationTitle(ZooPlace place,int index) => place==ZooPlace.Habitat?simulation.Species(index).name+" · Gehege":place==ZooPlace.Warehouse?"Lager":place==ZooPlace.Field?"Futterbeet":"Besucherkasse";
        bool PhysicalPlace(ZooPlace place) => place==ZooPlace.Habitat || place==ZooPlace.Warehouse || place==ZooPlace.Field || place==ZooPlace.Entrance;
        float StationDistance(ZooPlace place,int index) { var d=StationPoint(place,index)-managerRoot.position;d.y=0;return d.magnitude; }

        bool VisitPlace(ZooPlace place,int index=-1)
        {
            if(managerMode && PhysicalPlace(place) && StationDistance(place,index)>2.1f) {
                destinationPlace=place;destinationIndex=index;hasDestination=true;
                navigationFrom=-1;UpdateNavigationLine();
                SetNotice("Weg markiert: "+StationTitle(place,index)+". "+(WalkingInputBlocked?"Fenster schließen oder minimieren, dann loslaufen.":"Mit WASD hinlaufen und dort E drücken."));return false;
            }
            hasDestination=false; if(navigationLine!=null) navigationLine.enabled=false;
            OpenZooWindow(place,index);return true;
        }

        bool NearestStation(out ZooPlace place,out int index)
        {
            place=ZooPlace.Entrance;index=-1;float distance=2.1f;bool found=false;
            foreach(var candidate in new[]{ZooPlace.Entrance,ZooPlace.Warehouse,ZooPlace.Field,ZooPlace.Habitat}) {
                int count=candidate==ZooPlace.Habitat?Mathf.Min(3,simulation.State.habitats.Length-page*3):1;
                for(int i=0;i<count;i++) {
                    int species=candidate==ZooPlace.Habitat?page*3+i:-1;float d=StationDistance(candidate,species);
                    if(d<distance) {distance=d;place=candidate;index=species;found=true;}
                }
            }
            return found;
        }

        void UpdateManager()
        {
            if(!managerMode || managerRoot==null || managerScripted) return;
            var move=Vector2.zero;
            if(Application.isFocused && !WalkingInputBlocked) {
                move.x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
                move.y=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            }
            StepManager(move,Input.GetKey(KeyCode.LeftShift),Mathf.Min(Time.deltaTime,.05f));
        }

        void StepManager(Vector2 input,bool running,float dt)
        {
            if(WalkingInputBlocked) input=Vector2.zero;
            var axis=Vector2.ClampMagnitude(input,1);
            Vector3 direction=Quaternion.Euler(0,managerYaw,0)*new Vector3(axis.x,0,axis.y);
            var before=managerRoot.position;
            managerController.Move((direction*(running?4.5f:2.7f)+Vector3.down*3)*dt);
            var actual=managerRoot.position-before;actual.y=0;
            bool moving=actual.sqrMagnitude>.000001f;
            if(direction.sqrMagnitude>.01f) managerBody.rotation=Quaternion.RotateTowards(managerBody.rotation,Quaternion.LookRotation(direction),dt*540);
            walkCycle+=actual.magnitude*(running?8:10);
            float amplitude=moving?(reducedMotion?12:30):0;
            for(int i=0;i<2;i++) {
                float swing=Mathf.Sin(walkCycle+i*Mathf.PI);
                managerLegs[i].localRotation=Quaternion.Euler(swing*amplitude,0,0);
                managerKnees[i].localRotation=Quaternion.Euler(Mathf.Max(0,-swing)*amplitude*.85f,0,0);
                managerArms[i].localRotation=Quaternion.Euler(-swing*amplitude*.75f,0,0);
            }
            UpdateNavigationLine();
        }

        void UpdateManagerCamera(bool snap=false)
        {
            var target=managerRoot.position+Vector3.up*1.25f;
            var offset=Quaternion.Euler(managerPitch,managerYaw,0)*Vector3.back*managerDistance;
            float distance=offset.magnitude;
            if(Physics.SphereCast(target,.18f,offset.normalized,out var hit,distance,~((1<<30)|(1<<31)),QueryTriggerInteraction.Ignore))
                distance=Mathf.Max(.55f,hit.distance-.12f);
            var desired=target+offset.normalized*distance;
            view.transform.position=snap||reducedMotion?desired:Vector3.Lerp(view.transform.position,desired,1-Mathf.Exp(-14*Time.unscaledDeltaTime));
            view.transform.LookAt(target);
        }

        void DrawManagerHud()
        {
            if(!managerMode) return;
            GUI.Box(new Rect(20,565,340,104),"");
            GUI.Label(new Rect(32,573,320,85),WalkingInputBlocked?"MANAGER-RUNDGANG PAUSIERT\nEin Fenster ist geöffnet.\nEsc: schließen · −: minimieren\nDanach kannst du wieder laufen.":"MANAGER-RUNDGANG\nWASD / Pfeile: laufen · Shift: zügig\nRechte Maus: umsehen · Mausrad: Kamera\nE: Ort benutzen · M: Karte",mutedStyle);
            if(WalkingInputBlocked) return;
            string text=NearestStation(out var place,out var index)?"E · "+StationTitle(place,index)+" öffnen":hasDestination?StationTitle(destinationPlace,destinationIndex)+" · "+Mathf.CeilToInt(StationDistance(destinationPlace,destinationIndex))+" m · "+(navigationLine.enabled?"goldener Linie folgen":"kein freier Weg gefunden"):"Gehege oder Kasse anklicken, um den Weg zu markieren.";
            GUI.Box(new Rect(390,622,650,47),"");GUI.Label(new Rect(402,632,626,30),text);
        }
    }
}
