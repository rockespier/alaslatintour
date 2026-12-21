[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$StageComputerName,

    [Parameter(Mandatory = $true)]
    [string]$ApiDestination,

    [Parameter(Mandatory = $true)]
    [string]$FrontendDestination,

    [string]$ApiAppPool,
    [string]$FrontendAppPool,
    [string]$FrontendService,

    # SSH con llave publica via ssh-agent de Windows (ssh-add una vez); el script no maneja llaves ni contrasenas.
    [string]$SshUser,
    [int]$SshPort = 22,

    # Rutas remotas sin espacios (se pasan a scp/ssh).
    [string]$RemoteStagingRoot = 'C:\alas-deploy\staging',
    [string]$BackupRoot = 'C:\alas-deploy\backups',
    [int]$BackupRetention = 5,

    # Elimina del destino archivos que ya no vienen en el paquete (excepto appsettings*.json y logs).
    [switch]$Purge,
    [switch]$SkipNpmCi,
    [switch]$PackageOnly
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Checked {
    param([scriptblock]$Command, [string]$Description)

    Write-Host "`n==> $Description" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Description fallo (codigo de salida: $LASTEXITCODE)."
    }
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $repositoryRoot 'backend\src\AlasApp.Api\AlasApp.Api.csproj'
$frontendRoot = Join-Path $repositoryRoot 'frontend'
$frontendDist = Join-Path $frontendRoot 'dist\alas-app.web'
$frontendWebConfig = Join-Path $frontendRoot 'deploy\web.config'
$publishRoot = Join-Path $repositoryRoot 'publish'
$apiPackage = Join-Path $publishRoot 'backend'
$frontendPackage = Join-Path $publishRoot 'frontend'

if (-not (Test-Path -LiteralPath $apiProject)) { throw "No se encontro $apiProject" }
if (-not (Test-Path -LiteralPath $frontendWebConfig)) { throw "No se encontro $frontendWebConfig" }

Write-Host "Commit local: $(git -C $repositoryRoot rev-parse --short HEAD)"
git -C $repositoryRoot status --short

# Siempre se parte de artefactos nuevos; nunca se reutiliza publish/ anterior.
if (Test-Path -LiteralPath $publishRoot) {
    Remove-Item -LiteralPath $publishRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $apiPackage, $frontendPackage -Force | Out-Null

Invoke-Checked { dotnet publish $apiProject --configuration Release --output $apiPackage } 'Publicando backend .NET (Release)'

# La configuracion de Stage debe vivir en variables de entorno/IIS, no en el paquete.
Get-ChildItem -LiteralPath $apiPackage -Filter 'appsettings*.json' -File | Remove-Item -Force

Push-Location $frontendRoot
try {
    if (-not $SkipNpmCi) {
        Invoke-Checked { npm ci } 'Instalando dependencias bloqueadas del frontend'
    }
    # angular.json define "production" como defaultConfiguration del target build.
    # No se pasan argumentos a npm: algunas versiones los reenvian como nombre de proyecto.
    Invoke-Checked { npm run build } 'Compilando frontend Angular SSR (production)'
}
finally {
    Pop-Location
}

if (-not (Test-Path -LiteralPath (Join-Path $frontendDist 'browser'))) { throw 'El build no genero la carpeta browser.' }
if (-not (Test-Path -LiteralPath (Join-Path $frontendDist 'server'))) { throw 'El build no genero la carpeta server.' }

# -LiteralPath no expande '*'; se copian ambas carpetas SSR explicitamente.
Copy-Item -LiteralPath (Join-Path $frontendDist 'browser') -Destination $frontendPackage -Recurse -Force
Copy-Item -LiteralPath (Join-Path $frontendDist 'server') -Destination $frontendPackage -Recurse -Force

# Requisito de IIS: el web.config de deploy se ubica dentro de la carpeta server.
$serverPackage = Join-Path $frontendPackage 'server'
Copy-Item -LiteralPath $frontendWebConfig -Destination (Join-Path $serverPackage 'web.config') -Force

Compress-Archive -Path (Join-Path $apiPackage '*') -DestinationPath (Join-Path $publishRoot 'backend-stage.zip') -Force
Compress-Archive -Path (Join-Path $frontendPackage '*') -DestinationPath (Join-Path $publishRoot 'frontend-stage.zip') -Force

Write-Host "`nArtefactos creados:" -ForegroundColor Green
Write-Host "  Backend:  $apiPackage"
Write-Host "  Frontend: $frontendPackage"
Write-Host "  Frontend web.config: $(Join-Path $serverPackage 'web.config')"

if ($PackageOnly) {
    Write-Host "`nPackageOnly indicado: no se modifico el servidor Stage." -ForegroundColor Yellow
    return
}

# ---------------------------------------------------------------- Despliegue via SSH
# OpenSSH de Windows, no el de Git: solo ese usa el servicio ssh-agent (la passphrase se pide una vez con ssh-add).
$openSsh = Join-Path $env:WINDIR 'System32\OpenSSH'
$ssh = if (Test-Path -LiteralPath (Join-Path $openSsh 'ssh.exe')) { Join-Path $openSsh 'ssh.exe' } else { 'ssh' }
$scp = if (Test-Path -LiteralPath (Join-Path $openSsh 'scp.exe')) { Join-Path $openSsh 'scp.exe' } else { 'scp' }
foreach ($tool in $ssh, $scp) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "No se encontro '$tool' (instalar cliente OpenSSH)." }
}
foreach ($p in $RemoteStagingRoot, $BackupRoot) {
    if ($p -match '\s') { throw "La ruta remota '$p' no debe contener espacios." }
}

