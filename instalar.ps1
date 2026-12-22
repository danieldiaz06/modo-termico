# Compila e instala ModoTermico. Pide permiso de administrador una vez.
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
        Unregister-ScheduledTask -TaskName $tarea -Confirm:$false -ErrorAction SilentlyContinue
        if (Test-Path $destino) { Remove-Item $destino -Recurse -Force }
        exit 0
    }
    New-Item -ItemType Directory -Force $destino | Out-Null
    $csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /target:winexe /optimize /codepage:65001 "/out:$exe" /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll (Join-Path $PSScriptRoot 'ModoTermico.cs')
    if ($LASTEXITCODE) { exit 1 }
    $ajustes = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -MultipleInstances Parallel -Priority 4 -ExecutionTimeLimit (New-TimeSpan -Minutes 1)
    Register-ScheduledTask -TaskName $tarea -Force -Settings $ajustes `
        -Action (New-ScheduledTaskAction -Execute "`"$exe`"") `
        -Principal (New-ScheduledTaskPrincipal -UserId $FaseAdmin -LogonType Interactive -RunLevel Highest) `
        -Description 'Cambia el modo térmico del portátil (como Fn+Q)' | Out-Null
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
