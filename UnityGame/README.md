# Zoo Rummel – Unity-Spiel

Eigenständiges Aufbauspiel zu [PR #13](https://github.com/lukasp1209/ZooManager/pull/13), mit Spielsystemen aus den Phasen 1–4. Unity-Import, Windows-Testbuild und ein gestarteter Spieltest sind geprüft. Die WPF-Verwaltung bleibt separat.

## Starten

1. Unity Hub und **Unity 6.3 LTS / 6000.3.30f1** installieren; für Windows-Exporte Windows Build Support (Mono).
2. In Hub diesen Ordner `UnityGame` als bestehendes Projekt hinzufügen.
3. Nach dem Import **Zoo Rummel → 1 - Szene vorbereiten** wählen.
4. **Play** drücken. Die realistische Zooansicht und mitgelieferte Tieraufnahmen werden lokal geladen; kein zusätzliches Asset-Paket nötig.
5. **Zoo Rummel → 2 - Windows-Build** erstellt `Builds/Windows/ZooRummel.exe`.

## Vollbild und mehrere Zoo-Fenster

Der Zoo startet mit einer sichtbaren Managerfigur und Verfolgerkamera im randlosen Vollbild. **WASD/Pfeile** laufen, **linke Shift-Taste** beschleunigt, **rechte Maustaste ziehen** dreht die Kamera. Ein Ortsklick markiert den Weg; vor Ort öffnet **E** das Gehege, Lager, Futterbeet oder die Besucherkasse. Offene Fenster pausieren die Laufsteuerung. **M** schaltet zur bisherigen Fotokarte und zurück. **F11** wechselt in den Fenstermodus zurück. Gehege, Lagerhaus, Besucherkasse und Futterbeet sind direkt anklickbar. Es können bis zu sechs verschiebbare Spiel-Fenster gleichzeitig offen bleiben. Im Gehegefenster stehen echte Tierfotos für alle 25 Arten bereit. Ziege, Feldhase und Huhn haben zusätzlich echte Videoaufnahmen mit Wiedergabesteuerung. Ein Fotoklick vergrößert den Ausschnitt. Fenster am Titel ziehen, mit **−** minimieren, mit **×** oder **Esc** schließen. **Mausrad** verändert im Rundgang den Kameraabstand und in der Karte die Zoomstufe. **Rechte Maustaste ziehen** verschiebt nur in der Karte die Ansicht.

Lager, Kasse und Futterbeet zeigen Ausschnitte der erzeugten fotorealistischen Zooübersicht. Sämtliche Spielsysteme bleiben über die untere Leiste erreichbar. Oben rechts kann Bewegung reduziert werden. Details stehen in [Bedienung und Animationen](../docs/UX.md).

## Spielsysteme

| Fenster | Funktion |
| --- | --- |
| Gehege | Echte Tieraufnahmen betrachten; kaufen, füttern, sammeln, ausbauen, pflegen, trainieren und züchten |
| Betriebe | Futterküche, Eiskiosk, Werkstatt, Klinik, Zuchthaus, Zooschule und Artenschutz-Zentrum bauen; Produktionswarteschlangen erweitern |
| Aufträge | Schulklassen, Geburtstage, Souvenirs, Partnerzoo-Zug und Artenschutz beliefern |
| Personal | Gärtner, spezialisierte Pfleger und Tierärzte einstellen; automatische Routinen auch offline |
| Ereignisse | Drei täglich wechselnde Aufgaben aus 25 Events; zusätzliche Feste im April, Oktober und Dezember |
| Lager | Vorräte ansehen und verkaufen; Lager und Gelände ausbauen |
| Online | Mit einem HTTPS-Spielserver verbinden oder zum lokalen Zoo zurückkehren |
| Handel | Waren reservieren, anbieten, kaufen und zurücknehmen; nur im Online-Zoo |
| Verbund | Bis zu 30 Mitglieder, Futterspenden, Wochenziel, Rangliste und einmalige Wochenbelohnung; nur online |

Oben bzw. unter der Welt: kostenloses Futterbeet, einsammelbare Kasse, Tageszuschuss, drei Zoomstufen und Blättern durch die Gehege. Drei Tierarten sind anfangs vorhanden. Der Katalog enthält 25 Arten; zwölf davon werden bis Level 20 erreichbar. Zoo-Level endet bei 100, Tierart-Training bei Stufe 10. Artenschutzpunkte werden durch Zucht, Zug/Projekt und Verbund verdient und für seltene Arten gebraucht. Pro Zoo-Level gibt es einen Edelstein; ein Stein kann eine laufende Tierproduktion beenden.

Futter wächst in 15 Sekunden, Tierprodukte brauchen anfangs 12–20 Sekunden. Mehr Tiere liefern mehr Produkte und Taler. Gute Laune und Training beeinflussen Timer. Zooschulen erhöhen die Einnahmen pro Besucher. Alle Preise und Zeiten sind beschleunigte Testwerte in `Assets/Resources/rules.json`.

## Speichern

`zoo-rummel-v1.json` unter `Application.persistentDataPath` wird nach Aktionen, alle zehn Sekunden, beim Pausieren und Beenden gespeichert. Unter Windows nach der Projektvorbereitung normalerweise `%USERPROFILE%/AppData/LocalLow/ZooManager/Zoo Rummel`. Der Dateiname bleibt für vorhandene Installationen gleich; das Format hat jetzt Version 2. Phase-1-Spielstände werden automatisch erweitert. Die jeweils vorige Datei bleibt als `.backup` erhalten.

Ist der Hauptstand defekt, wird die Sicherung geladen. Sind beide unlesbar, öffnet sich ein Gast-Zoo, dessen automatische Speicherung gesperrt bleibt. Originaldateien bleiben erhalten. Offline werden höchstens acht Stunden nachgerechnet. Kasseneinnahmen, Lager und Personalroutinen sind begrenzt; Tiere sterben nicht. Eine zurückgestellte Uhr erzeugt keine zusätzlichen Einnahmen.

## Online spielen

Der Dienst unter [Server](../Server/README.md) enthält eigene, serverseitig gespeicherte Zoos. Zugangstoken kommen vom Betreiber und werden im Unity-Client nur für die Sitzung gehalten. Der Client akzeptiert ausschließlich HTTPS und prüft normale Zertifikate; er deaktiviert keine Zertifikatsprüfung.

Lokaler und Online-Zoo sind getrennt. Es gibt keinen Upload beliebiger lokaler Waren in die gemeinsame Wirtschaft. Beim Trennen wird der lokale Zoo wiederhergestellt. Online-Aktionen werden vom Server geprüft und gespeichert; bei unklarem Netzwerkstatus zunächst im Online-Reiter den Status abgleichen. Client und Server brauchen dieselbe Inhaltsversion.

## Prüfungen

Im Repository-Stamm mit .NET 8 SDK oder neuer:

```powershell
dotnet run --project GameChecks/GameChecks.csproj --configuration Release
```

Das prüft gemeinsame C#-Spiellogik, Aktionshinweise, Dateisicherung, Handel/Verbund und einen vorübergehend gestarteten HTTP-Testdienst. Testkonten und Dateien werden isoliert angelegt und danach entfernt. Ein zusätzlicher Unity-Windows-Test prüft JsonUtility, lokale Fotos, echte Videoframes und die gerenderte Oberfläche; echte Online-TLS-Verbindungen bleiben separat zu testen.

## Grenzen

Die Oberfläche verwendet weiterhin IMGUI-Spiel-Fenster; die Welt zeigt pro Bereich drei Gehege mit einfachen prozeduralen Figuren und festen Besucherwegen. Ausgearbeitete Comicgrafik, freie Geländeplanung, Touchbedienung, Audio und Mobile-Exporte sind noch nicht fertig. Eine öffentliche Bereitstellung, Spieltests, Retentionsmessung und laufende monatliche Inhaltsproduktion sind nicht erfolgt. Stand: [PLAN](../docs/PLAN.md), [Entscheidungen](../docs/DECISIONS.md), [Prüfprotokoll](../docs/PROGRESS.md).

## Herkunft der Medien

Die Zooübersicht ist eine mit OpenAI Imagegen erzeugte Szenengrafik. Die Tierfotos und Videos sind echte Wikimedia-Commons-Aufnahmen. Sie sind Referenzaufnahmen der Tierarten und zeigen keine frei animierbaren 3D-Tiere oder Livebilder eines individuellen Geheges. Die Spielwerte stehen separat daneben.

Alle Medien funktionieren offline. Unter **Quellen** stehen Autor, Lizenz und Links zu den Originalen. [Mediennachweise](Assets/StreamingAssets/MEDIA-CREDITS.txt) und Lizenztexte liegen auch im Spielpaket. Fotos bleiben unter ihrer jeweiligen Lizenz; Videokonvertierungen behalten insbesondere die jeweilige CC-BY-SA-Lizenz. Die Übersicht und Gebäudeausschnitte sind ausdrücklich als erzeugt gekennzeichnet.

Reimport: `tools/Import-NaturePhotos.ps1`, `tools/Import-NatureVideos.ps1 -Ffmpeg <Pfad>` und anschließend `tools/Export-MediaCredits.ps1`. Die Videoquelle des Feldhasen enthält schwarze Ränder; der dokumentierte Zuschnitt entfernt diese. FFmpeg wird nur zur Assetvorbereitung benötigt, nicht zum Spielen.

## Begehbarer Manager-Modus

Der Rundgang nutzt eigene 3D-Geometrie, eine gelenkig animierte Figur, CharacterController-Kollisionen und eine Verfolgerkamera mit Hindernisprüfung. Markierte Wege werden aus den tatsächlichen Kollisionen der Umgebung berechnet. Kamera und Managerposition bleiben beim Kartenwechsel erhalten. Die Position startet beim nächsten Spielstart wieder am Eingang; Wirtschaftsstände werden unverändert gespeichert.

Die Figur und Besucher sind prozedural gebaut, keine fotorealistischen Personenmodelle. Die echten Tieraufnahmen bleiben als Infotafeln und Foto-/Videoansichten erhalten. Oberflächen für Gras, Wege und Holz stammen von Poly Haven unter CC0; Quellen stehen im Spiel und in den Mediennachweisen. Texturen können mit `tools/Import-WalkingTextures.ps1` erneut importiert werden.
