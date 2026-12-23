<h1 align="center">Modo térmico</h1>

<p align="center">
  <img src="assets/icono.png" width="96" alt=""><br>
  Switch a Lenovo LOQ's thermal mode with a shortcut, from any keyboard.<br>
  <a href="README.md">Leer en español</a>
</p>

![Icons for the quiet, balanced and performance modes](docs/iconos.png)

On my laptop the fan mode is changed with Fn+Q, but only from its built-in keyboard, and I use an external one.
With this, **Ctrl+Alt+Q** does the same from any keyboard: quiet → balanced → performance.
The icon of the new mode shows briefly on screen, in the style of the original indicator.

## Requirements

- Windows 10 or 11.
- A Lenovo that exposes the `LENOVO_GAMEZONE_DATA` WMI interface. Only tested on a **LOQ 15IAX9**.

Nothing else to install: it is compiled with the .NET Framework that ships with Windows.

## Installation

1. **[Download ModoTermico.zip](https://github.com/danieldiaz06/modo-termico/releases/latest/download/ModoTermico.zip)** and extract it to a folder.
2. Open `Instalar.cmd`. It asks for administrator permission once.

It is not signed, so Windows may show a warning before opening it. The ZIP only contains scripts and source code you
can read: the program is compiled on your computer during installation.

To remove it, open `Desinstalar.cmd`. For a different shortcut, install it from PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File .\instalar.ps1 -Atajo 'Ctrl+Alt+F'
```

## How it works

`ModoTermico.exe` starts at sign-in and waits for the shortcut without special permissions. When pressed, it runs a
scheduled task with administrator rights, which changes the mode. That is why the executable is installed in
Program Files: a program without those rights cannot modify it.

The last result is saved in `C:\Program Files\ModoTermico\ultimo.log`. It does not use the network or send any data.

## License

[MIT](LICENSE). Personal project, not affiliated with Lenovo. The icons are my own.
