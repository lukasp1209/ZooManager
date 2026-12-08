using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        string serverUrl = "https://localhost:7129", token = "";
        bool cloudConnected, cloudBusy, mustSync;
        float nextCloudPoll;
        CloudSnapshot cloud;
        ZooSimulation localZoo;

        void OnlinePanel()
        {
            GUILayout.Label("Online-Zoo und lokaler Zoo sind getrennte Spielstände. Der Server führt alle Online-Aktionen aus. Zugangstoken bleiben nur für diese Sitzung im Arbeitsspeicher.");
            GUI.enabled = !cloudBusy;
            if (!cloudConnected)
            {
                GUILayout.Label("Serveradresse (HTTPS)", mutedStyle); serverUrl = GUILayout.TextField(serverUrl, 200);
                GUILayout.Label("Dein Zugangstoken", mutedStyle); token = GUILayout.PasswordField(token, '•', 256);
                if (GUILayout.Button("Mit Online-Zoo verbinden")) { Save(); StartCoroutine(CloudRequest(null)); }
            }
            else
            {
                GUILayout.Label("Verbunden als " + cloud.playerId + ". Dein Zoo wird automatisch aktualisiert.");
                if (GUILayout.Button("Status abgleichen")) StartCoroutine(CloudRequest(null));
                if (GUILayout.Button("Zum lokalen Zoo zurückkehren"))
                {
                    cloudConnected = false; mustSync = false; cloud = null; token = "";
                    simulation = localZoo; localZoo = null; simulation.Advance(Now); popups.Clear(); RefreshHabitats(); SetNotice("Willkommen zurück in deinem lokalen Zoo.");
                }
            }
            GUI.enabled = true;
        }

        IEnumerator CloudRequest(GameCommand command)
        {
            if (cloudBusy) yield break;
            if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var address) || address.Scheme != "https" ||
                address.UserInfo.Length > 0 || address.Query.Length > 0 || address.Fragment.Length > 0 || token.Length < 32)
            { SetNotice("HTTPS-Serveradresse und gültigen Zugangstoken eingeben.", true); yield break; }
            cloudBusy = true;
            var before = new FeedbackSnapshot(simulation);
            string url = serverUrl.TrimEnd('/') + (command == null ? "/api/state" : "/api/command");
            try
            {
            using (var request = new UnityWebRequest(url, command == null ? "GET" : "POST"))
            {
                request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 15; request.redirectLimit = 0;
                request.SetRequestHeader("Authorization", "Bearer " + token);
                if (command != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(command)));
                    request.SetRequestHeader("Content-Type", "application/json");
                }
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    mustSync = cloudConnected && request.responseCode != 400;
                    SetNotice(request.responseCode == 401 ? "Zugang abgelaufen oder Token ungültig. Im Online-Reiter neu verbinden." : request.responseCode == 409 ? "Dein Online-Zoo hat sich geändert. Bitte den Status abgleichen." :
                        request.responseCode == 400 && command != null && !string.IsNullOrEmpty(ActionHint(command)) ? ActionHint(command) : "Verbindung oder Aktion fehlgeschlagen. Im Online-Reiter den Status abgleichen.", true);
                }
                else
                {
                    try
                    {
                        var snapshot = JsonUtility.FromJson<CloudSnapshot>(request.downloadHandler.text);
                        if (snapshot == null || snapshot.state == null || snapshot.market == null || snapshot.guilds == null || snapshot.contentVersion != simulation.Rules.contentVersion) throw new ArgumentException();
                        var online = new ZooSimulation(simulation.Rules, snapshot.state.lastSeen, snapshot.state);
                        bool connecting = !cloudConnected, recovering = mustSync;
                        if (connecting) { localZoo = simulation; popups.Clear(); }
                        cloud = snapshot; simulation = online; cloudConnected = true; mustSync = false;
                        RefreshHabitats();
                        if (command != null) ShowSuccess(command, before);
                        else if (connecting || recovering) SetNotice(connecting ? "Willkommen in deinem Online-Zoo!" : "Verbindung wieder da. Du kannst weiterspielen.");
                    }
                    catch (Exception ex) when (ex is ArgumentException || ex is NullReferenceException)
                    { mustSync = cloudConnected; SetNotice("Serverantwort passt nicht zur Spielversion. Bitte aktualisieren.", true); }
                }
            }
            }
            finally { cloudBusy = false; nextCloudPoll = Time.unscaledTime + 5; }
        }
    }
}
