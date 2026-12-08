using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        [Serializable] sealed class NatureCatalog { public NatureEntry[] entries; }
        [Serializable] sealed class NatureEntry
        {
            public string speciesId, title, author, license, licenseUrl, sourceUrl, resource, file, sha256;
            public string videoFile, videoTitle, videoAuthor, videoLicense, videoLicenseUrl, videoSourceUrl;
        }
        NatureCatalog natureCatalog;
        Texture2D natureOverview;
        Vector2 naturePan;
        readonly Rect[] natureHabitats = { new Rect(.20f,.17f,.31f,.23f), new Rect(.43f,.29f,.26f,.22f), new Rect(.63f,.38f,.25f,.23f) };

        void LoadNature()
        {
            var manifest = Resources.Load<TextAsset>("Nature/media");
            if (manifest == null) return;
            natureCatalog = JsonUtility.FromJson<NatureCatalog>(manifest.text.TrimStart('\uFEFF'));
            natureOverview = Resources.Load<Texture2D>("Nature/zoo-overview");
            if (natureOverview != null) view.cullingMask = 0;
        }

        Rect NatureRegion(ZooPlace place, int index = -1)
        {
            if (place == ZooPlace.Habitat) return natureHabitats[Mathf.Clamp(index % 3, 0, 2)];
            if (place == ZooPlace.Warehouse) return new Rect(.04f,.42f,.25f,.27f);
            if (place == ZooPlace.Field) return new Rect(.25f,.53f,.17f,.20f);
            return new Rect(.44f,.60f,.22f,.25f);
        }
        Vector2 NatureAnchor(ZooPlace place, int index) => NatureRegion(place, index).center;
        Rect NatureImageRect
        {
            get {
                float scale = Mathf.Max(MapRect.width / natureOverview.width, MapRect.height / natureOverview.height) * (zoom == 0 ? 1 : zoom == 1 ? 1.12f : 1.45f);
                var size = new Vector2(natureOverview.width, natureOverview.height) * scale;
                return new Rect(MapRect.center - size / 2 + naturePan, size);
            }
        }
        Vector2 NaturePoint(Vector2 normalized) { var r = NatureImageRect; return r.position + Vector2.Scale(normalized, r.size); }
        Vector2 NatureScreenPoint(ZooPlace place, int index = -1) => UiOffset + NaturePoint(NatureAnchor(place,index)) * UiScale;
        ZooHotspot HitNature(Vector2 point)
        {
            var r = NatureImageRect;
            var p = new Vector2((point.x-r.x)/r.width, (point.y-r.y)/r.height);
            for (int i=0;i<3;i++)
                if (page*3+i < simulation.State.habitats.Length && natureHabitats[i].Contains(p))
                    return habitatRoots[i].GetComponent<ZooHotspot>();
            foreach (var place in new[]{ZooPlace.Warehouse,ZooPlace.Field,ZooPlace.Entrance})
                if (NatureRegion(place).Contains(p)) return (place == ZooPlace.Warehouse ? warehouseRoot : place == ZooPlace.Field ? fieldRoot : entranceRoot).GetComponent<ZooHotspot>();
            return null;
        }
        void DrawNatureOverview()
        {
            if (natureOverview == null || managerMode) return;
            GUI.DrawTexture(NatureImageRect, natureOverview, ScaleMode.StretchToFill, false);
            for (int i=0;i<3;i++) {
                int index=page*3+i; if(index>=simulation.State.habitats.Length) break;
                var entry = NatureMedia(index); var photo = entry == null ? null : Resources.Load<Texture2D>(entry.resource);
                if(photo == null) continue;
                var point=NaturePoint(natureHabitats[i].center);
                var card=new Rect(point.x-53,point.y+22,106,76);
                if (!MapRect.Overlaps(card)) continue;
                GUI.Box(new Rect(card.x-3,card.y-3,card.width+6,card.height+6),"");
                GUI.DrawTexture(card, photo, ScaleMode.ScaleAndCrop, false);
                if(GUI.Button(card,new GUIContent("", "Gehege öffnen · echte Tieraufnahme"),GUIStyle.none)) OpenZooWindow(ZooPlace.Habitat,index);
            }
        }
        void DrawNatureCrop(Rect destination, Rect source)
        {
            // Source regions use top-left coordinates; Unity texture UVs start at the bottom.
            GUI.DrawTextureWithTexCoords(destination,natureOverview,new Rect(source.x,1-source.yMax,source.width,source.height),false);
        }
        NatureEntry NatureMedia(int index) => natureCatalog?.entries?.FirstOrDefault(e=>e.speciesId==simulation.Species(index).id);
        void EnsureNaturePreview(ZooWindow window)
        {
            if(window.Place!=ZooPlace.Habitat || window.Photo!=null) return;
            window.Media=NatureMedia(window.SpeciesIndex);
            if(window.Media!=null) window.Photo=Resources.Load<Texture2D>(window.Media.resource);
            window.VisibleAnimals=simulation.State.habitats[window.SpeciesIndex].animals;
        }
        void StartNatureVideo(ZooWindow window)
        {
            if(window.Video!=null || window.VideoFailed || string.IsNullOrEmpty(window.Media?.videoFile)) return;
            window.Texture=new RenderTexture(960,540,0); window.Texture.Create();
            var player=new GameObject("Naturvideo "+window.SpeciesIndex).AddComponent<VideoPlayer>();
            player.transform.SetParent(transform,false); window.Video=player;
            player.playOnAwake=false; player.isLooping=true; player.audioOutputMode=VideoAudioOutputMode.None;
            player.renderMode=VideoRenderMode.RenderTexture; player.targetTexture=window.Texture;
            player.aspectRatio=VideoAspectRatio.FitInside;
            player.url=new Uri(Path.Combine(Application.streamingAssetsPath,window.Media.videoFile)).AbsoluteUri;
            player.errorReceived+=(source,error)=> { window.VideoFailed=true; window.VideoRequested=false; source.Stop(); SetNotice("Video konnte nicht abgespielt werden. Das Tierfoto bleibt verfügbar."); };
            player.Prepare();
        }
        void TickNatureVideo(ZooWindow window)
        {
            if(window.VideoRequested && !window.Minimized && !reducedMotion) StartNatureVideo(window);
            var player=window.Video; if(player==null) return;
            bool play=window.VideoRequested && !window.VideoFailed && !window.Minimized && !reducedMotion && Application.isFocused;
            if(player.isPrepared && play && !player.isPlaying) player.Play();
            if(!play && player.isPlaying) player.Pause();
        }
        void DrawNatureAnimal(ZooWindow window,Rect preview)
        {
            bool playing=window.Video!=null && window.Video.isPrepared && window.Video.frame>0 && window.VideoRequested && !window.VideoFailed;
            GUI.Box(preview,"");
            GUI.DrawTexture(preview,playing ? (Texture)window.Texture : window.Photo, window.PhotoZoom && !playing ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit,false);
            var caption = new Rect(preview.x,preview.yMax-28,preview.width,28);
            GUI.Box(caption,"");
            GUI.Label(new Rect(caption.x+8,caption.y+3,caption.width-16,25),playing ? "ECHTE VIDEOAUFNAHME" : "ECHTE TIERFOTOGRAFIE",mutedStyle);
            var e=window.Media;
            GUI.Label(new Rect(18,306,390,30),new GUIContent(playing ? e.videoAuthor+" · "+e.videoLicense : e.author+" · "+e.license,"Vollständige Urheberangaben stehen unter Quellen."),mutedStyle);
        }
        void NatureControls(ZooWindow window)
        {
            if(GUILayout.Button(window.PhotoZoom?"Ganzes Foto":"Foto vergrößern")) window.PhotoZoom=!window.PhotoZoom;
            if(!string.IsNullOrEmpty(window.Media.videoFile)) {
                bool enabled=GUI.enabled; GUI.enabled=!reducedMotion && !window.VideoFailed;
                string text=window.VideoRequested ? window.Video!=null && !window.Video.isPrepared ? "Video lädt …" : "Video pausieren" : "Video abspielen";
                if(GUILayout.Button(text)) window.VideoRequested=!window.VideoRequested;
                GUI.enabled=enabled;
            }
        }
        void NatureCredits()
        {
            GUILayout.Label("Tieraufnahmen: echte Fotos und Videos von Wikimedia Commons. Lokal gespeichert, auch offline verfügbar.");
            GUILayout.Label("Zooübersicht und Gebäudeausschnitte: mit OpenAI Imagegen erzeugte Szenengrafik. Die Tieraufnahmen sind repräsentative Naturaufnahmen, keine Livekamera deines Geheges.",mutedStyle);
            GUILayout.Label("Manager-Rundgang: eigene räumliche Geometrie und animierte Figuren. Tierfotos stehen auf Infotafeln; echte Clips lassen sich im Gehegefenster abspielen. Kein fotorealistisches 3D-Tiermodell.",mutedStyle);
            GUILayout.Label("3D-Oberflächen: Poly Haven · CC0 1.0. Grass Path 3 / Aerial Grass Rock: Rob Tuytel. Wood Planks: Amal Kumar.",mutedStyle);
            GUILayout.BeginHorizontal();
            foreach(var texture in new[]{"grass_path_3","aerial_grass_rock","wood_planks"})
                if(GUILayout.Button(texture)) Application.OpenURL("https://polyhaven.com/a/"+texture);
            GUILayout.EndHorizontal();
            GUILayout.Label("Fotos: verkleinert und im Spiel beschnitten dargestellt. Videos: stumm auf H.264 / maximal 960 Pixel umgewandelt; beim Feldhasen wurden schwarze Ränder entfernt. Jeweilige Originallizenz gilt weiter.",mutedStyle);
            foreach(var e in natureCatalog.entries) {
                GUILayout.Space(10); GUILayout.Label(e.speciesId+": "+e.title);
                GUILayout.Label(e.author+" · "+e.license,mutedStyle);
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Fotoquelle")) Application.OpenURL(e.sourceUrl);
                if(!string.IsNullOrEmpty(e.licenseUrl) && GUILayout.Button("Fotolizenz")) Application.OpenURL(e.licenseUrl);
                GUILayout.EndHorizontal();
                if(string.IsNullOrEmpty(e.videoFile)) continue;
                GUILayout.Label(e.videoTitle+" · "+e.videoAuthor+" · "+e.videoLicense,mutedStyle);
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Videoquelle")) Application.OpenURL(e.videoSourceUrl);
                if(GUILayout.Button("Videolizenz")) Application.OpenURL(e.videoLicenseUrl);
                GUILayout.EndHorizontal();
            }
        }
    }
}
