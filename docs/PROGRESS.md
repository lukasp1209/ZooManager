# Fortschritt

Stand: 2026-12-08.

## Aktueller Ausbau: Vollbild und interaktive Zoo-Orte

Der Zoo nutzt jetzt die komplette Spielfläche. Die normale Windows-Version startet im randlosen Vollbild mit nativer Auflösung; F11 oder der Headerknopf wechselt zurück zum Fenstermodus. Bereichswechsel, Zoom und Ressourcen sind in einer festen Kopfzeile erreichbar.

Gehege, Lagerhaus, Besucherkasse und Futterbeet sind über echte 3D-Klicks und beschriftete Schilder erreichbar. Bis zu sechs In-Game-Fenster können gleichzeitig geöffnet bleiben. Sie sind verschiebbar, minimierbar und schließbar. Gehege und Lager passen standardmäßig nebeneinander; die feste untere Navigation öffnet die übrigen Spielsysteme.

Gehegefenster haben eigene animierte Nahkameras. Tiere lassen sich darin einzeln auswählen, näher betrachten und aus einer gedrehten Perspektive ansehen. Die Nahansicht bleibt beim Bereichswechsel bestehen. Fütterung, Sammeln, Pflege, Training, Medizin, Zucht und Kauf verwenden weiterhin denselben Spielstand. Die einzelnen Tiere werden bislang nur für die Ansicht unterschieden; Aktionen gelten wie bisher für das gesamte Gehege.

Lager, Eingang/Kasse und Futterbeet haben eigene bewegte Vorschauen. Die Lagertür reagiert auf passende Aktionen; am Eingang bewegt sich das Drehkreuz. Minimierte Kameras pausieren; Schließen gibt Weltkopie, Kamera und RenderTexture frei. Fensterklicks lösen keine Aktion im dahinter liegenden Zoo aus.

Details: [UX und Bedienung](UX.md), [Spielstart](../UnityGame/README.md).

## Geprüft: Unity und Windows

Unity 6000.3.30f1 importiert und kompiliert das Projekt. Entwicklungs- und normale Windows-Version bauen erfolgreich, ohne C#- oder Shaderfehler. Aktuelles Buildprotokoll: `UnityGame/Logs/codex-windows-final.log` (lokal, nicht versioniert).

Der sichtbare, isolierte Windows-Spieltest besteht **26 Prüfungen**:
- Startwelt mit drei Tieren und Besuchern
- Zoo-Kamera nutzt die gesamte Spielfläche
- Lagerhaus ist direkt in der Welt anklickbar
- Besucherkasse ist direkt in der Welt anklickbar
- Echter Gehege-Ray erkennt die angeklickte Tierart
- Weltklick öffnet das Gehegefenster
- Nahansicht rendert lebende Tiere in eigener Kamera
- Erneuter Klick fokussiert das vorhandene Fenster
- Tier in der Nahansicht ist direkt anwählbar
- Mehrere Ansichten buchen eine Fütterung nur einmal
- Kauf aktualisiert Welt und offene Nahansicht
- Kamera und Besucher bleiben erhalten
- Gehegefenster bleibt beim Wechsel des Zoobereichs korrekt
- Lager und Gehege sind gleichzeitig geöffnet
- Gehege und Lager stehen standardmäßig nebeneinander
- Fensterklick wird nicht an den Zoo dahinter weitergegeben
- Minimierte Fenster pausieren ihre Vorschaukamera
- Besucherkasse hat eine eigene animierte Nahansicht
- Schließen gibt Kamera, Weltkopie und RenderTexture frei
- Reduzierte Bewegung gilt auch in der Tier-Nahansicht
- F11 aktiviert echtes Vollbild
- Weltklick funktioniert auch nach der Vollbild-Skalierung
- F11 kehrt in den Fenstermodus zurück
- Spielstand-Roundtrip mit Unity JsonUtility
- Gerenderte Oberfläche ist sichtbar und nicht schwarz
- Keine Unity-Laufzeitfehler

