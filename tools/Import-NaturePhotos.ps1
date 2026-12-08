param([string[]]$Only = @())
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$destination = Join-Path $workspace 'UnityGame/Assets/Resources/Nature'
New-Item -ItemType Directory -Force $destination | Out-Null
$agent = 'ZooManagerPrototype/0.1 (https://github.com/lukasp1209/ZooManager)'
$articles = [ordered]@{
    goat='Goat'; rabbit='European_hare'; chicken='Chicken'; pony='Pony'; meerkat='Meerkat'; alpaca='Alpaca';
    flamingo='Flamingo'; penguin='Penguin'; kangaroo='Kangaroo'; zebra='Gr%C3%A9vy%27s_zebra'; parrot='Parrot'; giraffe='Reticulated_giraffe';
    monkey='Monkey'; crocodile='Crocodile'; seal='Sea_lion'; elephant='Asian_elephant'; lion='Lion'; rhino='Rhinoceros';
    sloth='Sloth'; 'polar-bear'='Polar_bear'; gorilla='Gorilla'; tiger='Tiger'; panda='Giant_panda'; okapi='Okapi'; 'snow-leopard'='Snow_leopard'
}
$catalogPath = Join-Path $destination 'media.json'
$catalog = if (Test-Path -LiteralPath $catalogPath) { Get-Content -LiteralPath $catalogPath -Raw | ConvertFrom-Json } else { [pscustomobject]@{ entries=@() } }
$items = @($catalog.entries)
$failures = @()
function Plain([string]$html) { [Net.WebUtility]::HtmlDecode([regex]::Replace($html, '<[^>]+>', '')).Trim() }
foreach ($id in $articles.Keys) {
    if ($Only.Count -gt 0 -and $id -notin $Only) { continue }
    try {
        $summary = Invoke-RestMethod -Uri ('https://en.wikipedia.org/api/rest_v1/page/summary/' + $articles[$id]) -UserAgent $agent
        $original = [Uri]$summary.originalimage.source
        $parts = $original.AbsolutePath -split '/'
        $file = [Uri]::UnescapeDataString($(if ($original.Host -eq 'thumb.wikimedia.org') { $parts[-2] } else { $parts[-1] }))
        $endpoint = 'https://commons.wikimedia.org/w/api.php?action=query&prop=imageinfo&iiprop=url%7Cextmetadata%7Cmime&iiurlwidth=1280&format=json&titles=' + [Uri]::EscapeDataString('File:' + $file)
        $data = Invoke-RestMethod -Uri $endpoint -UserAgent $agent
        $page = $data.query.pages.PSObject.Properties.Value | Select-Object -First 1
        $info = $page.imageinfo[0]
        $meta = $info.extmetadata
        $license = [string]$meta.LicenseShortName.value
        if ($license -eq 'GFDL 1.2' -and $meta.LicenseUrl.value -match 'creativecommons.org/licenses/by-sa/3.0') { $license = 'CC BY-SA 3.0' }
        if ($license -notmatch '^(CC BY|CC0|Public domain)') { throw "License requires manual review: $license" }
        if ($info.mime -notin @('image/jpeg','image/png')) { throw "Expected photo, got $($info.mime)" }
        $download = [Uri]$(if ($info.thumburl) { $info.thumburl } else { $info.url })
        if ($download.Scheme -ne 'https' -or $download.Host -notin @('thumb.wikimedia.org','upload.wikimedia.org')) { throw 'Unexpected media host' }
        $extension = if ($info.mime -eq 'image/png') { '.png' } else { '.jpg' }
        $target = Join-Path $destination ($id + $extension)
        Invoke-WebRequest -Uri $download.GetLeftPart([UriPartial]::Path) -UserAgent $agent -OutFile $target
        $old = $items | Where-Object speciesId -EQ $id | Select-Object -First 1
        $entry = [ordered]@{
            speciesId=$id; title=(Plain $meta.ObjectName.value); author=(Plain $meta.Artist.value);
            license=$license; licenseUrl=([string]$meta.LicenseUrl.value -replace '^http:', 'https:');
            sourceUrl=$info.descriptionurl; resource=('Nature/' + $id); file=($id + $extension);
            sha256=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash;
            videoFile=$(if($old){$old.videoFile}else{''}); videoTitle=$(if($old){$old.videoTitle}else{''});
            videoAuthor=$(if($old){$old.videoAuthor}else{''}); videoLicense=$(if($old){$old.videoLicense}else{''});
            videoLicenseUrl=$(if($old){$old.videoLicenseUrl}else{''}); videoSourceUrl=$(if($old){$old.videoSourceUrl}else{''})
        }
        $items = @($items | Where-Object speciesId -NE $id) + [pscustomobject]$entry
        Write-Output "$id : $license"
    } catch { $failures += "$id : $($_.Exception.Message)"; Write-Warning $failures[-1] }
    Start-Sleep -Milliseconds 400
}
[ordered]@{ entries=$items } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $catalogPath -Encoding utf8
if ($failures.Count -gt 0) { throw ($failures -join [Environment]::NewLine) }
