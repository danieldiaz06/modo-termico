<h1 align="center">Modo térmico</h1>

<p align="center">
  <img src="assets/icono.png" width="96" alt=""><br>
  Switch the laptop's thermal mode with a shortcut, from any keyboard. For Windows and Linux; on Android, it shows how hot the phone is.<br>
  <a href="README.md">Leer en español</a>
</p>

![Icons for the quiet, balanced and performance modes](docs/iconos.png)

On my laptop the fan mode is changed with Fn+Q, but only from its built-in keyboard, and I use an external one.
With this, **Ctrl+Alt+Q** does the same from any keyboard: quiet → balanced → performance.
The icon of the new mode shows briefly on screen, in the style of the original indicator.

## Requirements

| System | What it does | Requirements |
|---|---|---|
| Windows 10/11 | Changes the mode, like Fn+Q | A Lenovo with the `LENOVO_GAMEZONE_DATA` WMI interface. Only tested on a **LOQ 15IAX9** |
| Linux | Changes the mode, like Fn+Q | `power-profiles-daemon`, included with GNOME and Plasma. Any brand it supports |
| Android 8 or later | Shows whether the phone is heating up | None. Android does not allow changing the thermal mode |

## Installation on Windows

1. **[Download ModoTermico.zip](https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico.zip)** and extract it to a folder.
2. Open `Instalar.cmd`. It asks for administrator permission once.

It is not signed, so Windows may show a warning before opening it. The program in the ZIP is built by GitHub
Actions from this code. To compile it yourself, download the repository and open `Instalar.cmd`: it uses the .NET
Framework that ships with Windows.

To remove it, open `Desinstalar.cmd`. For a different shortcut, install it from PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\instalar.ps1 -Atajo 'Ctrl+Alt+F'
```

## Installation on Linux

A single file under 1 MB, written in Rust with no dependencies. It runs on any x86_64 distribution.

```sh
curl -LO https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico-x86_64
chmod +x ModoTermico-x86_64
./ModoTermico-x86_64 --instalar
```

It is copied to `~/.local/bin/modo-termico` and gets the **Ctrl+Alt+Q** shortcut on GNOME and Plasma (there, after
signing in again). On other desktops, add the shortcut yourself with that command. For a different one:
`--instalar '<Control><Alt>f'`. To remove it, `modo-termico --desinstalar`.

## Installation on Android

<img src="docs/android.png" width="220" align="right" alt="Modo térmico on Android">

**[Download ModoTermico.apk](https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico.apk)** and open it on the phone.

Android does not let an app change the thermal mode, and this app does not control the laptop's either. It shows the
phone's thermal status and battery temperature, and opens battery saver, which cools it the most. It also has a quick
settings tile. The interface is in Spanish.

## Automatic updates

Once a day it checks this repository's releases for a new version, downloads it, verifies its SHA-256 and installs it.
It connects to GitHub for that and sends no data.

- **Windows**: done by the `ModoTermicoActualizar` scheduled task; used from the next sign-in.
- **Linux**: when you use the shortcut. Needs `curl`.
- **Android**: the first time asks for permission; from Android 12 on, later ones install themselves.

## How it works

On Windows, `ModoTermico.exe` starts at sign-in and waits for the shortcut without special permissions. When pressed, it runs a
scheduled task with administrator rights, which changes the mode. That is why the executable is installed in
Program Files: a program without those rights cannot modify it.

The last result is saved in `C:\Program Files\ModoTermico\ultimo.log`.

On Linux the mode is changed with `powerprofilesctl` or, without it, `/sys/firmware/acpi/platform_profile`.

Every push to `main` builds the three versions and publishes a new one. The Linux code is in [`linux/`](linux) and the
Android code, in Kotlin without libraries, in [`android/`](android).

## License

[MIT](LICENSE). Personal project, not affiliated with Lenovo. The icons are my own.
