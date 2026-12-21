# Se ejecuta EN el servidor Stage (via ssh). Lo invoca Deploy-Stage.ps1; no ejecutar a mano
# salvo para depurar: powershell -File Deploy-Stage.Remote.ps1 -ManifestPath <staging>\manifest.json
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ManifestPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
# Sin TTY, Write-Host/progreso salen como CLIXML por ssh: solo Write-Output.
$ProgressPreference = 'SilentlyContinue'

function Write-Step([string]$Message) { Write-Output "[remote] $Message" }

function Invoke-Robocopy {
    param([string]$Source, [string]$Destination, [string[]]$ExtraArgs)
    New-Item -ItemType Directory -Path $Destination -Force | Out-Null
    robocopy $Source $Destination @ExtraArgs /COPY:DAT /R:3 /W:2 /NFL /NDL /NP /NJH
    if ($LASTEXITCODE -gt 7) { throw "robocopy $Source -> $Destination fallo (codigo $LASTEXITCODE)." }
    $global:LASTEXITCODE = 0
}

function Stop-AppPools([string[]]$Pools) {
    foreach ($pool in $Pools) {
        if (-not (Test-Path "IIS:\AppPools\$pool")) { throw "No existe el App Pool '$pool'." }
        if ((Get-WebAppPoolState -Name $pool).Value -ne 'Stopped') {
            Write-Step "Deteniendo App Pool $pool"
            Stop-WebAppPool -Name $pool
        }
        $deadline = (Get-Date).AddSeconds(60)
        while ((Get-WebAppPoolState -Name $pool).Value -ne 'Stopped') {
            if ((Get-Date) -gt $deadline) { throw "El App Pool '$pool' no se detuvo en 60s." }
            Start-Sleep -Milliseconds 500
        }
    }
}

function Start-AppPools([string[]]$Pools) {
    foreach ($pool in $Pools) {
        try {
            if ((Get-WebAppPoolState -Name $pool).Value -ne 'Started') {
                Write-Step "Iniciando App Pool $pool"
                Start-WebAppPool -Name $pool
            }
        }
        catch { Write-Output "[remote] ADVERTENCIA: No se pudo iniciar App Pool '$pool': $_" }
    }
}

$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
$staging = Split-Path -Parent $ManifestPath
# API y frontend pueden compartir pool: se deduplica.
$pools = @($manifest.ApiAppPool, $manifest.FrontendAppPool) | Where-Object { $_ } | Select-Object -Unique
$serviceName = $manifest.FrontendService
$backupDir = Join-Path $manifest.BackupRoot $manifest.Timestamp

$deployments = @(
    [pscustomobject]@{ Name = 'backend';  Zip = (Join-Path $staging 'backend-stage.zip');  Destination = $manifest.ApiDestination },
    [pscustomobject]@{ Name = 'frontend'; Zip = (Join-Path $staging 'frontend-stage.zip'); Destination = $manifest.FrontendDestination }
)

foreach ($d in $deployments) {
    if (-not (Test-Path -LiteralPath $d.Zip)) { throw "No se encontro el paquete $($d.Zip)." }
}

if ($pools) { Import-Module WebAdministration }

# 1) Extraer primero en staging: si el zip esta corrupto, se aborta sin tocar el sitio.
foreach ($d in $deployments) {
    $extractDir = Join-Path $staging "extract\$($d.Name)"
    Write-Step "Extrayendo $($d.Zip)"
    Expand-Archive -LiteralPath $d.Zip -DestinationPath $extractDir -Force
    $d | Add-Member -NotePropertyName ExtractDir -NotePropertyValue $extractDir
}

$service = if ($serviceName) { Get-Service -Name $serviceName -ErrorAction SilentlyContinue }
if ($serviceName -and -not $service) { throw "No existe el servicio Windows '$serviceName'." }

$backedUp = @()
try {
    # 2) Detener IIS y servicio.
    if ($pools) { Stop-AppPools $pools }
    if ($service -and $service.Status -ne 'Stopped') {
        Write-Step "Deteniendo servicio $serviceName"
        Stop-Service -Name $serviceName -Force
        $service.WaitForStatus('Stopped', [TimeSpan]::FromSeconds(60))
    }

    # 3) Backup de la version actual (copia espejo, incluye appsettings y web.config del servidor).
    foreach ($d in $deployments) {
        if ((Test-Path -LiteralPath $d.Destination) -and (Get-ChildItem -LiteralPath $d.Destination -Force | Select-Object -First 1)) {
            $target = Join-Path $backupDir $d.Name
            Write-Step "Backup $($d.Destination) -> $target"
            Invoke-Robocopy $d.Destination $target @('/MIR')
            $backedUp += $d
        }
    }

    # 4) Desplegar. appsettings*.json y logs del servidor nunca se tocan.
    foreach ($d in $deployments) {
        Write-Step "Desplegando $($d.Name) -> $($d.Destination)"
        $mode = if ($manifest.Purge) { @('/MIR', '/XF', 'appsettings*.json', '/XD', 'logs') } else { @('/E', '/XF', 'appsettings*.json') }
        Invoke-Robocopy $d.ExtractDir $d.Destination $mode
    }
}
catch {
    Write-Output "[remote] ADVERTENCIA: Fallo el despliegue: $_"
    foreach ($d in $backedUp) {
        Write-Output "[remote] ADVERTENCIA: Restaurando $($d.Destination) desde backup"
        try { Invoke-Robocopy (Join-Path $backupDir $d.Name) $d.Destination @('/MIR') }
        catch { Write-Output "[remote] ADVERTENCIA: Rollback de $($d.Name) fallo: $_" }
    }
    throw
}
finally {
    # 5) Levantar servicio y pools siempre (con version nueva o restaurada).
    if ($service) {
        Write-Step "Iniciando servicio $serviceName"
        try { Start-Service -Name $serviceName } catch { Write-Output "[remote] ADVERTENCIA: No se pudo iniciar '$serviceName': $_" }
    }
    if ($pools) { Start-AppPools $pools }
}

# 6) Retencion de backups.
if ($manifest.BackupRetention -gt 0 -and (Test-Path -LiteralPath $manifest.BackupRoot)) {
    Get-ChildItem -LiteralPath $manifest.BackupRoot -Directory |
        Sort-Object Name -Descending |
        Select-Object -Skip $manifest.BackupRetention |
        ForEach-Object { Write-Step "Eliminando backup antiguo $($_.FullName)"; Remove-Item -LiteralPath $_.FullName -Recurse -Force }
}

Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
Write-Step "OK. Backup en: $backupDir"
