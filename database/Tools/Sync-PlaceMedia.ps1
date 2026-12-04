<#
.SYNOPSIS
    Empaqueta las fotos de los lugares (Pack) o las restaura y verifica en el almacenamiento del sitio (Restore).

.DESCRIPTION
    Las fotos no van en git. Pack escribe database/Media/places-manifest.json (versionado) y database/Media/places.zip
    (ignorado). Restore extrae en Storage:RootPath lo que falte y comprueba el SHA-256 de cada archivo.
.EXAMPLE
    ./Sync-PlaceMedia.ps1 -Mode Pack
    ./Sync-PlaceMedia.ps1 -Mode Restore -StoragePath D:/sitio/App_Data/media
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [ValidateSet('Pack', 'Restore')] [string] $Mode,
    [string] $StoragePath,
    [string] $ConnectionString = $env:PG_CONNECTION_STRING
)

. (Join-Path $PSScriptRoot 'Database.Common.ps1')
$media    = Join-Path $DatabaseRoot 'Media'
$manifest = Join-Path $media 'places-manifest.json'
$zip      = Join-Path $media 'places.zip'
if (-not $StoragePath) { $StoragePath = Join-Path $RepoRoot 'src/LocalBusinessDirectory.Web/App_Data/media' }
$root = [System.IO.Path]::GetFullPath($StoragePath, (Get-Location).Path)

function Resolve-Key([string] $key) {
    $path = [System.IO.Path]::GetFullPath((Join-Path $root $key))
    if (-not $path.StartsWith($root + [System.IO.Path]::DirectorySeparatorChar)) { throw "Ruta fuera del almacenamiento: $key" }
    return $path
}

if ($Mode -eq 'Pack') {
    if (-not $ConnectionString) { $ConnectionString = Get-DevConnection }
    Set-PgEnvironment $ConnectionString
    $rows = (Invoke-PsqlQuery 'SELECT i.storage_key FROM business_images i JOIN businesses b ON b.id = i.business_id WHERE b.kind = 2 AND b.status = 1 AND NOT b.is_deleted ORDER BY 1;') -split "`n"
    $items = foreach ($key in $rows) {
        $path = Resolve-Key $key
        if (-not (Test-Path -LiteralPath $path)) { throw "Falta la foto $key" }
        [ordered]@{ key = $key; size = (Get-Item -LiteralPath $path).Length; sha256 = (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant() }
    }
    New-Item -ItemType Directory -Force -Path $media | Out-Null
    [System.IO.File]::WriteAllText($manifest, ((ConvertTo-Json @($items)).Replace("`r`n", "`n") + "`n"), $Utf8)
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
    $archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
    try { foreach ($i in $items) { [void] [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Resolve-Key $i.key), $i.key, 'NoCompression') } } finally { $archive.Dispose() }
    Write-Host "Empaquetadas $(@($items).Count) fotos en $zip"
    return
}

$items = @(Get-Content $manifest -Raw | ConvertFrom-Json)
$archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
$bad = 0
try {
    foreach ($i in $items) {
        $path = Resolve-Key $i.key
        $ok = (Test-Path -LiteralPath $path) -and (Get-FileHash -LiteralPath $path).Hash -eq $i.sha256
        if (-not $ok -and ($entry = $archive.GetEntry($i.key))) {
            New-Item -ItemType Directory -Force -Path (Split-Path $path) | Out-Null
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $path, $true)
            $ok = (Get-FileHash -LiteralPath $path).Hash -eq $i.sha256
        }
        if (-not $ok) { $bad++; Write-Warning "No coincide: $($i.key)" }
    }
} finally { $archive.Dispose() }
if ($bad) { throw "$bad de $($items.Count) fotos con problemas." }
Write-Host "$($items.Count) fotos verificadas en $root"
