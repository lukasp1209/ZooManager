param([string]$Ffmpeg = 'C:\Program Files\Steinberg\WaveLab Pro 11\Externals\FFmpeg\5.1.1\ffmpeg.exe', [string[]]$Only=@())
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$folder = Join-Path $workspace 'UnityGame/Assets/StreamingAssets/Nature'
$cache = Join-Path $workspace 'UnityGame/Logs/MediaSources'
New-Item -ItemType Directory -Force $folder,$cache | Out-Null
$manifest = Join-Path $workspace 'UnityGame/Assets/Resources/Nature/media.json'
$catalog = Get-Content $manifest -Raw | ConvertFrom-Json
$files = [ordered]@{goat='Goats in Sunnyvale.webm';rabbit='2022.06.19 Hare Lepus European in Tsna Minsk Belarus.webm';chicken='Hen With Chicks.webm'}
foreach($id in $files.Keys) {
    if($Only.Count -gt 0 -and $id -notin $Only) { continue }
    $title = $files[$id]
    $api = 'https://commons.wikimedia.org/w/api.php?action=query&prop=videoinfo&viprop=url%7Cextmetadata&format=json&titles='+[uri]::EscapeDataString('File:'+$title)
    $data = Invoke-RestMethod $api -UserAgent 'ZooManagerPrototype/0.1 (https://github.com/lukasp1209/ZooManager)'
    $info = ($data.query.pages.PSObject.Properties.Value | Select-Object -First 1).videoinfo[0]
    $meta = $info.extmetadata
    if ($meta.LicenseShortName.value -notmatch '^CC BY') { throw 'Unreviewed video license' }
    $source = Join-Path $cache $title
    $url = [uri]$info.url
    if ($url.Scheme -ne 'https' -or $url.Host -ne 'upload.wikimedia.org') { throw 'Unexpected media host' }
    if (!(Test-Path -LiteralPath $source)) { Invoke-WebRequest $url.GetLeftPart([UriPartial]::Path) -OutFile $source }
    $output = Join-Path $folder ($id+'.mp4')
    $filter = if($id -eq 'rabbit') { 'crop=608:608:0:236,scale=720:720' } else { 'scale=960:-2' }
    & $Ffmpeg -hide_banner -loglevel error -y -i $source -an -vf $filter -r 30 -c:v libx264 -profile:v baseline -preset medium -crf 23 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart $output
    if ($LASTEXITCODE -ne 0) { throw 'Video conversion failed' }
    $entry = $catalog.entries | Where-Object speciesId -EQ $id
    $entry.videoFile = 'Nature/'+$id+'.mp4'; $entry.videoTitle = $title
    $entry.videoAuthor = [Net.WebUtility]::HtmlDecode([regex]::Replace($meta.Artist.value,'<[^>]+>',''))
    $entry.videoLicense = $meta.LicenseShortName.value; $entry.videoLicenseUrl = $meta.LicenseUrl.value
    $entry.videoSourceUrl = 'https://commons.wikimedia.org/wiki/File:'+($title -replace ' ','_')
    Write-Output "$id : $($entry.videoLicense) · silent H.264 960px"
}
$catalog | ConvertTo-Json -Depth 6 | Set-Content $manifest -Encoding utf8