Der Test prüft den tatsächlichen F11-Wechsel und Weltklicks nach der Skalierung auf native Monitorauflösung. Dashboard, Gehege-Nahansicht, parallele Gehege-/Lagerfenster, Kasse und Vollbild wurden als gerenderte Bilder visuell kontrolliert. Der Test verwendet einen eigenen temporären Spielstand, beendet sich selbst und verändert keinen normalen Spielstand oder die persönliche Option für reduzierte Bewegung.

Die vorher vorhandenen **108 .NET-Prüfungen** für Spiellogik, Aktionshinweise, Migration, Dateisicherung, Handel, Verbund und HTTP-Dienst waren erfolgreich. In diesem Ausbauschritt wurden weder die gemeinsamen Core-Quellen noch der Serververtrag oder WPF verändert; gezielt erweitert wurde deshalb der echte Unity-Spieltest.

## Lokale Ergebnisse

- Normales Spiel: `UnityGame/Builds/Windows/ZooRummel.exe`
- Vollständiges portables Paket: `UnityGame/Builds/ZooRummel-Windows.zip`
- Isolierter Testbuild: `UnityGame/Builds/Smoke/ZooRummel.exe -zoo-smoke`
- Testbericht und Bilder: `UnityGame/Builds/Smoke/Reports`

Das ZIP vollständig entpacken; die EXE braucht die enthaltenen Datenordner und DLLs. Builddateien, Testberichte und lokale Spielstände werden nicht ins Repository übernommen. Kein Push, PR-Merge, Hosting oder öffentlicher Release erfolgt.

## Weiterhin vorhandene Systeme

25 Arten mit Freischaltungen bis Level 100, Lager und Verkauf, Produktionsgebäude, Aufträge, Personal, Tierpflege und Training, Klinik, Zucht, Zug sowie reguläre und saisonale Ereignisse bleiben erhalten. Der optionale ASP.NET-Dienst verwaltet getrennte Online-Zoos, serverseitige Aktionen, Handel und Verbünde. WPF-Verwaltung und Datenbank bleiben separat.

## Offen

Online-HTTPS zwischen Unity und Dienst, Mobile/Touch, vollständige Barrierefreiheit, freie Wegeplanung, finale Figuren/Animationen, Audio sowie Langzeit- und Lasttests sind nicht abschließend geprüft bzw. umgesetzt. Hosting, reguläres Kontensystem und laufender Betrieb sind nicht eingerichtet. Die Retentions-Prüfpunkte und zehn unabhängigen Spieltests aus der ursprünglichen Roadmap bleiben offen.

## Realistische Foto- und Videofassung – 08.12.2026

Auf Nutzerwahl ist die Hauptansicht jetzt eine erzeugte fotorealistische Zooübersicht mit echten Tieraufnahmen. Für alle 25 Arten liegen Fotos mit Quellen und Lizenz vor, für Ziege, Feldhase und Huhn zusätzlich lokale Videos. Gehegefenster, Lager, Futterbeet, Kasse und parallele Spiel-Fenster bleiben bedienbar. Tieraufnahmen sind repräsentativ; frei animierbare fotorealistische 3D-Tiere sind nicht enthalten. Die früher dokumentierten Grundformenanimationen sind im Naturmodus ausgeblendet.

Windows-Release und Entwicklungsbuild wurden mit Unity 6000.3.30f1 erfolgreich erstellt. Der abschließende sichtbare Spieltest besteht **28/28 Prüfungen**: Fotoressourcen und Rechteangaben für alle Arten, tatsächliche bewegte Decoderframes aller drei Clips, Pause bei Minimieren und reduzierter Bewegung, Freigabe beim Schließen, identische Gehegezuordnung beim Bereichswechsel, einmalige Futterbuchung, parallele Fenster, Klicks nach Bildverschiebung/Zoom, F11 und native Vollbild-Hotspots, JsonUtility und sichtbare Bildschirmbilder. Keine Laufzeitfehler und keine Decoderwarnungen nach der Baseline-Konvertierung. Screenshots von Übersicht, Tierfoto, Video und Lager wurden visuell geprüft; Bildproportionen und abgeschnittene Unterschriften dabei korrigiert.

