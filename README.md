# ZooManager

ZooManager ist eine moderne WPF-Anwendung zur effizienten Verwaltung von Tierbeständen, Gehegen und Mitarbeiterqualifikationen. Das System ist auf einfache Weitergabe ausgelegt: **Es ist keine separate Datenbankinstallation (z. B. MySQL/SQL Server) erforderlich.**

## Unity-Spielprototyp

Das eigenständige Aufbauspiel zu [PR #13](https://github.com/lukasp1209/ZooManager/pull/13) liegt unter **[UnityGame](UnityGame/README.md)**. Enthalten sind 25 Tierarten, Freischaltungen bis Level 100, Produktion, Aufträge, Personal, Zucht und Saisonaufgaben. Der optionale **[Spielserver](Server/README.md)** ergänzt Online-Spielstände, Handel und Zoo-Verbünde. Startanleitung und Grenzen stehen dort; Umsetzung und Fortschritt unter [docs/PLAN.md](docs/PLAN.md). Im Manager-Rundgang steuerst du eine sichtbare Figur durch den Zoo zu Gehegen und Gebäuden. Eine erzeugte fotorealistische Übersicht bleibt als Karte erreichbar; echte Fotos für alle 25 Arten und lokale Clips für die drei Startarten ergänzen die Vor-Ort-Ansichten. Bildrechte stehen im Spiel unter Quellen. Unity-Import, Windows-Build und isolierter Spielstart sind geprüft; unabhängige Spielertests stehen noch aus.

## Funktionen

- **Dashboard:** Statistiken zu Tierbestand, anstehenden Fütterungen und Zoo-Events.
- **Digitale Tierakte:** Chronologie von Ereignissen (z. B. Tierarztbesuche, Transporte) pro Tier.
- **Gehege-Validierung:** Beim Anlegen von Tieren werden automatisch nur passende Gehege (Klima/Wasserbedarf der Tierart) vorgeschlagen.
- **Mitarbeiterverwaltung:** Verwaltung von Qualifikationen für spezifische Tierarten.
- **Dynamische Attribute:** Unterstützung tierartspezifischer Zusatzfelder.

## Technik-Stack

- **Framework:** .NET 8.0 (WPF)
- **Sprache:** C# 12.0
- **Datenhaltung:** SQLite (lauffähig ohne zusätzliche Installation)
- **Architektur:** Interface-basierter Persistence-Layer (`IPersistenceService`)

## Installation & Start

1. Repository klonen oder ZIP-Archiv entpacken.
2. Projekt in **JetBrains Rider** oder Visual Studio öffnen.
3. **NuGet-Pakete wiederherstellen**.
4. Projekt starten.

> [!NOTE]
> Beim ersten Start erstellt die Anwendung automatisch eine Datei `zoo.db` im Programmverzeichnis. Diese enthält bereits Testdaten, sodass die Anwendung sofort ausprobiert werden kann.

## Anmeldung (Demo-Zugangsdaten)

Für die Anmeldung stehen Beispielbenutzer zur Verfügung:

- **Manager-Login:** `manager` → `password`
- **Mitarbeiter-Login (Beispiel):** `robert.fischer` → `password`

> [!TIP]
> Falls die Demo-Zugangsdaten nicht funktionieren, die Anwendung einmal neu starten bzw. prüfen, ob `zoo.db` korrekt erstellt wurde.

## Projektstruktur

- **`ZooManager.Core`**: Business-Logik und Datenmodelle (`Animal`, `Species`, `Enclosure`).
- **`ZooManager.Infrastructure`**: `SqlitePersistenceService` inkl. Logik zur Datenbank-Initialisierung.
- **`ZooManager.UI`**: Benutzeroberfläche (UserControls, Styles).

## Portabilität (SQLite/JSON)

Durch die interface-basierte Architektur kann die Datenhaltung flexibel erweitert werden:

- Aktuell: **SQLite** für SQL-Funktionalität ohne Serverbetrieb.
- Optional: Umstieg auf **JSON** durch Implementierung eines weiteren `IPersistenceService`.
