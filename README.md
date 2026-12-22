# Modo térmico

Cambia el modo térmico de un Lenovo LOQ con **Ctrl+Alt+Q** desde cualquier teclado, igual que Fn+Q en el del portátil:
silencioso → equilibrado → rendimiento.

Pensado para un LOQ 15IAX9. Usa la interfaz WMI de Lenovo (`LENOVO_GAMEZONE_DATA`).

- Instalar: `powershell -ExecutionPolicy Bypass -File .\instalar.ps1`
- Otra combinación: añade `-Atajo 'Ctrl+Alt+F'`
- Desinstalar: añade `-Desinstalar`

Al iniciar sesión arranca `ModoTermico.exe`, que espera el atajo sin permisos especiales. Al pulsarlo lanza una tarea
programada con permisos de administrador, que es la que cambia el modo.
El último resultado queda en `C:\Program Files\ModoTermico\ultimo.log`.
