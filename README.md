<h1 align="center">Modo térmico</h1>

<p align="center">
  <img src="assets/icono.png" width="96" alt=""><br>
  Cambia el modo térmico del portátil con un atajo, desde cualquier teclado. Para Windows y Linux; en Android, enseña el calor del móvil.<br>
  <a href="README.en.md">Read in English</a>
</p>

![Iconos de los modos silencioso, equilibrado y rendimiento](docs/iconos.png)

En mi portátil el modo de los ventiladores se cambia con Fn+Q, pero solo desde su propio teclado, y yo uso uno
externo. Con esto **Ctrl+Alt+Q** hace lo mismo desde cualquiera: silencioso → equilibrado → rendimiento.
Al cambiar aparece un momento el icono del modo, al estilo del aviso original.

## Requisitos

| Sistema | Qué hace | Requisitos |
|---|---|---|
| Windows 10/11 | Cambia el modo, como Fn+Q | Un Lenovo con la interfaz WMI `LENOVO_GAMEZONE_DATA`. Solo está probado en un **LOQ 15IAX9** |
| Linux | Cambia el modo, como Fn+Q | `power-profiles-daemon`, que ya traen GNOME y Plasma. Vale para cualquier marca que lo admita |
| Android 8 o posterior | Enseña si el móvil se está calentando | Ninguno. Android no deja cambiar el modo térmico |

## Instalación en Windows

1. **[Descarga ModoTermico.zip](https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico.zip)** y extráelo en una carpeta.
2. Abre `Instalar.cmd`. Pide permiso de administrador una vez.

Como no está firmado, Windows puede avisar antes de abrirlo. El programa del ZIP lo compila GitHub Actions a partir de
este código. Si prefieres compilarlo tú, descarga el repositorio y abre `Instalar.cmd`: usa el .NET Framework que ya
trae Windows.

Para quitarlo, abre `Desinstalar.cmd`. Si prefieres otra combinación, instálalo desde PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\instalar.ps1 -Atajo 'Ctrl+Alt+F'
```

## Instalación en Linux

Un solo archivo de menos de 1 MB, hecho en Rust sin dependencias. Funciona en cualquier distribución x86_64.

```sh
curl -LO https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico-x86_64
chmod +x ModoTermico-x86_64
./ModoTermico-x86_64 --instalar
```

Se copia en `~/.local/bin/modo-termico` y crea el atajo **Ctrl+Alt+Q** en GNOME y en Plasma (aquí, al volver a iniciar
sesión). En otros escritorios hay que poner el atajo a mano, con esa orden. Para otra combinación:
`--instalar '<Control><Alt>f'`. Para quitarlo, `modo-termico --desinstalar`.

## Instalación en Android

<img src="docs/android.png" width="220" align="right" alt="Modo térmico en Android">

**[Descarga ModoTermico.apk](https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico.apk)** y ábrelo en el móvil.

Android no permite que una app cambie el modo térmico, y tampoco controla el del portátil. Lo que hace es enseñar el
estado térmico del móvil y la temperatura de la batería, y abrir el ahorro de batería, que es lo que más lo enfría.
También tiene un botón para los ajustes rápidos.

## Actualización automática

Una vez al día se mira en las *Releases* de este repositorio si hay una versión nueva; si la hay, se descarga, se
comprueba su SHA-256 y se instala. Para eso se conecta a GitHub. No envía ningún dato.

- **Windows**: lo hace la tarea programada `ModoTermicoActualizar`, y se usa desde el siguiente inicio de sesión.
- **Linux**: al usar el atajo. Necesita `curl`.
- **Android**: la primera vez pide permiso; desde Android 12 las siguientes se instalan solas.

## Cómo funciona

En Windows: al iniciar sesión arranca `ModoTermico.exe`, que espera el atajo sin permisos especiales. Al pulsarlo lanza una
tarea programada con permisos de administrador, que es la que cambia el modo. Por eso el ejecutable se instala en
Archivos de programa: así un programa sin permisos no puede modificarlo.

El último resultado queda en `C:\Program Files\ModoTermico\ultimo.log`.

En Linux el modo se cambia con `powerprofilesctl` y, si no está, con `/sys/firmware/acpi/platform_profile`.

Cada push a `main` compila las tres versiones y publica una nueva. El código de Linux está en [`linux/`](linux) y el de
Android, en Kotlin y sin librerías, en [`android/`](android).

## Licencia

[MIT](LICENSE). Proyecto personal, sin relación con Lenovo. Los iconos son propios.
