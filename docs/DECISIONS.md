# Entscheidungen

Stand: 2026-12-08. Die frühere Beschränkung auf den Phase-1-Prototyp wurde durch den ausdrücklichen Folgeauftrag für Phasen 2–4 erweitert.

## Architektur und Referenz

Die Struktur orientiert sich an [RettungsSim](https://github.com/frodoTheRat/RettungsSim): Engine ohne UI-Abhängigkeit, Inhalte in JSON, deutsche Spieltexte und nachvollziehbare Projektdokumentation. Keine fremden Figuren oder medizinischen Inhalte übernommen.

`UnityGame/Assets/Scripts/Core` enthält die gemeinsamen Quellen. `GameCore` kompiliert dieselben Dateien für .NET Standard 2.1 mit C# 9; Unity nutzt sie direkt. `Server` referenziert den Kern und verwaltet Transaktionen, `GameChecks` prüft Kern und Dienst. WPF und SQLite bleiben davon getrennt. Die Regeln für Klima, Wasser, Fläche und Gehegekapazität entsprechen der ursprünglichen Gehegevalidierung.

## Darstellung

Unity 6.3 LTS / 6000.3.30f1, Built-in Render Pipeline. Auf ausdrücklichen Wunsch des Nutzers ist die Hauptdarstellung jetzt eine anklickbare fotorealistische 2,5D-Zooansicht mit echten Tierfotos und lokalen Videos. Die Übersicht wurde mit dem integrierten Imagegen-Tool erzeugt; Fotos für 25 Arten und Videos für die drei Startarten stammen von Wikimedia Commons. Quellen, Autoren, Änderungen und Originallizenzen werden im Spiel und als Datei mitgeliefert. Hintergrund und Trefferflächen verwenden dieselbe normierte Bildkoordinate. Zoom und Verschiebung verändern beide gemeinsam.

Die vorherigen Grundformen sind bei vollständigen Medien ausgeblendet. Gebäude zeigen Ausschnitte der erzeugten Umgebung, Tierfenster echte Referenzaufnahmen. Ein Tierkauf ändert die Spielwerte; der Inhalt eines Naturfilms bleibt unverändert. Frei animierbare fotorealistische 3D-Tiere sind nicht Teil dieser gewählten Darstellung. Videoplayer werden nur auf Wunsch gestartet, bei Minimieren, Fokusverlust oder Bewegungsreduktion pausiert und beim Schließen freigegeben. H.264 Baseline / 30 fps vermeidet die Windows-Decoderwarnungen der ersten Konvertierung. Medien und Importe sind unter [MEDIA.md](MEDIA.md) dokumentiert.

IMGUI hält die Desktop-Oberfläche ohne zusätzliche UI-Pakete bedienbar. Für Mobile und umfassende Barrierefreiheit muss sie ersetzt werden. Unity wurde inzwischen installiert. Editorimport, Windows-Build und isolierte Laufzeit-/Bildprüfungen sind erfolgt; siehe PROGRESS.md.

## Wirtschaft und Inhalte

25 Arten, davon zwölf bis Level 20, weitere bis Level 90; Zoo-Level maximal 100. Preise und Timer sind Testwerte in `rules.json`. Tiere liefern beim Einsammeln Taler, XP und handelbare Produkte. Gebäude verarbeiten Produkte; Zooschulen erhöhen Einnahmen pro Besucher, das Artenschutz-Zentrum erlaubt den Projektauftrag. Keine Echtgeldkäufe eingebaut.

Personal arbeitet in zeitlich definierten Intervallen, auch offline. Einnahmen und Arbeitszyklen werden chronologisch verarbeitet, damit kleine und große Zeitschritte dasselbe Ergebnis liefern. Löhne sind durch vorhandene Kasseneinnahmen begrenzt. Lager und Kasse stoppen unendliches Ansammeln. Kostenloses Saatgut, Warenverkauf und täglicher Zuschuss verhindern einfache Sackgassen.

Die 25 regulären Ereignisse sind wiederkehrende Ressourcenaufgaben, keine 25 individuellen Minispiele oder aufwendigen Animationen. Drei Saisonaufgaben ergänzen den Kalender. Ereignisse und Tageszuschüsse verwenden UTC-Tage, Verbünde UTC-Wochen ab Montag.

## Speicherung und Migration

Lokaler Dateiname bleibt `zoo-rummel-v1.json`, Formatversion ist 2. Vorhandene Phase-1-Tiere werden ohne Verlust übernommen. Neue Arten dürfen im Katalog angehängt werden; bestehende Reihenfolge und IDs bleiben stabil. Bedeutende Änderungen an alten Regeln brauchen eine eigene Migration. Client und Server prüfen dieselbe Inhaltsversion.

Schreibvorgänge verwenden temporäre Datei und atomaren Austausch mit Sicherung. Unlesbare lokale Stände werden nicht mit einem neuen Zoo überschrieben. Der Server startet bei zwei unlesbaren Weltdateien nicht als leere Ersatzwelt.

## Online-Wirtschaft

Der Server führt Aktionen selbst mit seiner Uhr aus. Lokale Spielstände werden nicht hochgeladen; dadurch können lokale Zeit- oder Dateimanipulationen keine Waren in den gemeinsamen Handel einschleusen. Der Client hält Online- und lokalen Zoo getrennt.

Ein Prozess verwaltet eine kleine JSON-Welt unter Sperre. Transaktionen werden an einer Kopie berechnet und erst nach erfolgreichem Schreiben übernommen. Marktware bleibt bis Kauf oder Storno reserviert; gleichzeitige Käufer können sie nicht doppelt erhalten. Revisionen verhindern verlorene Änderungen, die letzte Request-ID verhindert doppelte Wiederholung. Wochenbelohnungen werden am Konto geführt, damit Verbundwechsel sie nicht zurücksetzen.

Das ist für private Spieltests angemessen. Eine Datenbank, reguläre Kontenverwaltung, Beobachtbarkeit und Lasttests sind vor einem öffentlichen Start erforderlich. Noch kein Hosting oder Launch erfolgt.

## Verbindungen und Zugang

Betreiber provisionieren eindeutige zufällige Bearer-Tokens über Umgebungsvariablen; keine Tokens im Repository oder im Unity-Spielstand. Unity akzeptiert ausschließlich HTTPS und normale Zertifikatsprüfung. Öffentliches HTTP wird vom Dienst abgewiesen; Loopback-HTTP bleibt für Integrationstests bzw. einen lokalen TLS-Reverse-Proxy möglich.

Die automatische Sicherheitsprüfung hat eine globale Unity-Freigabe für HTTP abgelehnt. Diese Einstellung wurde nicht übernommen. Lokale Zertifikate müssen manuell vertrauenswürdig eingerichtet werden.

## Tests und Grenzen

Die Prüfungen verwenden dieselben Core-Dateien und einen echten gestarteten HTTP-Dienst. Sie prüfen insbesondere Zeitgrenzen, Migration, Produktionswarteschlangen, Gehege, Zucht, atomaren Handel, konkurrierende Käufer, Wochenbelohnungen, Datei-Schreibfehler und Authentifizierung. Der Lauf erzeugt isolierte Zufallstokens und temporäre Daten, die wieder entfernt werden.

Der JSON-Testadapter verwendet System.Text.Json, Unity verwendet JsonUtility. Die .NET-Prüfungen werden inzwischen durch Unity-Import, Windows-Build, JsonUtility-Roundtrip und isolierte Bildprüfungen ergänzt. Echte TLS-, Mobile- und unabhängige Spielertests bleiben offen. Laufende monatliche Inhaltsproduktion ist eine Betriebsaufgabe und nicht durch einen einmaligen Codeänderung erledigt.

## Animation und UX

Die Darstellung erhält einen eigenen read-only Hinweiszugang (CommandHint), der keine Zeit fortschreibt und keine Ressourcen bucht. Der Kern bzw. Server prüft jede ausgeführte Aktion weiterhin selbst. Die Oberfläche nutzt Hinweise für deaktivierte Aktionen und verständliche Gründe. Vorschau und Ausführung werden anhand typischer Fälle gegengeprüft.

Animationen bleiben rein visuell. Ein erfolgreicher bestätigter Befehl erzeugt Tierreaktionen und eine begrenzte Anzahl kurzlebiger Rückmeldungen. Kamera und Besucher werden bei Gehegeänderungen nicht neu erzeugt. Die Option für reduzierte Bewegung wird lokal gespeichert und verändert keine Wirtschaftsdaten.

Der ausschließlich in Editor-/Entwicklungsbuilds enthaltene Spieltest verwendet einen eigenen temporären Spielstand. Er prüft ausdrücklich gerenderte UI und Bildinhalt, damit ein schwarzes Bild aus einem versteckten Fenster nicht als Sichtprüfung durchgeht.

## Vollbild und parallele Zoo-Fenster

Der Folgeauftrag erweitert den Desktop zu einer vollständigen Zooansicht. Mehrere Fenster bedeuten hier verschiebbare In-Game-Fenster. Der Windows-Start verwendet randloses Vollbild mit nativer Auflösung; F11 bleibt als Rückweg zum Fenstermodus verfügbar.

Nahansichten haben eigene RenderTextures und rein visuelle Modellkopien. Alle Aktionen und Timer beziehen sich weiterhin auf dieselbe ZooSimulation. Die Vorschaukopien liegen auf einer von Hauptkamera und Weltklicks ausgeschlossenen Ebene. Damit bleiben sie beim Blättern unabhängig von den drei sichtbaren Hauptgehegen und können keine zweite Wirtschaft starten.

Bis zu sechs Fenster begrenzen den Grafikbedarf. Minimierte Kameras rendern nicht weiter; Schließen entfernt Modellkopie und Kamera und gibt die RenderTexture frei. Fensterklicks sind von Weltklicks getrennt. Gehege und Lager passen standardmäßig nebeneinander; fester Header und Navigation bleiben erreichbar.

Der Build braucht keine neuen externen Pakete. Die bisherigen Speicherdaten und der Serververtrag bleiben unverändert. Das Windows-Testprogramm prüft zusätzlich echte Gehege-/Gebäuderays, einzelne Tierauswahl, gleichzeitige Fenster, einen Bereichswechsel mit offener Vorschau und den Vollbildwechsel bei tatsächlicher Monitorauflösung.

## Manager-Rundgang

Auf ausdrücklichen Folgeauftrag ist die Standardperspektive jetzt eine sichtbare Managerfigur mit Verfolgerkamera. Eine reine Hintergrundgrafik eignet sich nicht für frei begehbare Perspektiven; deshalb nutzt der Rundgang eigene 3D-Geometrie mit natürlich beleuchteten CC0-Oberflächen. Die bisherigen Medien bleiben als Fotokarte, Infotafeln und Gehegeaufnahmen verfügbar. Prozedurale Figuren erlauben Gelenkanimationen ohne neue Modell-/Rig-Importer oder Paketabhängigkeiten; sie sind ausdrücklich keine fotorealistischen Menschenmodelle.

WASD/Pfeile bewegen einen CharacterController mit Schwerkraft, E öffnet physische Orte nur in der Nähe. Geöffnete Fenster pausieren die Figur und halten Text- und Verwaltungsbedienung sicher. M wechselt die Ansicht, ohne Position oder Spielstand zurückzusetzen. Der frei bewegliche Kameraabstand wird vor Hindernissen begrenzt. Markierte Wege verwenden eine aus Collider-Prüfungen gebildete Rasterkarte mit Breitensuche; bei Positionswechsel wird der verbleibende Weg neu berechnet, bei Gehegeumbauten die Kollisionskarte erneuert. Es gibt keine automatische Spielerbewegung. Die kleinen festen Zoobereiche benötigen dafür kein zusätzliches Navigationspaket.
