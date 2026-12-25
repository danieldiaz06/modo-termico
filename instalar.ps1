# Instala ModoTermico. Pide permiso de administrador una vez.
# En el ZIP de la descarga ModoTermico.exe viene al lado; desde el código fuente, se compila.
#   .\instalar.ps1                      atajo Ctrl+Alt+Q
#   .\instalar.ps1 -Atajo 'Ctrl+Alt+F'  otra combinación
#   .\instalar.ps1 -Desinstalar
param([string]$Atajo = 'Ctrl+Alt+Q', [switch]$Desinstalar, [string]$FaseAdmin)
$ErrorActionPreference = 'Stop'
$tarea   = 'ModoTermico'
# En Archivos de programa: la tarea corre como administrador y el
# ejecutable no debe poder modificarlo un programa sin permisos.
$destino = Join-Path $env:ProgramFiles 'ModoTermico'
$exe     = Join-Path $destino 'ModoTermico.exe'
$acceso  = Join-Path ([Environment]::GetFolderPath('Startup')) 'Modo térmico.lnk'

if ($FaseAdmin) {
    if ($Desinstalar) {
        Unregister-ScheduledTask -TaskName $tarea, "${tarea}Actualizar" -Confirm:$false -ErrorAction SilentlyContinue
        if (Test-Path $destino) { Remove-Item $destino -Recurse -Force }
        exit 0
    }
    New-Item -ItemType Directory -Force $destino | Out-Null
    $hecho = Join-Path $PSScriptRoot 'ModoTermico.exe'
    if (Test-Path $hecho) { Copy-Item $hecho $exe -Force; Unblock-File $exe }
    else { & (Join-Path $PSScriptRoot 'compilar.ps1') -Salida $exe }
    $ajustes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances Parallel -Priority 4 -ExecutionTimeLimit (New-TimeSpan -Minutes 1)
    Register-ScheduledTask -TaskName $tarea -Force -Settings $ajustes `
        -Action (New-ScheduledTaskAction -Execute "`"$exe`"") `
        -Principal (New-ScheduledTaskPrincipal -UserId $FaseAdmin -LogonType Interactive -RunLevel Highest) `
        -Description 'Cambia el modo térmico del portátil (como Fn+Q)' | Out-Null
    # Actualización automática: al iniciar sesión (con dos minutos de margen) y cada día.
    $entrada = New-ScheduledTaskTrigger -AtLogOn -User $FaseAdmin
    $entrada.Delay = 'PT2M'
    Register-ScheduledTask -TaskName "${tarea}Actualizar" -Force `
        -Settings (New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -RunOnlyIfNetworkAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 10)) `
        -Trigger $entrada, (New-ScheduledTaskTrigger -Daily -At 13:00) `
        -Action (New-ScheduledTaskAction -Execute "`"$exe`"" -Argument '/actualizar') `
        -Principal (New-ScheduledTaskPrincipal -UserId $FaseAdmin -LogonType Interactive -RunLevel Highest) `
        -Description 'Busca versiones nuevas de ModoTermico en GitHub' | Out-Null
    exit 0
}

# Cierra el que está escuchando para poder reemplazarlo.
Get-Process ModoTermico -ErrorAction SilentlyContinue | Stop-Process -Force

$usuario = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$lista = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -FaseAdmin `"$usuario`""
if ($Desinstalar) { $lista += ' -Desinstalar' }
$p = Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -ArgumentList $lista -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "La parte de administrador falló (código $($p.ExitCode))." }

if ($Desinstalar) {
    if (Test-Path $acceso) { Remove-Item $acceso }
    'Desinstalado.'
} else {
    $s = (New-Object -ComObject WScript.Shell).CreateShortcut($acceso)
    $s.TargetPath = $exe
    $s.Arguments = "/escuchar $Atajo"
    $s.Description = 'Cambia el modo térmico (como Fn+Q)'
    $s.Save()
    Start-Process $acceso
    "Instalado. Atajo: $Atajo"
}
