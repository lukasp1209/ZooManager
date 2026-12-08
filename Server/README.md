# Zoo Rummel – Spielserver

ASP.NET Core 8, keine externen NuGet-Pakete. Derselbe C#-Kern wie im Unity-Spiel führt alle Online-Aktionen aus. Der Dienst speichert eigene Spielstände und bietet echten Handel zwischen Konten sowie Zoo-Verbünde. Es ist noch kein öffentlich gehosteter Dienst eingerichtet.

## Lokal starten

.NET 8 SDK oder neuer installieren. Für HTTPS auf dem eigenen Entwicklungsrechner ein vertrauenswürdiges lokales Zertifikat einrichten, beispielsweise über `dotnet dev-certs https --trust`. Das ist ein manueller Einrichtungsschritt; der Unity-Client umgeht die Zertifikatsprüfung nicht.

In PowerShell 7 im Repository-Stamm:

```powershell
$aliceToken = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$bobToken = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:ZOORUMMEL_PLAYERS = "alice:$aliceToken;bob:$bobToken"
$env:ASPNETCORE_URLS = 'https://localhost:7129'
dotnet run --project Server/Server.csproj --configuration Release
```

Die Variablen `$aliceToken` und `$bobToken` enthalten die jeweiligen Zugangstoken. Auf dem eigenen Rechner im Unity-Reiter **Online** die Adresse `https://localhost:7129` und den passenden Token eingeben. Tokens nicht ins Repository schreiben. Erlaubt sind bis zu 100 Betreiber-kontrollierte Konten mit eindeutigen IDs und jeweils mindestens 32 Zeichen langen Tokens; das Beispiel erzeugt zufällige 64-Zeichen-Tokens. Ein Betreiber kann Konten durch Entfernen aus der Konfiguration sperren; gespeicherte Zoos bleiben erhalten.

Die Welt liegt standardmäßig unter `Server/data/world.json`, mit Sicherung `.backup`. `ZOORUMMEL_DATA` setzt einen anderen absoluten Dateipfad. Für den Betrieb einen persistenten Datenträger und eigene Backups verwenden. Eine Dateisperre verhindert, dass mehrere Dienstprozesse dieselbe Welt schreiben.

## Bereitstellung

`dotnet publish Server/Server.csproj --configuration Release --output Server/publish` erstellt den Dienst. Der Inhalt von `publish` enthält `rules.json`. Zugangskonfiguration über die Umgebung setzen. Direkter HTTPS-Betrieb braucht ein passendes Zertifikat; alternativ HTTPS an einem Reverse-Proxy beenden und den Dienst ausschließlich an Loopback binden. Öffentliches HTTP wird vom Dienst abgewiesen. Es gibt keine automatische Cloud-Provisionierung, Domain oder Zertifikatsbeschaffung.

Die JSON-Welt ist für kleine private Spieltests gedacht. Ein Prozess schreibt Transaktionen unter einer Sperre atomar in eine neue Datei und tauscht sie erst danach ein. Vor mehreren Instanzen oder einem öffentlichen Launch eine transaktionale Datenbank, Monitoring, Betreiberwerkzeuge, Datenschutzkonzept, Lasttests und ein reguläres Kontensystem ergänzen. Das ist keine fertig betriebene Launch-Plattform.

## HTTP-Vertrag

Alle Anfragen brauchen `Authorization: Bearer <Token>`. Pro Quell-IP sind 120 Anfragen pro Minute erlaubt; Request-Bodies maximal 4 KiB.

- `GET /api/state`: eigenen Spielstand, Revision, Markt und Verbünde lesen; vergangene Serverzeit nachrechnen und speichern.
- `POST /api/command`: `GameCommand` senden. Pflicht: neue UUID als `requestId`, zuletzt gelesene `expectedRevision` und `action`. Je nach Aktion zusätzlich `key`, `index`, `count`, `price` oder `flag`.
- Spielaktionen: `plant`, `harvest`, `feed`, `collect`, `cash`, `buy`, `habitat`, `storage`, `land`, `build`, `produce`, `job`, `deliver`, `care`, `hire`, `breed`, `event`, `daily`, `speed`, `train`, `treat`, `sell`.
- Handel: `list` (Waren-ID `key`, Menge `count`, Gesamtpreis `price`), `buy-listing` und `cancel-listing` (Angebots-ID `key`).
- Verbund: `guild-create` (Name `key`), `guild-join` (ID `key`), `guild-leave`, `guild-donate` (Futtermenge `count`), `guild-claim`.

Ein wiederholter letzter Request wird nicht erneut gebucht. Alte Revisionen führen zu `409`, fachlich unzulässige Aktionen zu `400`, fehlende/falsche Tokens zu `401`, Speicherprobleme zu `503`. Nach Netzwerkabbrüchen zuerst den Stand lesen; nicht blind eine neue Request-ID für dieselbe unklare Aktion erzeugen.

## Wirtschaft und Verbund

Angebote legen Waren im Serverbestand zurück; maximal zehn pro Verkäufer und 1.000 insgesamt. Kauf überträgt Waren und Gesamtpreis in derselben Transaktion. Volle Lager, zu wenig Geld und bereits verkaufte Angebote werden abgewiesen. Rücknahme braucht Lagerplatz. Die Gebühr wird bei Rücknahme nicht erstattet.

Verbünde haben maximal 30 Mitglieder. Wochen beginnen montags um 00:00 UTC. Futterspenden zählen nur für die aktuelle Woche; Ziel und Belohnungen stehen in `rules.json`. Belohnungen brauchen einen eigenen Beitrag und sind pro Konto und Woche einmal abrufbar, auch nach einem Verbundwechsel.

## Inhaltsupdates

Spiel und Server aus derselben `rules.json` bauen; `contentVersion` bei Änderungen erhöhen. Der Unity-Client weist abweichende Inhaltsversionen zurück. Neue Tierarten hinten anhängen: gespeicherte Tiere, Waren und Personalzuordnungen bleiben erhalten. Bestehende IDs und Reihenfolge nicht ändern oder entfernen; grundlegende Änderungen an Kapazitäten brauchen eine eigene Migration. Saisonereignisse laufen nach UTC-Kalender automatisch.

Tests: `dotnet run --project GameChecks/GameChecks.csproj --configuration Release`. Sie enthalten Transaktionen, konkurrierende Käufe, Dateifehler, Neustart, Authentifizierung und HTTP-Konflikte. HTTPS mit realen Zertifikaten und Unity ist separat zu prüfen.
