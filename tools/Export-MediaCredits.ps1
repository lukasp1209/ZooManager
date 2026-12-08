$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$catalog = Get-Content (Join-Path $workspace 'UnityGame/Assets/Resources/Nature/media.json') -Raw | ConvertFrom-Json
$lines = [Collections.Generic.List[string]]::new()
@('Zoo Rummel - Medienquellen','Tierfotos und Videos: echte Aufnahmen von Wikimedia Commons.',
'Fotos: auf 1280 Pixel verkleinert; die Darstellung im Spiel kann beschnitten sein.',
'Videos: stumm, H.264 Baseline / 30 fps, maximal 960 Pixel Breite. Beim Feldhasen wurden schwarze Ränder entfernt.',
'Abgeleitete Medien behalten die jeweilige Originallizenz. Lizenztexte: MediaLicenses/.',
'Zooübersicht und Gebäudeausschnitte: am 08.12.2026 mit OpenAI Imagegen erzeugte Szenengrafik.',
'Aufnahmen sind repräsentativ für die Tierart; keine Livekameras.','') | ForEach-Object {$lines.Add($_)}
foreach($entry in $catalog.entries) {
    $lines.Add($entry.speciesId+': '+$entry.title)
    $lines.Add($entry.author)
    $lines.Add($entry.license+' '+$entry.licenseUrl)
    $lines.Add($entry.sourceUrl)
    $lines.Add('Foto SHA256: '+$entry.sha256)
    $lines.Add('')
    if (!$entry.videoFile) { continue }
    $lines.Add('Video: '+$entry.videoTitle)
    $lines.Add($entry.videoAuthor)
    $lines.Add($entry.videoLicense+' '+$entry.videoLicenseUrl)
    $lines.Add($entry.videoSourceUrl)
    $video = Join-Path $workspace ('UnityGame/Assets/StreamingAssets/'+$entry.videoFile)
    $lines.Add('Video SHA256: '+(Get-FileHash $video -Algorithm SHA256).Hash)
    $lines.Add('')
}
$walking = Join-Path $workspace 'UnityGame/Assets/Resources/Walking/sources.json'
if (Test-Path -LiteralPath $walking) {
    $lines.Add('Manager-Rundgang: eigene Geometrie und animierte Figuren; Tierfotos auf Infotafeln.')
    foreach($entry in (Get-Content $walking -Raw | ConvertFrom-Json).entries) {
        $lines.Add('Oberfläche: '+$entry.name+' - '+$entry.authors)
        $lines.Add($entry.license+' '+$entry.licenseUrl)
        $lines.Add($entry.sourceUrl)
        $lines.Add('Textur SHA256: '+$entry.sha256)
        $lines.Add('')
    }
}
$lines | Set-Content (Join-Path $workspace 'UnityGame/Assets/StreamingAssets/MEDIA-CREDITS.txt') -Encoding utf8