$remoteScriptLocal = Join-Path $PSScriptRoot 'Deploy-Stage.Remote.ps1'
if (-not (Test-Path -LiteralPath $remoteScriptLocal)) { throw "No se encontro $remoteScriptLocal" }

$sshTarget = if ($SshUser) { "$SshUser@$StageComputerName" } else { $StageComputerName }
$sshArgs = @('-p', $SshPort, '-o', 'ServerAliveInterval=30')
$scpArgs = @('-P', $SshPort, '-o', 'ServerAliveInterval=30')

$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$remoteStaging = Join-Path $RemoteStagingRoot $timestamp
$remoteStagingScp = ($remoteStaging -replace '\\', '/') + '/'

# Manifest JSON: evita problemas de quoting al pasar rutas por ssh/cmd.
$manifestLocal = Join-Path $publishRoot 'manifest.json'
[ordered]@{
    Timestamp           = $timestamp
    ApiDestination      = $ApiDestination
    FrontendDestination = $FrontendDestination
    ApiAppPool          = $ApiAppPool
    FrontendAppPool     = $FrontendAppPool
    FrontendService     = $FrontendService
    BackupRoot          = $BackupRoot
    BackupRetention     = $BackupRetention
    Purge               = [bool]$Purge
    Commit              = (git -C $repositoryRoot rev-parse --short HEAD)
} | ConvertTo-Json | Set-Content -LiteralPath $manifestLocal -Encoding UTF8

# -EncodedCommand funciona igual si el shell por defecto del OpenSSH remoto es cmd o PowerShell.
$mkdir = "New-Item -ItemType Directory -Force -Path '$remoteStaging' | Out-Null"
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($mkdir))
Invoke-Checked { & $ssh @sshArgs $sshTarget "powershell -NoProfile -NonInteractive -EncodedCommand $encoded" } "Creando staging remoto $remoteStaging"

$filesToCopy = @(
    (Join-Path $publishRoot 'backend-stage.zip'),
    (Join-Path $publishRoot 'frontend-stage.zip'),
    $manifestLocal,
    $remoteScriptLocal
)
Invoke-Checked { & $scp @scpArgs @filesToCopy "${sshTarget}:$remoteStagingScp" } 'Copiando paquetes .zip al Stage (scp)'

$remoteCmd = "powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$remoteStaging\Deploy-Stage.Remote.ps1`" -ManifestPath `"$remoteStaging\manifest.json`""
Invoke-Checked { & $ssh @sshArgs $sshTarget $remoteCmd } 'Deteniendo IIS/servicio, backup y extraccion en Stage'

Write-Host "`nDespliegue Stage completado. Backup remoto: $BackupRoot\$timestamp" -ForegroundColor Green
