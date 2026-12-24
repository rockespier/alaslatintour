# Mide desde el propio servidor de Stage dónde se va el tiempo de respuesta del SSR.
# Solo lectura: hace peticiones GET y lee el uso de CPU/memoria; no cambia nada.
# Uso: .\scripts\Measure-StageSsr.ps1 -SshUser <usuario>
param(
    [Parameter(Mandatory = $true)][string]$SshUser,
    [string]$StageComputerName = '161.132.56.79',
    [string]$Domain = 'alasglobaltour.gestionaminegocio.com',
    [int]$SshPort = 22,
    [int]$NodePort = 4000
)

$remote = @'
$ErrorActionPreference = 'Continue'
$d = '__DOMAIN__'; $n = '__NODEPORT__'
$curl = (Get-Command curl.exe -ErrorAction SilentlyContinue).Source
if (-not $curl) { 'Falta curl.exe en el servidor'; exit 1 }
function T([string]$label, [string[]]$curlArgs, [int]$times = 3) {
    $vals = 1..$times | ForEach-Object {
        & $curl -s -o NUL -w '%{http_code} %{time_starttransfer}' @curlArgs
    }
    '{0,-46} {1}' -f $label, ($vals -join ' | ')
}
$fwd = @('-H', "X-Forwarded-Host: $d", '-H', 'X-Forwarded-Proto: https', '-H', 'Accept-Language: es')
'== 1. SSR directo en Node (sin IIS), código y segundos'
T 'node /es/contacto'          (@("http://127.0.0.1:$n/es/contacto") + $fwd)
T 'node /es (portada)'         (@("http://127.0.0.1:$n/es") + $fwd)
T 'node /favicon.ico (estático)' @("http://127.0.0.1:$n/favicon.ico")
'== 2. Lo mismo pasando por IIS en local (sin salir a internet)'
T 'iis-local /es/contacto'     @('--resolve', "${d}:443:127.0.0.1", "https://$d/es/contacto", '-H', 'Accept-Language: es')
'== 3. API como la llama el SSR (dominio público) vs. local'
foreach ($p in 'live', 'site-settings', 'public/home-config', 'rankings/leaders') {
    T "api publico  /$p"      @("https://$d/api/v1/$p")
    T "api local    /$p"      @('--resolve', "${d}:443:127.0.0.1", "https://$d/api/v1/$p")
}
'== 4. DNS del dominio visto desde el servidor'
try { (Resolve-DnsName $d -Type A -ErrorAction Stop | Where-Object IPAddress).IPAddress -join ', ' } catch { "$_" }
'== 5. Carga del servidor'
$os = Get-CimInstance Win32_OperatingSystem
'CPU uso %: ' + (Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average + ' | núcleos lógicos: ' + [Environment]::ProcessorCount
'RAM libre MB: ' + [math]::Round($os.FreePhysicalMemory / 1KB) + ' de ' + [math]::Round($os.TotalVisibleMemorySize / 1KB)
Get-Process node, w3wp -ErrorAction SilentlyContinue |
    Select-Object Name, Id, @{n='CPU_s';e={[math]::Round($_.CPU,1)}}, @{n='RAM_MB';e={[math]::Round($_.WorkingSet64/1MB)}}, StartTime |
    Format-Table -AutoSize | Out-String
'== 6. Versión de Node del servicio SSR'
$nodeExe = (Get-Process node -ErrorAction SilentlyContinue | Select-Object -First 1).Path
if (-not $nodeExe) { $nodeExe = (Get-Command node -ErrorAction SilentlyContinue).Source }
if (-not $nodeExe) { 'No se encontró node.exe'; exit 0 }
"$nodeExe " + (& $nodeExe -v)
'== 7. fetch desde Node (como lo hace el SSR), milisegundos'
$js = @"
const dns = require('node:dns');
const D = '$d';
const now = () => Math.round(performance.now());
const lookup = (opts) => new Promise((res) => { const s = now(); dns.lookup(D, opts, (e, a) => res((now() - s) + 'ms ' + (e ? e.code : JSON.stringify(a)))); });
(async () => {
  console.log('dns.lookup all      ', await lookup({ all: true }));
  console.log('dns.lookup ipv4     ', await lookup({ family: 4 }));
  console.log('dns.lookup ipv6     ', await lookup({ family: 6 }));
  for (const p of ['live', 'site-settings', 'public/home-config']) {
    const u = 'https://' + D + '/api/v1/' + p;
    const out = [];
    for (let i = 0; i < 3; i++) {
      const s = now();
      try { const r = await fetch(u); await r.arrayBuffer(); out.push(r.status + ' ' + (now() - s) + 'ms'); }
      catch (e) { out.push('ERR ' + ((e.cause && e.cause.code) || e.message) + ' ' + (now() - s) + 'ms'); }
    }
    console.log(('fetch /' + p).padEnd(28), out.join(' | '));
  }
})();
"@
$tmp = Join-Path $env:TEMP 'measure-ssr-fetch.cjs'
Set-Content -LiteralPath $tmp -Value $js -Encoding UTF8
& $nodeExe $tmp
'-- mismo fetch forzando IPv4 primero'
& $nodeExe --dns-result-order=ipv4first $tmp
Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue
'@
$remote = $remote.Replace('__DOMAIN__', $Domain).Replace('__NODEPORT__', "$NodePort")
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($remote))

$openSsh = Join-Path $env:WINDIR 'System32\OpenSSH\ssh.exe'
$ssh = if (Test-Path -LiteralPath $openSsh) { $openSsh } else { 'ssh' }
# The script goes through stdin: as -EncodedCommand it exceeds cmd.exe's 8191-character limit on the server.
$decode = 'iex ([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String([Console]::In.ReadToEnd())))'
$encoded | & $ssh -p $SshPort "$SshUser@$StageComputerName" "powershell -NoProfile -NonInteractive -Command `"$decode`""
