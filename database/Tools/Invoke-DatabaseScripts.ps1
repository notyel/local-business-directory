<#
.SYNOPSIS
    Aplica las migraciones de datos pendientes de database/Migrations en PostgreSQL.

.DESCRIPTION
    Las ejecuta por consecutivo global. Cada script y su registro en public.database_migrations van en una sola
    transacción: o queda aplicado y registrado, o no queda nada. Lo ya aplicado con el mismo checksum se omite; un
    script editado después de aplicarse se rechaza, salvo con -Force (que reejecuta todos).
.EXAMPLE
    ./Invoke-DatabaseScripts.ps1 -ConnectionString $env:PG_CONNECTION_STRING -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)] [string] $ConnectionString,
    [switch] $Force
)

. (Join-Path $PSScriptRoot 'Database.Common.ps1')
$simulate = [bool] $WhatIfPreference
$WhatIfPreference = $false # los temporales sí se crean y se borran en la simulación
Set-PgEnvironment $ConnectionString
$targets = @(Get-Migrations)
if ($targets.Count -eq 0) { Write-Host 'No hay migraciones.'; return }

$applied = @{}
if ((Invoke-PsqlQuery "SELECT to_regclass('public.database_migrations') IS NOT NULL;") -eq 't') {
    foreach ($line in (Invoke-PsqlQuery "SELECT script_name || '|' || checksum FROM public.database_migrations;") -split "`n") {
        if ($line -match '^(.+)\|([0-9a-f]{64})$') { $applied[$Matches[1]] = $Matches[2] }
    }
}

# Primero se decide todo: un script editado detiene la ejecución antes de tocar la base.
$pending = @()
foreach ($file in $targets) {
    $name = Get-ScriptName $file.FullName
    $checksum = Get-Checksum $file.FullName
    if ($applied.ContainsKey($name) -and -not $Force) {
        if ($applied[$name] -ne $checksum) { throw "$name cambió después de aplicarse. Cree una migración nueva." }
        Write-Host "  = $name (ya aplicado)"
        continue
    }
    $pending += [pscustomobject]@{ Name = $name; Checksum = $checksum; Path = $file.FullName }
}

if ($simulate) {
    $pending | ForEach-Object { Write-Host "  [simulación] $($_.Name)" }
    Write-Host "Pendientes: $($pending.Count)"
    return
}

Invoke-PsqlQuery @'
SET client_min_messages = warning;
CREATE TABLE IF NOT EXISTS public.database_migrations (
    migration_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    script_name  varchar(400) NOT NULL UNIQUE,
    checksum     char(64)     NOT NULL,
    applied_at   timestamptz  NOT NULL DEFAULT now(),
    applied_by   varchar(128) NOT NULL,
    duration_ms  integer      NULL
);
'@ | Out-Null

$by = if ($env:GITHUB_ACTOR) { "github:$env:GITHUB_ACTOR" } else { "$([Environment]::UserName)@$([Environment]::MachineName)" }
foreach ($item in $pending) {
    Write-Host "  > $($item.Name)"
    $register = New-TemporaryFile
    try {
        # clock_timestamp() - now(): tiempo transcurrido desde que empezó la transacción.
        [System.IO.File]::WriteAllText($register.FullName, @"
INSERT INTO public.database_migrations (script_name, checksum, applied_by, duration_ms)
VALUES ('$($item.Name)', '$($item.Checksum)', '$($by.Replace("'", "''"))',
        (extract(epoch FROM clock_timestamp() - now()) * 1000)::int)
ON CONFLICT (script_name) DO UPDATE SET checksum = EXCLUDED.checksum, applied_at = now(),
        applied_by = EXCLUDED.applied_by, duration_ms = EXCLUDED.duration_ms;
"@, $Utf8)
        $output = & (Get-Psql) -X -q -v ON_ERROR_STOP=1 --single-transaction -f $item.Path -f $register.FullName 2>&1
        if ($LASTEXITCODE -ne 0) { throw "Falló $($item.Name) (código $LASTEXITCODE); no se aplicó nada de este script:`n$($output -join "`n")" }
        $output | Where-Object { "$_".Trim() } | ForEach-Object { Write-Host "      $_" }
    } finally { Remove-Item $register -Force }
}
Write-Host "Ejecutados: $($pending.Count) | Omitidos: $($targets.Count - $pending.Count)"
