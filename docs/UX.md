# Bedienung der realistischen Zooansicht

Stand: 08.12.2026. Wirtschaft, Speicherung und Serververtrag bleiben unverändert.

## Manager-Rundgang

Das Spiel startet mit einer sichtbaren, animierten Managerfigur und perspektivischer Verfolgerkamera im randlosen Vollbild. **WASD** oder **Pfeiltasten** bewegen die Figur relativ zur Kamera; **linke Shift-Taste** beschleunigt. **Rechte Maustaste ziehen** dreht die Kamera, **Mausrad** bzw. **+/−** verändert ihren Abstand. Die Kamera verkürzt ihren Abstand vor Hindernissen. Zäune, Häuser und Parkgrenzen stoppen die Figur.

Ein Klick auf ein entferntes Gehege oder auf **Kasse**, **Lager** oder **Futter** markiert einen Weg. Er wird aus den Kollisionen der aktuellen Umgebung auf einem Raster berechnet. Die goldene Linie führt um feste Hindernisse; beim Abweichen wird sie neu berechnet. In der Nähe eines Orts erscheint **E · … öffnen**. **E** oder ein erneuter Ortsklick öffnet das zugehörige Spielfenster. Fernbedienung dieser Orte über die untere Leiste wird im Rundgang durch Wegmarkierung ersetzt. Betriebe, Aufträge und weitere Verwaltungsfenster bleiben überall erreichbar.

Solange ein nicht minimiertes Fenster offen ist, pausiert die Laufsteuerung. Der Hinweis links unten erklärt dies. **Esc** schließt, **−** minimiert. Timer und Spielwirtschaft laufen weiter. Bei reduzierter Bewegung bleiben Gehen, Blickrichtung und Interaktion nutzbar; Kameraglättung entfällt und der Gang wird ruhiger.

## Fotokarte

**M** oder **Karte / Rundgang** schaltet zwischen Rundgang und der bisherigen Fotokarte um. Die Figur bleibt an ihrer Position stehen; zurück im Rundgang geht es dort weiter. Die Karte wird beim Öffnen zentriert. Dort zoomt das Mausrad, rechte Maustaste verschiebt die Ansicht, Ortsklicks öffnen Fenster direkt. Eine Tastaturumschaltung ist während geöffneter Eingabefenster gesperrt, damit Texteingaben nicht die Ansicht wechseln. Der Kopfzeilenknopf bleibt erreichbar. **F11** wechselt in beiden Ansichten zum Fenster und zurück ins Vollbild.

Bis zu sechs verschiebbare Spiel-Fenster können parallel offen bleiben. Am Titel ziehen, mit **−** minimieren, mit **×** oder **Esc** schließen. Ein erneuter Ortsklick fokussiert das bestehende Fenster. Fensterklicks werden nicht an die Szene dahinter weitergegeben.

## Tieraufnahmen

Alle 25 Arten haben ein echtes Foto. Im Gehegefenster vergrößert ein Fotoklick oder **Foto vergrößern** den Ausschnitt; derselbe Knopf stellt das ganze Bild wieder her. Tierzahl, Kapazität, Laune und Produktionszeit werden daneben als Spielwerte angezeigt. Die Aufnahme ist repräsentativ für die Art, kein Livebild individueller Tiere. Fütterung und Pflege verändern die Spielwerte, nicht den Inhalt eines aufgenommenen Films.

Ziege, Feldhase und Huhn haben zusätzlich lokale, stumme Videoaufnahmen. **Video abspielen** startet, **Video pausieren** kehrt zum Foto zurück. Bei fehlender Wiedergabe bleibt das Foto verfügbar. Minimieren, Fokusverlust und **Bewegung: reduziert** pausieren Videos; die Option zur Bewegungsreduktion bleibt lokal gespeichert. Beim Schließen werden Player und RenderTexture freigegeben.

## Zoo und Gebäude

Die Übersicht ist eine erzeugte fotorealistische Szenengrafik. Die Gebäudefenster zeigen passende Ausschnitte davon. Tierfotos auf den Gehegen wechseln mit dem Zoobereich. Die Karte bietet eine anklickbare 2,5D-Ansicht. Der Rundgang verwendet eigene räumliche Geometrie, natürlich beleuchtete Oberflächen und prozedural aufgebaute Personen. Die Tieraufnahmen sind dort als gerahmte Infotafeln eingebunden; frei animierbare fotorealistische 3D-Tiere sind weiterhin nicht enthalten.

Lager zeigt Bestände, Verkauf und Ausbau. Kasse zeigt Besucher und Eintrittseinnahmen. Futterbeet enthält Säen und Ernten. Weitere Systeme bleiben unten erreichbar. Bestätigte Gewinne erscheinen kurz in der Szene; bei reduzierter Bewegung entfallen schwebende Rückmeldungen. Aktionshinweise erklären fehlende Ressourcen, Level, Gebäude oder Wartezeit.

## Quellen und Prüfung

**Quellen** öffnet die Urheber- und Lizenzangaben aller Tieraufnahmen. Die mitgelieferten `MEDIA-CREDITS.txt` und `MediaLicenses` enthalten dieselben Herkunftsnachweise und Lizenztexte. Zum Spielen ist keine Internetverbindung erforderlich. Nur vom Spieler angeklickte Quellenlinks öffnen den Browser.

Der Entwicklungsbuild mit **-zoo-smoke** prüft alle Fotoressourcen, Urhebermetadaten, tatsächliche Videodekodierung, Pause/Freigabe, Managerbewegung, Kollisionen, Wegberechnung, Vor-Ort-Interaktionen, Kamera-/Kartenwechsel, Bild-Hotspots, parallele Fenster, Bereichswechsel, Ressourcenzählung, Speicherung und Vollbildskalierung. Er verwendet ein eigenes temporäres Speicherverzeichnis und beendet sich selbst. Bildprüfungen benötigen ein sichtbares Fenster. Die Testlogik ist in normalen Release-Builds nicht enthalten.

## Ressourcensymbole

Taler werden mit einer goldenen Münze, Futter mit einem Futtersack dargestellt. Die Symbole stehen in der oberen Ressourcenleiste, bei passenden Aktionen und im Futterbestand des Lagers. Beschriftungen bleiben erhalten; beim Darüberfahren über die Vorräte erscheint eine kurze Erklärung. Die Symbole entstehen lokal aus eigenem Zeichencode und brauchen keine zusätzlichen Fonts oder Bilddownloads. Sie werden einmal angelegt und beim Beenden freigegeben.
