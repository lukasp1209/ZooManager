#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        string smokeFolder;
        int smokeErrors, smokeGuiFrames;
        readonly List<string> smokeResults = new List<string>();
        void RecordSmokeError(string condition, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) { smokeErrors++; smokeResults.Add("ERROR: " + condition); } }
        bool SmokeCheck(bool condition, string label) { smokeResults.Add((condition ? "PASS: " : "FAIL: ") + label); return condition; }
        IEnumerator RunUxSmoke()
        {
            Application.runInBackground = true; reducedMotion = false;
            string output = Path.Combine(Application.dataPath, "..", "Reports"); Directory.CreateDirectory(output);
            float until = Time.realtimeSinceStartup + 10;
            while (!UnityEngine.Rendering.SplashScreen.isFinished && Time.realtimeSinceStartup < until) yield return null;
            yield return new WaitForSecondsRealtime(1);
            yield return RunManagerSmoke(output);
            if (!SmokeCheck(natureOverview != null && natureCatalog?.entries?.Length == simulation.Rules.species.Length, "Realistische Zooansicht und Medienkatalog für alle 25 Arten geladen")) { EndSmoke(output); yield break; }
            SmokeCheck(view.cullingMask == 0, "Comicwelt ist in der neuen Hauptansicht ausgeblendet");
            SmokeCheck(simulation.Rules.species.All(s => natureCatalog.entries.Any(e => e.speciesId == s.id && !string.IsNullOrEmpty(e.author) && !string.IsNullOrEmpty(e.license) && e.sourceUrl.StartsWith("https://commons.wikimedia.org/") && Resources.Load<Texture2D>(e.resource) != null)), "Alle Tierfotos mit Autor, Lizenz und Quelle vorhanden");
            foreach(var place in new[]{ZooPlace.Warehouse,ZooPlace.Entrance,ZooPlace.Field,ZooPlace.Habitat}) {
                var hit = HitWorld(NatureScreenPoint(place,0));
                SmokeCheck(hit != null && hit.Place == place, place+" ist über die neue Bildkoordinate anklickbar");
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"dashboard.png")); yield return new WaitForSecondsRealtime(.3f);
            var pointer=NatureScreenPoint(ZooPlace.Habitat,0);
            HandleWorldInputEvent(new Event{type=EventType.MouseDown,button=0},pointer);
            HandleWorldInputEvent(new Event{type=EventType.MouseUp,button=0},pointer);
            var habitat=zooWindows.FirstOrDefault(w=>w.SpeciesIndex==0);
            if(!SmokeCheck(habitat!=null && habitat.Photo!=null && habitat.PreviewCamera==null,"Gehegeklick öffnet echtes Foto statt Comicmodell")) { EndSmoke(output); yield break; }
            SmokeCheck(OpenZooWindow(ZooPlace.Habitat,0)==habitat && zooWindows.Count==1,"Erneuter Klick fokussiert vorhandenes Fenster");
            int feedBefore=simulation.State.feed;
            Command(new GameCommand{action="feed",index=0});
            SmokeCheck(simulation.State.feed==feedBefore-simulation.Species(0).feedCost && simulation.State.habitats[0].readyAt>simulation.State.lastSeen,"Füttern bucht Ressourcen genau einmal");
            Command(new GameCommand{action="buy",index=0});
            var originalPhoto=habitat.Photo;
            ChangePage(1); yield return null;
            SmokeCheck(habitat.Photo==originalPhoto && habitat.Media.speciesId=="goat" && simulation.State.habitats[0].animals==2,"Offenes Tierfenster bleibt bei Bereichswechsel korrekt");
            ChangePage(-1);
            foreach(int index in new[]{0,1,2}) {
                var window=OpenZooWindow(ZooPlace.Habitat,index); window.VideoRequested=true;
                until=Time.realtimeSinceStartup+15;
                while((window.Video==null || window.Video.frame<2) && !window.VideoFailed && Time.realtimeSinceStartup<until) yield return null;
                SmokeCheck(window.Video!=null && window.Video.isPrepared && window.Video.frame>=2 && !window.VideoFailed,"Echter Videodecoder liefert bewegte Frames: "+window.Media.speciesId);
                ScreenCapture.CaptureScreenshot(Path.Combine(output,"video-"+window.Media.speciesId+".png")); yield return new WaitForSecondsRealtime(.3f);
                if(index==0) {
                    window.Minimized=true; yield return new WaitForSecondsRealtime(.2f);
                    SmokeCheck(!window.Video.isPlaying,"Minimieren pausiert das Tiervideo");
                    window.Minimized=false; reducedMotion=true; yield return new WaitForSecondsRealtime(.2f);
                    SmokeCheck(!window.Video.isPlaying,"Reduzierte Bewegung pausiert das Tiervideo");
                    reducedMotion=false; window.VideoRequested=false; yield return null;
                    SmokeCheck(!window.Video.isPlaying && window.Photo!=null,"Foto bleibt nach Videopause verfügbar");
                } else {
                    CloseZooWindow(window.Id); yield return null;
                    SmokeCheck(window.Video==null && window.Texture==null,"Videospeicher wird beim Schließen freigegeben: "+index);
                }
            }
            var warehouse=OpenZooWindow(ZooPlace.Warehouse);
            SmokeCheck(zooWindows.Count==2 && !DisplayBounds(habitat).Overlaps(DisplayBounds(warehouse)),"Tieransicht und Lager stehen parallel nebeneinander");
            var covered=UiOffset+warehouse.Bounds.center*UiScale; int count=zooWindows.Count;
            HandleWorldInputEvent(new Event{type=EventType.MouseDown,button=0},covered);
            HandleWorldInputEvent(new Event{type=EventType.MouseUp,button=0},covered);
            SmokeCheck(zooWindows.Count==count && pressedPlace==null,"Fensterklick löst keinen Zoo-Klick dahinter aus");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"windows.png")); yield return new WaitForSecondsRealtime(.3f);
            foreach(var w in zooWindows.ToArray()) CloseZooWindow(w.Id);
            foreach(var place in new[]{ZooPlace.Entrance,ZooPlace.Field,ZooPlace.Credits}) {
                OpenZooWindow(place); yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(output,place+".png")); yield return new WaitForSecondsRealtime(.3f);
                foreach(var w in zooWindows.ToArray()) CloseZooWindow(w.Id);
            }
            naturePan=new Vector2(30,-20); zoom=2;
            var transformed=HitWorld(NatureScreenPoint(ZooPlace.Habitat,1));
            SmokeCheck(transformed!=null && transformed.SpeciesIndex==1,"Hotspots folgen verschobener und vergrößerter Bildansicht");
            naturePan=Vector2.zero; zoom=1;
            HandleWorldInputEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.F11},Vector2.zero);
            yield return new WaitForSecondsRealtime(.5f);
            SmokeCheck(Screen.fullScreen,"F11 aktiviert echtes Vollbild");
            pointer=NatureScreenPoint(ZooPlace.Warehouse);
            HandleWorldInputEvent(new Event{type=EventType.MouseDown,button=0},pointer);
            HandleWorldInputEvent(new Event{type=EventType.MouseUp,button=0},pointer);
            SmokeCheck(zooWindows.Any(w=>w.Place==ZooPlace.Warehouse),"Bild-Hotspots funktionieren bei nativer Vollbildskalierung");
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"fullscreen.png")); yield return new WaitForSecondsRealtime(.3f);
            HandleWorldInputEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.F11},Vector2.zero);
            yield return new WaitForSecondsRealtime(.3f);
            SmokeCheck(!Screen.fullScreen,"F11 kehrt in den Fenstermodus zurück");
            SmokeCheck(CheckUnitySave(),"Spielstand-Roundtrip mit Unity JsonUtility");
            SmokeCheck(smokeGuiFrames>0 && CapturedUi(output),"Gerenderte Oberfläche ist sichtbar und nicht schwarz");
            SmokeCheck(smokeErrors==0,"Keine Unity-Laufzeitfehler");
            EndSmoke(output);
        }

        bool CheckUnitySave()
        {
            try
            {
                var restored = JsonUtility.FromJson<GameState>(JsonUtility.ToJson(simulation.State));
                return new ZooSimulation(simulation.Rules, restored.lastSeen, restored).State.habitats[0].animals == 2;
            }
            catch (Exception ex) { smokeResults.Add(ex.Message); return false; }
        }
        bool CapturedUi(string output)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(Path.Combine(output, "dashboard.png")))) return false;
                return texture.GetPixels32().Any(pixel => pixel.r > 40 || pixel.g > 40 || pixel.b > 40);
            }
            catch (Exception) { return false; }
            finally { Destroy(texture); }
        }
        void EndSmoke(string output)
        {
            Application.logMessageReceived -= RecordSmokeError;
            File.WriteAllLines(Path.Combine(output, "smoke.txt"), smokeResults);
            // This run used a newly created cache directory, never the player's own save folder.
            var expectedRoot = Path.GetFullPath(Path.Combine(Application.temporaryCachePath, "ZooRummelSmoke")) + Path.DirectorySeparatorChar;
            if (smokeFolder != null && Path.GetFullPath(smokeFolder).StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase))
                Directory.Delete(smokeFolder, true);
            savingBlocked = true;
            Application.Quit(smokeResults.Any(line => line.StartsWith("FAIL:") || line.StartsWith("ERROR:")) ? 1 : 0);
        }
    }
}
#endif
