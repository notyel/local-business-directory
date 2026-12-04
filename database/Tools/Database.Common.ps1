# Funciones compartidas por las herramientas de database/Tools (se cargan con dot-sourcing). Requiere PowerShell 7.

$ErrorActionPreference = 'Stop'
$DatabaseRoot   = Split-Path -Parent $PSScriptRoot
$RepoRoot       = Split-Path -Parent $DatabaseRoot
$MigrationsPath = Join-Path $DatabaseRoot 'Migrations'
$RollbackPath   = Join-Path $DatabaseRoot 'Rollback'
$Utf8           = [System.Text.UTF8Encoding]::new($false)

# El psql del PATH (CI) o el del PostgreSQL portable de desarrollo.
function Get-Psql {
    $command = Get-Command psql -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { return $command.Source }
    $portable = Join-Path $RepoRoot '.tools/pgsql/bin/psql.exe'
    if (Test-Path -LiteralPath $portable) { return $portable }
    throw 'psql no está disponible: instale el cliente de PostgreSQL.'
}

# Cadena de la base de desarrollo (PostgreSQL portable).
function Get-DevConnection {
    $pass = (Get-Content (Join-Path $RepoRoot '.tools/pgpass.txt') -Raw).Trim()
    return "Host=localhost;Port=5433;Database=lbd_dev;Username=postgres;Password=$pass"
}

# Traduce la cadena de Npgsql a variables PG* (la clave nunca aparece en la línea de comandos).
function Set-PgEnvironment([string] $ConnectionString) {
    $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $builder.set_ConnectionString($ConnectionString)
    $get = {
        param([string[]] $names)
        foreach ($n in $names) { if ($builder.ContainsKey($n)) { return [string] $builder.get_Item($n) } }
        return ''
    }
    $env:PGHOST     = & $get @('Host', 'Server')
    $env:PGPORT     = & $get @('Port')
    $env:PGDATABASE = & $get @('Database', 'DB')
    $env:PGUSER     = & $get @('Username', 'User Id', 'User', 'UID')
    $env:PGPASSWORD = & $get @('Password', 'PWD')
    foreach ($name in 'PGHOST', 'PGDATABASE', 'PGUSER') {
        if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($name))) { throw "La cadena de conexión no define '$name'." }
    }
    if (-not $env:PGPORT) { $env:PGPORT = '5432' }
    $ssl = ([string] (& $get @('SSL Mode', 'SslMode'))).ToLowerInvariant() -replace '[\s-]', ''
    $env:PGSSLMODE = switch ($ssl) { '' { 'prefer' } 'verifyca' { 'verify-ca' } 'verifyfull' { 'verify-full' } default { $ssl } }
    $env:PGCLIENTENCODING  = 'UTF8'
    $env:PGCONNECT_TIMEOUT = '30'
}

# La entrada y la salida van por archivo: la consola de Windows estropea las tildes.
function Invoke-PsqlQuery([string] $Query) {
    $in = New-TemporaryFile; $out = New-TemporaryFile
    try {
        [System.IO.File]::WriteAllText($in.FullName, $Query, $Utf8)
        $log = & (Get-Psql) -X -q -A -t -v ON_ERROR_STOP=1 -f $in.FullName -o $out.FullName 2>&1
        if ($LASTEXITCODE -ne 0) { throw "psql falló (código $LASTEXITCODE):`n$($log -join "`n")" }
        return [System.IO.File]::ReadAllText($out.FullName, $Utf8).Replace("`r`n", "`n").TrimEnd("`n")
    } finally { Remove-Item $in, $out -Force }
}

# Huella independiente del fin de línea: el mismo script vale igual en Windows y en Linux.
function Get-Checksum([string] $Path) {
    $text = [System.IO.File]::ReadAllText($Path, $Utf8).Replace("`r`n", "`n")
    $hash = [System.Security.Cryptography.SHA256]::HashData($Utf8.GetBytes($text))
    return [Convert]::ToHexString($hash).ToLowerInvariant()
}

function Get-ScriptName([string] $Path) {
    return [System.IO.Path]::GetRelativePath($MigrationsPath, $Path).Replace('\', '/')
}

# Todas las migraciones, en orden de consecutivo. Un consecutivo repetido o un nombre inválido es un error.
function Get-Migrations {
    if (-not (Test-Path -LiteralPath $MigrationsPath)) { return @() }
    $files = @(Get-ChildItem -Path $MigrationsPath -Filter '*.sql' -File -Recurse)
    foreach ($f in $files) { if ($f.Name -cnotmatch '^\d{4}__\d{8}__[a-z0-9-]+\.sql$') { throw "Nombre de migración inválido: $($f.Name)" } }
    $repeated = $files | Group-Object { $_.Name.Substring(0, 4) } | Where-Object Count -gt 1
    if ($repeated) { throw "Consecutivo repetido: $($repeated.Name -join ', ')" }
    return @($files | Sort-Object Name)
}
