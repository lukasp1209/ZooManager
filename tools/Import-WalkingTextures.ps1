$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$folder = Join-Path $workspace 'UnityGame/Assets/Resources/Walking'
New-Item -ItemType Directory -Force $folder | Out-Null
$entries = @()
foreach ($id in @('grass_path_3','wood_planks','aerial_grass_rock')) {
    $files = Invoke-RestMethod ('https://api.polyhaven.com/files/'+$id) -UserAgent 'ZooManagerPrototype/0.1 (https://github.com/lukasp1209/ZooManager)'
    $info = Invoke-RestMethod ('https://api.polyhaven.com/info/'+$id)
    $url = [uri]$files.Diffuse.'1k'.jpg.url
    if ($url.Scheme -ne 'https' -or $url.Host -ne 'dl.polyhaven.org') { throw 'Unexpected texture source' }
    $target = Join-Path $folder ($id+'.jpg')
    Invoke-WebRequest $url -OutFile $target
    $entries += [pscustomobject]@{id=$id;name=$info.name;authors=($info.authors.PSObject.Properties.Name -join ', ');license='CC0 1.0';licenseUrl='https://creativecommons.org/publicdomain/zero/1.0/';sourceUrl=('https://polyhaven.com/a/'+$id);sha256=(Get-FileHash $target).Hash}
    Write-Output $id
}
[ordered]@{entries=$entries} | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $folder 'sources.json') -Encoding utf8
