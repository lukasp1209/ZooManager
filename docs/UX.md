# Bedienung der realistischen Zooansicht

Stand: 08.12.2026. Wirtschaft, Speicherung und Serververtrag bleiben unverändert.

Das Spiel startet im randlosen Vollbild. **F11** wechselt zum Fenster, **Mausrad** zoomt, **rechte Maustaste ziehen** verschiebt die Ansicht. **Übersicht** setzt Verschiebung und Zoom zurück. Gehege, Tierfoto-Karten, Lager, Kasse und Futterbeet lassen sich anklicken. Die Klickflächen und Schilder verwenden dieselben Bildkoordinaten, auch bei nativer Monitorauflösung.

Bis zu sechs verschiebbare Spiel-Fenster können parallel offen bleiben. Am Titel ziehen, mit **−** minimieren, mit **×** oder **Esc** schließen. Ein erneuter Ortsklick fokussiert das bestehende Fenster. Fensterklicks werden nicht an die Szene dahinter weitergegeben.

## Tieraufnahmen

Alle 25 Arten haben ein echtes Foto. Im Gehegefenster vergrößert ein Fotoklick oder **Foto vergrößern** den Ausschnitt; derselbe Knopf stellt das ganze Bild wieder her. Tierzahl, Kapazität, Laune und Produktionszeit werden daneben als Spielwerte angezeigt. Die Aufnahme ist repräsentativ für die Art, kein Livebild individueller Tiere. Fütterung und Pflege verändern die Spielwerte, nicht den Inhalt eines aufgenommenen Films.

Ziege, Feldhase und Huhn haben zusätzlich lokale, stumme Videoaufnahmen. **Video abspielen** startet, **Video pausieren** kehrt zum Foto zurück. Bei fehlender Wiedergabe bleibt das Foto verfügbar. Minimieren, Fokusverlust und **Bewegung: reduziert** pausieren Videos; die Option zur Bewegungsreduktion bleibt lokal gespeichert. Beim Schließen werden Player und RenderTexture freigegeben.

## Zoo und Gebäude

Die Übersicht ist eine erzeugte fotorealistische Szenengrafik. Die Gebäudefenster zeigen passende Ausschnitte davon. Tierfotos auf den Gehegen wechseln mit dem Zoobereich. Diese Darstellung bietet eine anklickbare 2,5D-Ansicht; sie ist keine frei begehbare fotorealistische 3D-Welt. Die frühere Grundformenwelt bleibt im Quellcode als Rückfallansicht bei fehlender Umgebung erhalten und wird im ausgelieferten Naturmodus ausgeblendet.

Lager zeigt Bestände, Verkauf und Ausbau. Kasse zeigt Besucher und Eintrittseinnahmen. Futterbeet enthält Säen und Ernten. Weitere Systeme bleiben unten erreichbar. Bestätigte Gewinne erscheinen kurz in der Szene; bei reduzierter Bewegung entfallen schwebende Rückmeldungen. Aktionshinweise erklären fehlende Ressourcen, Level, Gebäude oder Wartezeit.

## Quellen und Prüfung

**Quellen** öffnet die Urheber- und Lizenzangaben aller Tieraufnahmen. Die mitgelieferten `MEDIA-CREDITS.txt` und `MediaLicenses` enthalten dieselben Herkunftsnachweise und Lizenztexte. Zum Spielen ist keine Internetverbindung erforderlich. Nur vom Spieler angeklickte Quellenlinks öffnen den Browser.

Der Entwicklungsbuild mit **-zoo-smoke** prüft alle Fotoressourcen, Urhebermetadaten, tatsächliche Videodekodierung, Pause/Freigabe, Bild-Hotspots, parallele Fenster, Bereichswechsel, Ressourcenzählung, Speicherung und Vollbildskalierung. Er verwendet ein eigenes temporäres Speicherverzeichnis und beendet sich selbst. Bildprüfungen benötigen ein sichtbares Fenster. Die Testlogik ist in normalen Release-Builds nicht enthalten.

## Ressourcensymbole

Taler werden mit einer goldenen Münze, Futter mit einem Futtersack dargestellt. Die Symbole stehen in der oberen Ressourcenleiste, bei passenden Aktionen und im Futterbestand des Lagers. Beschriftungen bleiben erhalten; beim Darüberfahren über die Vorräte erscheint eine kurze Erklärung. Die Symbole entstehen lokal aus eigenem Zeichencode und brauchen keine zusätzlichen Fonts oder Bilddownloads. Sie werden einmal angelegt und beim Beenden freigegeben.

