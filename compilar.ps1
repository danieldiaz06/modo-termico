# Compila ModoTermico.exe con el compilador que trae Windows.
#   .\compilar.ps1 -Salida ruta.exe
# COMPILACION (la pone GitHub Actions) es el número con el que la app sabe si hay una versión nueva.
param([string]$Salida = (Join-Path $PSScriptRoot 'ModoTermico.exe'))
$ErrorActionPreference = 'Stop'
$numero = if ($env:COMPILACION) { [int]$env:COMPILACION } else { 0 }
$generado = Join-Path ([IO.Path]::GetTempPath()) "Compilacion-$PID.cs"
Set-Content $generado "static class Compilacion { public const int Numero = $numero; }" -Encoding utf8
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
try {
    & $csc /nologo /target:winexe /optimize /codepage:65001 "/out:$Salida" /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll (Join-Path $PSScriptRoot 'ModoTermico.cs') (Join-Path $PSScriptRoot 'Actualizador.cs') $generado
    if ($LASTEXITCODE) { throw 'No se ha podido compilar.' }
} finally { Remove-Item $generado }
