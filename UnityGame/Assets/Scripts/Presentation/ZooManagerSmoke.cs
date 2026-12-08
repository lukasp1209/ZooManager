#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        void PlaceManagerForCheck(Vector3 position)
        {
            managerController.enabled=false;managerRoot.position=position+Vector3.up*.25f;managerController.enabled=true;
            Physics.SyncTransforms();
            for(int i=0;i<20;i++) StepManager(Vector2.zero,false,1f/60);
            UpdateManagerCamera(true);
        }

        IEnumerator WalkManagerTo(Vector3 target)
        {
            float until=Time.realtimeSinceStartup+9;
            while(Time.realtimeSinceStartup<until) {
                var direction=target-managerRoot.position;direction.y=0;
                if(direction.magnitude<.16f) break;
                direction=Quaternion.Euler(0,-managerYaw,0)*direction.normalized;
                StepManager(new Vector2(direction.x,direction.z),false,Mathf.Min(Time.deltaTime,.05f));
                yield return null;
            }
        }

        IEnumerator RunManagerSmoke(string output)
        {
            managerScripted=true;
            SmokeCheck(managerMode && managerController!=null && !view.orthographic && managerRoot.gameObject.activeSelf,"Managerfigur und perspektivische Verfolgerkamera sind Standard");
            SmokeCheck(Resources.Load<Texture2D>("Walking/wood_planks")!=null && Resources.Load<Texture2D>("Walking/grass_path_3")!=null,"Natürliche Oberflächen für den Rundgang geladen");
            PlaceManagerForCheck(new Vector3(0,0,-5.8f));
            var photoPoint=view.WorldToScreenPoint(centers[0]+new Vector3(0,1.7f,.3f));
            var photoHit=HitWorld(new Vector2(photoPoint.x,Screen.height-photoPoint.y));
            SmokeCheck(photoHit!=null && photoHit.Place==ZooPlace.Habitat && photoHit.SpeciesIndex==0,"Räumlicher Klick erkennt die Gehege-Infotafel");
            SmokeCheck(managerBody.GetComponentInChildren<Renderer>().sharedMaterial.shader.name=="ZooRummel/Natural","Managerfigur verwendet natürliche Beleuchtung statt des Comicshaders");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"manager-start.png"));yield return new WaitForSecondsRealtime(.3f);
            var start=managerRoot.position;
            for(int i=0;i<45;i++) StepManager(Vector2.up,false,1f/60);
            SmokeCheck(managerRoot.position.z-start.z>1.5f && Quaternion.Angle(managerLegs[0].localRotation,Quaternion.identity)>1,"Laufen bewegt die Figur und animiert die Beine");
            var cameraBefore=view.transform.position;UpdateManagerCamera(true);
            SmokeCheck(Vector3.Distance(cameraBefore,view.transform.position)>1,"Verfolgerkamera folgt der bewegten Figur");
            float yawBefore=managerYaw;
            HandleWorldInputEvent(new Event{type=EventType.MouseDown,button=1},new Vector2(Screen.width*.5f,Screen.height*.5f));
            HandleWorldInputEvent(new Event{type=EventType.MouseDrag,button=1},new Vector2(Screen.width*.5f+100,Screen.height*.5f+30));
            HandleWorldInputEvent(new Event{type=EventType.MouseUp,button=1},new Vector2(Screen.width*.5f+100,Screen.height*.5f+30));
            SmokeCheck(managerYaw>yawBefore && managerPitch>26,"Rechte Maustaste dreht die Rundgangkamera");
            float blockedYaw=managerYaw;
            var helpPoint=UiOffset+new Vector2(70,600)*UiScale;
            HandleWorldInputEvent(new Event{type=EventType.MouseDown,button=1},helpPoint);
            HandleWorldInputEvent(new Event{type=EventType.MouseDrag,button=1},helpPoint+Vector2.right*80);
            HandleWorldInputEvent(new Event{type=EventType.MouseUp,button=1},helpPoint);
            SmokeCheck(managerYaw==blockedYaw,"Steuerungshilfe fängt Mausklicks vor der Welt ab");
            managerYaw=0;managerPitch=26;
            PlaceManagerForCheck(new Vector3(-7,0,-1.6f));
            for(int i=0;i<120;i++) StepManager(Vector2.up,false,1f/60);
            SmokeCheck(managerRoot.position.z<-.25f,"Gehegezaun stoppt die Managerfigur tatsächlich");
            PlaceManagerForCheck(new Vector3(0,0,-5.8f));
            SmokeCheck(!VisitPlace(ZooPlace.Habitat,0) && hasDestination && zooWindows.Count==0,"Entferntes Gehege markiert den Weg statt das Fenster fernzuöffnen");
            StepManager(Vector2.zero,false,1f/60);
            SmokeCheck(navigationLine.enabled && navigationLine.positionCount>=3,"Wegmarkierung liegt räumlich im Zoo");
            foreach(var place in new[]{ZooPlace.Habitat,ZooPlace.Entrance,ZooPlace.Warehouse,ZooPlace.Field}) {
                int index=place==ZooPlace.Habitat?0:-1;
                PlaceManagerForCheck(new Vector3(0,0,-3));
                VisitPlace(place,index);UpdateNavigationLine();
                SmokeCheck(navigationPoints.Count>0,"Begehbarer Weg wird aus Kollisionen berechnet: "+place);
                foreach(var waypoint in navigationPoints.ToArray()) yield return WalkManagerTo(waypoint);
                SmokeCheck(StationDistance(place,index)<.4f,"Manager kann zum Ort laufen: "+place);
                HandleWorldInputEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.E},Vector2.zero);
                var panel=zooWindows.FirstOrDefault(w=>w.Place==place && (index<0 || w.SpeciesIndex==index));
                SmokeCheck(panel!=null,"E öffnet vor Ort das richtige Fenster: "+place);
                var position=managerRoot.position;
                for(int i=0;i<10;i++) StepManager(Vector2.up,false,1f/60);
                var delta=managerRoot.position-position;delta.y=0;
                SmokeCheck(delta.magnitude<.01f,"Fensterbedienung unterbricht das Laufen: "+place);
                if(place==ZooPlace.Habitat || place==ZooPlace.Entrance) {
                    ScreenCapture.CaptureScreenshot(Path.Combine(output,"manager-"+place+".png"));yield return new WaitForSecondsRealtime(.3f);
                }
                foreach(var window in zooWindows.ToArray()) CloseZooWindow(window.Id);
            }
            PlaceManagerForCheck(new Vector3(13.1f,0,-3));
            for(int i=0;i<120;i++) StepManager(Vector2.right,true,1f/60);
            SmokeCheck(managerRoot.position.x<13.6f,"Parkgrenze verhindert das Verlassen der begehbaren Fläche");
            PlaceManagerForCheck(new Vector3(0,0,-5.8f));
            reducedMotion=true;for(int i=0;i<20;i++) StepManager(Vector2.up,false,1f/60);
            SmokeCheck(managerRoot.position.z>-5.2f,"Reduzierte Bewegung erhält die notwendige Spielersteuerung");reducedMotion=false;
            var beforeMap=managerRoot.position;
            HandleWorldInputEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.M},Vector2.zero);
            SmokeCheck(!managerMode && view.orthographic && view.cullingMask==0,"M öffnet die bisherige realistische Fotokarte");
            HandleWorldInputEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.M},Vector2.zero);
            SmokeCheck(managerMode && managerRoot.position==beforeMap && !view.orthographic,"Rückkehr aus der Karte erhält die Managerposition");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"manager-return.png"));yield return new WaitForSecondsRealtime(.3f);
            SetManagerMode(false);managerScripted=false;
        }
    }
}
#endif
