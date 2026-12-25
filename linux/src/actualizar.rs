//! Actualización automática: baja la versión nueva de las Releases de GitHub, comprueba su SHA-256 y sustituye el
//! ejecutable. Descarga `curl`, así no hace falta ninguna librería de red.

use std::path::{Path, PathBuf};
use std::process::{Command, Stdio};
use std::time::Duration;

const ORIGEN: &str = "https://github.com/danieldiaz06/modo-termico/releases/latest/download";
const PLATAFORMA: &str = "linux";

/// Número de la compilación de GitHub Actions; 0 si se ha compilado en local (no se actualiza).
fn propia() -> u64 {
    option_env!("COMPILACION").and_then(|n| n.parse().ok()).unwrap_or(0)
}

/// Una vez al día como mucho, en otro proceso para no retrasar el atajo.
pub fn de_vez_en_cuando() {
    let Some(marca) = std::env::var_os("HOME").map(|h| PathBuf::from(h).join(".cache/modo-termico-actualizacion")) else { return };
    let reciente = std::fs::metadata(&marca).and_then(|m| m.modified()).is_ok_and(|t| t.elapsed().is_ok_and(|d| d < Duration::from_secs(24 * 3600)));
    if propia() == 0 || reciente {
        return;
    }
    let _ = std::fs::create_dir_all(marca.parent().unwrap());
    let _ = std::fs::write(&marca, "");
    if let Some(exe) = ejecutable() {
        let _ = Command::new(exe).arg("--actualizar").stdin(Stdio::null()).stdout(Stdio::null()).stderr(Stdio::null()).spawn();
    }
}

pub fn ahora() {
    match comprobar() {
        Some(true) => println!("Actualizado."),
        Some(false) => println!("Ya es la última versión."),
        None => println!("No se ha podido comprobar."),
    }
}

fn ejecutable() -> Option<PathBuf> {
    std::env::current_exe().ok()
}

/// (compilación, nombre, SHA-256) del archivo de esta plataforma.
fn leer_ficha(texto: &str, plataforma: &str) -> Option<(u64, String, String)> {
    // La escribe nuestro propio flujo de GitHub, siempre con la misma forma: no hace falta un lector de JSON completo.
    let junto: String = texto.chars().filter(|c| !c.is_whitespace()).collect();
    let tras = |t: &str, clave: &str| t.split_once(clave).map(|(_, r)| r.to_owned());
    let numero = tras(&junto, "\"compilacion\":")?;
    let compilacion = numero.split(|c: char| !c.is_ascii_digit()).next()?.parse().ok()?;
    let bloque = tras(&junto, &format!("\"{plataforma}\":{{"))?;
    let bloque = bloque.split('}').next()?;
    let campo = |clave: &str| Some(tras(bloque, &format!("\"{clave}\":\""))?.split('"').next()?.to_owned());
    let (nombre, suma) = (campo("nombre")?, campo("sha256")?);
    let nombre_valido = !nombre.is_empty() && nombre.chars().all(|c| c.is_ascii_alphanumeric() || "._-".contains(c));
    let suma_valida = suma.len() == 64 && suma.chars().all(|c| c.is_ascii_hexdigit());
    (nombre_valido && suma_valida).then_some((compilacion, nombre, suma))
}

/// `Some(true)` si se ha puesto una versión nueva; `None` si algo falla (sin red, sin permiso para escribir...).
fn comprobar() -> Option<bool> {
    let exe = ejecutable()?;
    let (nuevo, viejo) = (exe.with_extension("nuevo"), exe.with_extension("viejo"));
    bajar(&format!("{ORIGEN}/actualizacion.json"), &nuevo)?;
    let ficha = std::fs::read_to_string(&nuevo).ok();
    let _ = std::fs::remove_file(&nuevo);
    let (compilacion, nombre, suma) = leer_ficha(&ficha?, PLATAFORMA)?;
    if compilacion <= propia() {
        return Some(false);
    }
    bajar(&format!("{ORIGEN}/{nombre}"), &nuevo)?;
    if !sha256(&nuevo).is_some_and(|s| s.eq_ignore_ascii_case(&suma)) {
        let _ = std::fs::remove_file(&nuevo);
        return None;
    }
    {
        use std::os::unix::fs::PermissionsExt;
        std::fs::set_permissions(&nuevo, std::fs::Permissions::from_mode(0o755)).ok()?;
    }
    // Un ejecutable en marcha no se puede sobrescribir, pero sí cambiar de nombre.
    std::fs::rename(&exe, &viejo).ok()?;
    if std::fs::rename(&nuevo, &exe).is_err() {
        let _ = std::fs::rename(&viejo, &exe);
        return None;
    }
    let _ = std::fs::remove_file(&viejo);
    Some(true)
}

fn bajar(url: &str, destino: &Path) -> Option<()> {
    let r = Command::new("curl")
        .args(["-fsSL", "--proto", "=https", "--max-time", "600", "-o"])
        .arg(destino)
        .arg(url)
        .status()
        .ok()?;
    r.success().then_some(())
}

fn sha256(archivo: &Path) -> Option<String> {
    let r = Command::new("sha256sum").arg(archivo).output().ok()?;
    let t = String::from_utf8(r.stdout).ok()?;
    // Con nombres raros, sha256sum antepone una barra invertida.
    Some(t.split_whitespace().next()?.trim_start_matches('\\').to_owned())
}

#[cfg(test)]
mod pruebas {
    use super::*;

    #[test]
    fn lee_la_ficha_de_su_plataforma() {
        let s = "ab".repeat(32);
        let t = format!(
            "{{\"compilacion\": 12, \"archivos\": {{\"windows\": {{\"nombre\":\"ModoTermico.exe\",\"sha256\":\"{s}\"}},\n\"linux\":{{\"nombre\":\"ModoTermico-x86_64\",\"sha256\":\"{s}\"}}}}}}"
        );
        assert_eq!(leer_ficha(&t, "linux"), Some((12, "ModoTermico-x86_64".into(), s.clone())));
        assert_eq!(leer_ficha(&t, "windows"), Some((12, "ModoTermico.exe".into(), s)));
        assert_eq!(leer_ficha(&t, "android"), None);
        assert_eq!(leer_ficha(&t.replace("ModoTermico.exe", "../otro.exe"), "windows"), None);
    }

    #[test]
    fn calcula_el_sha256() {
        let f = std::env::temp_dir().join(format!("modo-termico-sha-{}", std::process::id()));
        std::fs::write(&f, "abc").unwrap();
        let s = sha256(&f).unwrap();
        std::fs::remove_file(&f).unwrap();
        assert_eq!(s.to_lowercase(), "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }
}
