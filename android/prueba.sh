#!/bin/bash
# Prueba en el emulador de GitHub Actions: instala, abre y guarda una captura.
set -e
P=com.misapps.modotermico
mkdir -p capturas
adb install -r "$1"
adb logcat -c
adb shell am start -W -n $P/.MainActivity
sleep 4
adb exec-out screencap -p > capturas/normal.png
adb shell cmd thermalservice override-status 2
sleep 4
adb exec-out screencap -p > capturas/caliente.png
adb shell cmd thermalservice reset
adb shell cmd statusbar add-tile $P/.Azulejo
adb shell cmd statusbar expand-settings
sleep 3
adb exec-out screencap -p > capturas/azulejo.png
adb shell pidof $P
if adb logcat -d -s AndroidRuntime:E | grep "$P"; then exit 1; fi
