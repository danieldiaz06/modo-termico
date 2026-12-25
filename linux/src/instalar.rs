//! Copia el programa en ~/.local/bin y crea el atajo de teclado del escritorio.

use crate::salida;
use std::path::PathBuf;

const ICONO: &[u8] = include_bytes!("../../assets/icono.svg");
const GNOME: &str = "org.gnome.settings-daemon.plugins.media-keys";
const RUTA: &str = "/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/modo-termico/";

fn casa() -> Result<PathBuf, String> {
    std::env::var_os("HOME").map(PathBuf::from).ok_or("No hay carpeta de usuario.".into())
}

fn escribir(ruta: PathBuf, datos: &[u8]) -> Result<(), String> {
    std::fs::create_dir_all(ruta.parent().unwrap()).and_then(|_| std::fs::write(&ruta, datos)).map_err(|e| format!("{}: {e}", ruta.display()))
}

/// La lista de atajos de GNOME con el nuestro añadido o quitado.
fn lista(actual: &str, poner: bool) -> String {
    let mut rutas: Vec<&str> = actual.split('\'').filter(|r| r.starts_with('/') && *r != RUTA).collect();
    if poner {
        rutas.push(RUTA);
    }
    let t: Vec<String> = rutas.iter().map(|r| format!("'{r}'")).collect();
    format!("[{}]", t.join(", "))
}

fn atajo_gnome(exe: &str, atajo: &str) -> bool {
    let Some(antes) = salida("gsettings", &["get", GNOME, "custom-keybindings"]) else { return false };
    let esquema = format!("{GNOME}.custom-keybinding:{RUTA}");
    let poner = |clave: &str, valor: &str| salida("gsettings", &["set", &esquema, clave, valor]).is_some();
    poner("name", "Modo térmico")
        && poner("command", exe)
        && poner("binding", atajo)
        && salida("gsettings", &["set", GNOME, "custom-keybindings", &lista(&antes, true)]).is_some()
}

/// «<Control><Alt>q» → «Ctrl+Alt+Q», como lo escribe Plasma.
fn atajo_plasma(atajo: &str) -> String {
    let t = atajo.replace("<Control>", "Ctrl+").replace("<Alt>", "Alt+").replace("<Shift>", "Shift+").replace("<Super>", "Meta+");
    let (mods, tecla) = t.rsplit_once('+').map_or(("", t.as_str()), |(m, k)| (m, k));
    if mods.is_empty() { tecla.to_uppercase() } else { format!("{mods}+{}", tecla.to_uppercase()) }
}

pub fn instalar(atajo: &str) -> Result<(), String> {
    let casa = casa()?;
    let exe = casa.join(".local/bin/modo-termico");
    let yo = std::env::current_exe().map_err(|e| e.to_string())?;
    if yo != exe {
        // Primero al lado y luego se cambia de nombre: así funciona aunque la copia anterior esté abierta.
        let nuevo = exe.with_extension("nuevo");
        std::fs::create_dir_all(exe.parent().unwrap()).map_err(|e| e.to_string())?;
        std::fs::copy(&yo, &nuevo).and_then(|_| std::fs::rename(&nuevo, &exe)).map_err(|e| e.to_string())?;
    }
    let ruta = exe.to_string_lossy();
    let tecla = atajo_plasma(atajo);
    let menu = format!(
        "[Desktop Entry]\nType=Application\nName=Modo térmico\nComment=Silencioso, equilibrado o rendimiento\nExec=\"{ruta}\"\nIcon=modo-termico\nCategories=System;\nX-KDE-Shortcuts={tecla}\n"
    );
    escribir(casa.join(".local/share/applications/modo-termico.desktop"), menu.as_bytes())?;
    escribir(casa.join(".local/share/icons/hicolor/scalable/apps/modo-termico.svg"), ICONO)?;
    println!("Instalado en {ruta}");

    let escritorio = std::env::var("XDG_CURRENT_DESKTOP").unwrap_or_default().to_uppercase();
    if escritorio.contains("GNOME") && atajo_gnome(&ruta, atajo) {
        println!("Atajo: {tecla}");
    } else if escritorio.contains("KDE") {
        escribir(casa.join(".local/share/kglobalaccel/modo-termico.desktop"), menu.as_bytes())?;
        println!("Atajo: {tecla} (al volver a iniciar sesión)");
    } else {
        println!("Pon tú el atajo en los ajustes de teclado de tu escritorio, con esta orden: {ruta}");
    }
    Ok(())
}

pub fn desinstalar() -> Result<(), String> {
    let casa = casa()?;
    if let Some(antes) = salida("gsettings", &["get", GNOME, "custom-keybindings"])
        && antes.contains(RUTA)
    {
        salida("gsettings", &["set", GNOME, "custom-keybindings", &lista(&antes, false)]);
        salida("gsettings", &["reset-recursively", &format!("{GNOME}.custom-keybinding:{RUTA}")]);
    }
    for f in [
        ".local/bin/modo-termico",
        ".local/share/applications/modo-termico.desktop",
        ".local/share/icons/hicolor/scalable/apps/modo-termico.svg",
        ".local/share/kglobalaccel/modo-termico.desktop",
    ] {
        let _ = std::fs::remove_file(casa.join(f));
    }
    println!("Modo térmico desinstalado.");
    Ok(())
}

#[cfg(test)]
mod pruebas {
    use super::*;

    #[test]
    fn no_pisa_los_atajos_que_ya_habia() {
        let otro = "['/org/gnome/otro/']";
        let con = lista(otro, true);
        assert_eq!(con, format!("['/org/gnome/otro/', '{RUTA}']"));
        assert_eq!(lista(&con, true), con);
        assert_eq!(lista(&con, false), otro);
        assert_eq!(lista("@as []", true), format!("['{RUTA}']"));
    }

    #[test]
    fn atajo_para_plasma() {
        assert_eq!(atajo_plasma("<Control><Alt>q"), "Ctrl+Alt+Q");
        assert_eq!(atajo_plasma("F9"), "F9");
    }
}
