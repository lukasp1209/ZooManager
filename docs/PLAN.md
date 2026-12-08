# Zoo Rummel – Umsetzungsplan

Grundlage: [PR #13](https://github.com/lukasp1209/ZooManager/pull/13). Unity vom Nutzer bestätigt; Phasen 2–4 ausdrücklich zur weiteren Umsetzung beauftragt. Struktur wie RettungsSim: gemeinsamer UI-unabhängiger Kern, JSON-Inhalte, Plan, Entscheidungen und Fortschritt.

## Phase 1 – Prototyp

- [x] Bauernhof, drei Starttierarten, Futter, Produktion, Besucher und Kasse
- [x] Isometrische Laufzeitwelt und drei Zoomstufen
- [x] Lokale Spielstände, Sicherung und Offline-Zeit
- [x] Unity-Import, gestarteten Windows-Spielbuild und JsonUtility prüfen
- [ ] Zehn Testpersonen den Kernloop spielen lassen

## Phase 2 – MVP-Systeme

- [x] Zwölf Tierarten bis Level 20 und echte Freischaltungen
- [x] Produktionsgebäude, seriell arbeitende Warteschlangen, Gebäudestufen 1–3
- [x] Futterküche, Eiskiosk, Souvenirwerkstatt und Auftragsbrett
- [x] Lagerkapazität, Warenverkauf, Lager- und Geländeausbau
- [x] Gehegestufen 1–5, Laune, Pflege, Training und Tierartstufen 1–10
- [x] Edelsteine durch Levelaufstieg und optionale Timerbeschleunigung
- [x] 25 täglich wechselnde Ereignisaufgaben mit Gags
- [x] Spielbare Bedienaktionen für diese Systeme im Unity-Code
- [ ] Ausgearbeitete Comicgrafik und eine für Mobile geeignete Oberfläche
- [ ] Mobile-Export, Audio und tatsächliche Spieltests
- [ ] Balancing und freiwillige tägliche Rückkehr durch Testpersonen prüfen

## Phase 3 – Soft-Launch-Systeme

- [x] Weitere Tierarten und Freischaltungen bis Level 45
- [x] Gärtner, spezialisierte Pfleger, Tierarzt und begrenzte laufende Löhne
- [x] Klinik, Medizin, Zucht, Jungtiere und Artenschutzpunkte
- [x] Partnerzoo-Auftrag mit acht Stunden Abklingzeit
- [x] Eigene Online-Spielstände mit authentifiziertem, serverautoritativem ASP.NET-Dienst
- [x] Revisionen, wiederholbare Requests ohne Doppelbuchung und Trennung lokaler/Online-Wirtschaft
- [x] HTTP-Integrationstests und persistente Serverwelt
- [ ] HTTPS-Verbindung aus Unity und unterbrochene Verbindungen im Editor testen
- [ ] Hosting, reale Zertifikate, Kontenverwaltung und Betrieb einrichten
- [ ] Soft-Launch mit echten Spielern und Retentionsmessung durchführen

## Phase 4 – Verbund, Handel und Saison

- [x] 25 Arten insgesamt, Leveldeckel 100 und seltene Arten über Artenschutzpunkte
- [x] Handel zwischen Konten mit reservierten Waren und atomarer Kauftransaktion
- [x] Verbünde bis 30 Mitglieder, Rangliste, Wochenaufgabe und einmalige Kontobelohnung
- [x] Saisonfeste im April, Oktober und Dezember
- [x] Erweiterbarer JSON-Katalog mit sicherem Anhängen neuer Tierarten
- [ ] Ausgearbeitete Themenwelten, Großprojekte und endgültige Grafiken
- [ ] Öffentlichen Launch, Lasttests und Betriebswerkzeuge abschließen
- [ ] Monatlich neue Inhalte tatsächlich produzieren und veröffentlichen

Die implementierten Mechaniken sind ein technischer Entwicklungsstand. Die ursprünglichen Prüfpunkte, Spielertests und der reale Betrieb sind weiterhin offen; Phase 2–4 werden deshalb nicht pauschal als abgeschlossen bezeichnet. Freie Wegeplanung und Gebäudeplatzierung bleiben ebenfalls offen.

## Ausbau – Animation und UX

- [x] Tierreaktionen, Besucher-Gehzyklen und wachsende Futterpflanzen
- [x] Ruhigere Detailansicht, Statusanzeigen und konkrete Aktionshinweise
- [x] Teilweise Weltaktualisierung ohne Neustart von Kamera und Besuchern
- [x] Reduzierte Bewegung und anhaltende Speicherwarnungen
- [x] Automatisierter Windows-Spieltest und Sichtprüfung eigener Spielbilder

Details: [UX und Animationen](UX.md).

## Ausbau – Vollbild und interaktive Orte

- [x] Randloses Vollbild, F11-Umschalter und vollständige Zoo-Spielfläche
- [x] Gehege, Lager, Kasse und Beet direkt in der 3D-Welt anklicken
- [x] Bis zu sechs verschiebbare, minimierbare und schließbare Spiel-Fenster
- [x] Animierte Nahkameras, einzelne Tiere auswählen und Ansicht drehen
- [x] Geöffnete Gehegeansichten unabhängig vom aktuellen Zoobereich erhalten
- [x] Gemeinsamer Spielstand ohne doppelte Ressourcenbuchungen
- [x] Mausbedienung, Kamera verschieben und dauerhaft erreichbare Navigation
- [x] Windows-Spieltests mit Raycasts, parallelen Fenstern, Ressourcenfreigabe und Vollbild-Skalierung

## Ausbau – echte Tieraufnahmen

- [x] Fotorealistische, erzeugte Zooübersicht mit gemeinsamen Bild- und Klickkoordinaten
- [x] Echte Tierfotos für alle 25 Arten, lokale Videos für Ziege, Feldhase und Huhn
- [x] Fotovergrößerung, Videosteuerung, Pause und Ressourcenfreigabe
- [x] Gebäudeansichten als Ausschnitte der realistischen Umgebung
- [x] Offline verfügbare Medien, Urhebernachweise und Lizenztexte
- [x] Windows-Tests mit echter Videodekodierung und Vollbild-Hotspots

Die vorherigen Häkchen für animierte 3D-Nahkameras dokumentieren den früheren Stand; die ausgelieferte Hauptansicht nutzt jetzt die vom Nutzer gewählte Foto-/Video-Darstellung.

## Ausbau – Managerperspektive

- [x] Sichtbare Managerfigur mit Laufanimation und kamerabezogener WASD-/Pfeilsteuerung
- [x] Verfolgerkamera mit Blicksteuerung, Abstand und Hindernisprüfung
- [x] Begehbare räumliche Umgebung mit natürlichen Oberflächen und festen Kollisionen
- [x] Goldene, aus Kollisionen berechnete Wegmarkierung zu Gehegen, Kasse, Lager und Futterbeet
- [x] Vor-Ort-Interaktion mit E und Pause der Figur während Fensterbedienung
- [x] Kartenwechsel mit erhaltener Position und bisherigen Tierfotos/-videos
- [x] Tatsächliches Ablaufen der berechneten Wege im Windows-Spieltest

Offen bleiben insbesondere frei animierbare fotorealistische Tiermodelle und endgültige Personen-/Umgebungsassets. Der Rundgang ist spielbar; die 3D-Grafik hat weiterhin Prototypcharakter.
