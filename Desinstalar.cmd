@echo off
if not exist "%~dp0instalar.ps1" (
  echo Extrae primero todo el ZIP en una carpeta y vuelve a abrir este archivo.
  echo Extract the whole ZIP to a folder first, then open this file again.
  pause
  exit /b 1
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar.ps1" -Desinstalar
pause