Die vorherigen 108 .NET-Prüfungen wurden in diesem Schritt nicht erneut ausgeführt: Core, Server und Speicherformat blieben unverändert. Unabhängige Spielertests, andere Rechner/Video-Treiber, Mobile und Online-HTTPS-End-to-End bleiben offen. Quellen und Erzeugung stehen in [MEDIA.md](MEDIA.md).

## Ressourcenanzeigen – 08.12.2026

Münz- und Futtersacksymbole ergänzen Ressourcenleiste, Aktionsbuttons und Lagerbestand. Beide behalten ihre Textbeschriftung; Vorräte haben erklärende Tooltips. Windows-Release und Entwicklungsbuild erfolgreich erstellt, alle 28 vorhandenen Unity-Spielprüfungen bestanden. Übersicht und parallele Gehege-/Lagerfenster wurden visuell auf Lesbarkeit und Platz geprüft. Core und Spielregeln bleiben unverändert.

## Begehbarer Manager-Rundgang – 08.12.2026

Standard ist eine sichtbare Managerfigur mit Gelenkanimation, kamerabezogener WASD-/Pfeilsteuerung, schnellerem Gang per linker Shift-Taste, Verfolgerkamera, Blick-/Abstandssteuerung und festen Kollisionen. Gehege, Besucherkasse, Lager und Futterbeet werden zu Fuß erreicht und vor Ort mit E geöffnet. Entfernte Ortsklicks markieren einen aus der aktuellen Collider-Umgebung berechneten Weg. Fenster pausieren die Laufsteuerung; ein sichtbarer Hinweis erklärt Schließen und Minimieren. M erhält die Figurposition beim Wechsel zur Fotokarte und zurück.

Die 3D-Umgebung nutzt natürlich beleuchtete CC0-Texturen von Poly Haven. Manager und Besucher sind prozedurale Figuren; Tierfotos stehen auf Infotafeln, echte Clips bleiben in den Gehegefenstern. Die 3D-Grafik hat Prototypcharakter und enthält keine frei animierbaren fotorealistischen Tiermodelle. Quellen und Lizenznachweise wurden erweitert.

Windows-Prüfbuild und Release wurden erfolgreich mit Unity 6000.3.30f1 gebaut. **59/59 Prüfungen bestanden**, darunter 31 Managerprüfungen zusätzlich zu den bisherigen 28 Foto-/Video-/Fensterprüfungen. Geprüft wurden tatsächliche CharacterController-Bewegung und Laufanimation, perspektivische Verfolgerkamera, Mausrotation, räumlicher Gehegeklick, abgefangene HUD-Klicks, Zaun-/Grenzkollisionen, Wegberechnung und tatsächliches Ablaufen der erzeugten Wege zu allen vier Ortsarten, korrekte E-Fenster, Bewegungssperre während Fensterbedienung, reduzierte Bewegung und Positionsbeibehaltung beim Kartenwechsel. Keine Unity-Laufzeitfehler. Start, Gehege, Besucherkasse und Rückkehransicht wurden per Screenshot visuell geprüft; der normale Release zusätzlich im nativen 3440×1440-Vollbild.

Der Test nutzt einen isolierten Spielstand. Die normalen Wirtschaftsspielstände und ihr Format bleiben erhalten; die Managerposition startet beim nächsten Spielstart wieder am Eingang. Core und Server wurden nicht geändert; die früheren 108 .NET-Prüfungen wurden deshalb nicht wiederholt. Andere Rechner, Gamepad/Touch, finale Figuren-/Umgebungsassets und fotorealistische 3D-Tiere bleiben offen.
