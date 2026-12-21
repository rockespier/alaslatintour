# Desplegar en Stage con `Deploy-Stage.ps1`

El script compila la API y el frontend en tu PC, los copia por SSH al servidor Windows y reemplaza la versión publicada, con backup previo. El sitio queda detenido durante el backup y la copia.

## Antes de desplegar

- **Se publica lo que hay en tu carpeta**, incluidos los cambios sin commit. Comprueba la rama:
  ```powershell
  cd C:\repo\rtres-net\alas
  git switch main
  git pull
  git status
  ```
- **La base de datos se migra sola** cuando arranca la API nueva. Si la versión trae migraciones, haz antes un backup de la base: el script solo respalda archivos.
- Cierra `ng serve` y `dotnet run`: pueden bloquear archivos durante la compilación.

## Preparación (una sola vez)

**En tu PC:** .NET SDK 9 o superior, Node.js con npm, Git y el cliente OpenSSH de Windows. Carga tu llave SSH en el agente:

```powershell
Get-Service ssh-agent          # debe estar en Running
ssh-add $HOME\.ssh\id_ed25519  # ajusta la ruta de tu llave
ssh <usuario-ssh>@161.132.56.79 hostname
```

El último comando debe responder con el nombre del servidor sin pedir contraseña. Si el servicio está detenido, ejecuta como administrador:

```powershell
Set-Service ssh-agent -StartupType Automatic
Start-Service ssh-agent
```

**En el servidor:**
- OpenSSH Server activo y tu llave pública autorizada.
- El usuario SSH debe poder administrar IIS y servicios, y escribir en `C:\Publish\Alas` y `C:\alas-deploy`.
- El App Pool y el servicio `AlasfrontendSSR` deben existir: el script no los crea.
- La configuración (cadena de conexión, JWT, correo, PayPal) debe estar en el servidor. El script no envía ningún `appsettings*.json` ni modifica los que ya están allí.
- No la guardes en el `web.config` de la API: cada despliegue lo sobrescribe. Usa `appsettings*.json` o variables de entorno del App Pool.

## Desplegar

**1. Opcional: compila sin tocar el servidor.** Los tres primeros parámetros son obligatorios, aunque aquí no se usan.

```powershell
.\scripts\Deploy-Stage.ps1 -StageComputerName x -ApiDestination x -FrontendDestination x -PackageOnly
```

El resultado queda en `publish\`. Esa carpeta se borra y se vuelve a crear en cada ejecución.

**2. Despliega:**

```powershell
.\scripts\Deploy-Stage.ps1 `
    -StageComputerName "161.132.56.79" `
    -SshUser "<usuario-ssh>" `
    -ApiDestination "C:\Publish\Alas\api" `
    -FrontendDestination "C:\Publish\Alas\frontend" `
    -ApiAppPool "alasglobaltour.gestionaminegocio.com" `
    -FrontendAppPool "alasglobaltour.gestionaminegocio.com" `
    -FrontendService "AlasfrontendSSR"
```

La API y el frontend comparten App Pool. Indica siempre los pools y el servicio: si los omites, no se detienen y la copia puede fallar por archivos en uso.

**3. Comprueba el resultado.** Al terminar debe aparecer `Despliegue Stage completado` con la ruta del backup. El script no verifica que el sitio responda, así que revisa:
- La salida no contiene líneas con `ADVERTENCIA`.
- La web abre: https://alasglobaltour.gestionaminegocio.com
- La API responde: https://alasglobaltour.gestionaminegocio.com/api/v1/circuits

La primera petición a la API puede tardar, porque aplica las migraciones pendientes.

## Opciones

| Parámetro | Uso | Por defecto |
|---|---|---|
| `-SkipNpmCi` | No reinstala las dependencias del frontend. Úsalo solo si `package-lock.json` no cambió. | No |
| `-PackageOnly` | Solo compila; no toca el servidor. | No |
| `-Purge` | Borra del destino lo que no viene en el paquete, salvo `appsettings*.json` y las carpetas `logs`. Comprueba antes que no haya archivos subidos a mano. | No |
| `-SshUser` | Usuario SSH. Si se omite, usa `~/.ssh/config` o tu usuario de Windows. | — |
| `-SshPort` | Puerto SSH. | `22` |
| `-RemoteStagingRoot` | Carpeta temporal en el servidor, sin espacios en la ruta. | `C:\alas-deploy\staging` |
| `-BackupRoot` | Carpeta de backups en el servidor, sin espacios en la ruta. | `C:\alas-deploy\backups` |
| `-BackupRetention` | Backups que se conservan. Con `0` no se borra ninguno. | `5` |

## Volver a la versión anterior

Si falla la copia, el script restaura el backup por su cuenta. Si el despliegue termina pero la versión tiene problemas, restaura a mano **en el servidor**, en PowerShell como administrador:

```powershell
Get-ChildItem C:\alas-deploy\backups     # elige la fecha a restaurar

$backup = 'C:\alas-deploy\backups\<aaaammdd-hhmmss>'
$pool = 'alasglobaltour.gestionaminegocio.com'
Import-Module WebAdministration

# robocopy /MIR borra del destino lo que no está en el origen: solo se ejecuta si el backup existe.
if ((Test-Path "$backup\backend\AlasApp.Api.dll") -and (Test-Path "$backup\frontend\server")) {
    Stop-Service AlasfrontendSSR
    Stop-WebAppPool $pool
    while ((Get-WebAppPoolState $pool).Value -ne 'Stopped') { Start-Sleep 1 }

    robocopy "$backup\backend"  C:\Publish\Alas\api      /MIR
    robocopy "$backup\frontend" C:\Publish\Alas\frontend /MIR

    Start-Service AlasfrontendSSR
    Start-WebAppPool $pool
} else { Write-Warning "Backup incompleto o inexistente: $backup" }
```

Esto no revierte la base de datos. Si la versión nueva aplicó migraciones, comprueba que la anterior funciona con ellas o restaura también el backup de la base.

## Problemas frecuentes

| Mensaje | Qué hacer |
|---|---|
| `la ejecución de scripts está deshabilitada` | En esa terminal: `Set-ExecutionPolicy -Scope Process Bypass` |
| `Permission denied (publickey)` | Comprueba la llave con `ssh-add -l` y el valor de `-SshUser`. |
| `npm ci` falla con `EPERM` o `EBUSY` | Cierra `ng serve` y el editor, y vuelve a intentarlo. |
| `No existe el App Pool` o `No existe el servicio Windows` | Revisa el nombre en IIS o con `Get-Service`. |
| `El App Pool no se detuvo en 60s` | Detenlo desde IIS y repite el despliegue. |
| Error 502 en la web | El frontend no responde en el puerto 4000: `Restart-Service AlasfrontendSSR`. Si sigue igual, revisa el log del servicio. |
| Error 500 o 500.30 en la API | Suele ser la configuración o una migración. Mira el Visor de eventos > Aplicación. |
| Error 500.50 en la web | Faltan permitir las variables `HTTP_X_FORWARDED_HOST` y `HTTP_X_FORWARDED_PROTO` en IIS. El comando está en `frontend/deploy/web.config`. |
