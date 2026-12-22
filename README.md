<h1 align="center">Modo térmico</h1>

<p align="center">
  <img src="assets/icono.png" width="96" alt=""><br>
  Cambia el modo térmico de un Lenovo LOQ con un atajo, desde cualquier teclado.<br>
  <a href="README.en.md">Read in English</a>
</p>

![Iconos de los modos silencioso, equilibrado y rendimiento](docs/iconos.png)

En mi portátil el modo de los ventiladores se cambia con Fn+Q, pero solo desde su propio teclado, y yo uso uno
externo. Con esto **Ctrl+Alt+Q** hace lo mismo desde cualquiera: silencioso → equilibrado → rendimiento.
Al cambiar aparece un momento el icono del modo, al estilo del aviso original.

## Requisitos

- Windows 10 u 11.
- Un Lenovo que exponga la interfaz WMI `LENOVO_GAMEZONE_DATA`. Solo está probado en un **LOQ 15IAX9**.

No hay que instalar nada más: se compila con el .NET Framework que ya trae Windows.

## Instalación

Descarga el repositorio y, desde su carpeta, ejecuta en PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

Pide permiso de administrador una vez.

- Otra combinación: añade `-Atajo 'Ctrl+Alt+F'`
- Desinstalar: añade `-Desinstalar`

## Cómo funciona

Al iniciar sesión arranca `ModoTermico.exe`, que espera el atajo sin permisos especiales. Al pulsarlo lanza una
tarea programada con permisos de administrador, que es la que cambia el modo. Por eso el ejecutable se instala en
Archivos de programa: así un programa sin permisos no puede modificarlo.

El último resultado queda en `C:\Program Files\ModoTermico\ultimo.log`. No usa la red ni envía datos.

## Licencia

[MIT](LICENSE). Proyecto personal, sin relación con Lenovo. Los iconos son propios.
