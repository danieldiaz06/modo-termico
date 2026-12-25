//! Pasa al modo térmico siguiente: silencioso → equilibrado → rendimiento.
//! Usa power-profiles-daemon (o tuned-ppd) y, si no está, el perfil del firmware en /sys.

mod actualizar;
mod instalar;

use std::path::Path;
use std::process::{Command, ExitCode, Stdio};

const PERFIL: &str = "/sys/firmware/acpi/platform_profile";

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Modo {
    Silencioso,
    Equilibrado,
    Rendimiento,
}

use Modo::*;

impl Modo {
    fn nombre(self) -> &'static str {
        match self {
            Silencioso => "Silencioso",
            Equilibrado => "Equilibrado",
            Rendimiento => "Rendimiento",
        }
    }

    /// Nombres que reconocen power-profiles-daemon y el firmware.
    fn claves(self) -> &'static [&'static str] {
        match self {
            Silencioso => &["power-saver", "low-power", "quiet", "cool"],
            Equilibrado => &["balanced"],
            Rendimiento => &["performance", "balanced-performance"],
        }
    }

    fn de(clave: &str) -> Option<Self> {
        [Silencioso, Equilibrado, Rendimiento].into_iter().find(|m| m.claves().contains(&clave))
    }

    fn siguiente(self) -> Self {
        match self {
            Silencioso => Equilibrado,
            Equilibrado => Rendimiento,
            Rendimiento => Silencioso,
        }
    }
}

/// Siguiente modo que ofrece el equipo, con el nombre que usa.
fn elegir(actual: Modo, disponibles: &[String]) -> Option<(Modo, String)> {
    let mut m = actual;
    for _ in 0..2 {
        m = m.siguiente();
        if let Some(c) = m.claves().iter().find(|c| disponibles.iter().any(|d| d == *c)) {
            return Some((m, c.to_string()));
        }
    }
    None
}

enum Control {
    Demonio,
    Firmware,
}

impl Control {
    fn buscar() -> Option<Self> {
        if salida("powerprofilesctl", &["get"]).is_some() {
            Some(Self::Demonio)
        } else if Path::new(PERFIL).exists() {
            Some(Self::Firmware)
        } else {
            None
        }
    }

    fn actual(&self) -> Option<Modo> {
        let t = match self {
            Self::Demonio => salida("powerprofilesctl", &["get"])?,
            Self::Firmware => std::fs::read_to_string(PERFIL).ok()?,
        };
        Modo::de(t.trim())
    }

    fn disponibles(&self) -> Vec<String> {
        match self {
            Self::Demonio => perfiles(&salida("powerprofilesctl", &["list"]).unwrap_or_default()),
            Self::Firmware => std::fs::read_to_string(format!("{PERFIL}_choices")).unwrap_or_default().split_whitespace().map(str::to_owned).collect(),
        }
    }

    fn poner(&self, clave: &str) -> Result<(), String> {
        match self {
            Self::Demonio => {
                let r = Command::new("powerprofilesctl").args(["set", clave]).output().map_err(|e| e.to_string())?;
                if r.status.success() { Ok(()) } else { Err(String::from_utf8_lossy(&r.stderr).trim().to_owned()) }
            }
            Self::Firmware => std::fs::write(PERFIL, clave).map_err(|e| {
                if e.kind() == std::io::ErrorKind::PermissionDenied {
                    "Hace falta el paquete power-profiles-daemon para cambiarlo sin ser administrador.".into()
                } else {
                    e.to_string()
                }
            }),
        }
    }
}

/// Las líneas «* balanced:» o «  performance:» de `powerprofilesctl list`.
fn perfiles(lista: &str) -> Vec<String> {
    lista
        .lines()
        .filter_map(|l| l.trim_start_matches('*').trim().strip_suffix(':'))
        .filter(|n| Modo::de(n).is_some())
        .map(str::to_owned)
        .collect()
}

/// Lo que escribe un programa, o `None` si no está o falla.
fn salida(programa: &str, argumentos: &[&str]) -> Option<String> {
    let r = Command::new(programa).args(argumentos).stderr(Stdio::null()).output().ok()?;
    r.status.success().then(|| String::from_utf8_lossy(&r.stdout).into_owned())
}

fn avisar(titulo: &str, texto: &str) {
    println!("{titulo} {texto}");
    let _ = Command::new("notify-send")
        .args(["-a", "Modo térmico", "-i", "modo-termico", "-t", "1500"])
        // Cada aviso sustituye al anterior, para que no se amontonen al pulsar varias veces.
        .args(["-h", "string:x-canonical-private-synchronous:modo-termico"])
        .args([titulo, texto])
        .stderr(Stdio::null())
        .status();
}

fn cambiar() -> Result<Modo, String> {
    let c = Control::buscar().ok_or("Este equipo no deja cambiar el modo térmico (falta power-profiles-daemon o el soporte del fabricante).")?;
    let actual = c.actual().ok_or("No se reconoce el modo actual.")?;
    let (modo, clave) = elegir(actual, &c.disponibles()).ok_or("El equipo solo tiene un modo.")?;
    c.poner(&clave)?;
    match c.actual() {
        Some(m) if m == modo => Ok(modo),
        otro => Err(format!("No se pudo cambiar: sigue en {}", otro.unwrap_or(actual).nombre())),
    }
}

const AYUDA: &str = "\
modo-termico              pasa al modo siguiente
modo-termico --estado     dice el modo actual
modo-termico --instalar [atajo]
                          lo copia en ~/.local/bin y le pone un atajo (Ctrl+Alt+Q)
modo-termico --desinstalar";

fn main() -> ExitCode {
    let a: Vec<String> = std::env::args().skip(1).collect();
    let r = match a.first().map(String::as_str) {
        None => match cambiar() {
            Ok(m) => {
                avisar(m.nombre(), "");
                actualizar::de_vez_en_cuando();
                Ok(())
            }
            Err(e) => {
                avisar("Modo térmico", &e);
                Err(String::new())
            }
        },
        Some("--estado") => match Control::buscar().and_then(|c| c.actual()) {
            Some(m) => {
                println!("{}", m.nombre());
                Ok(())
            }
            None => Err("Este equipo no informa de su modo térmico.".into()),
        },
        Some("--instalar") => instalar::instalar(a.get(1).map_or("<Control><Alt>q", String::as_str)),
        Some("--desinstalar") => instalar::desinstalar(),
        Some("--actualizar") => {
            actualizar::ahora();
            Ok(())
        }
        _ => {
            println!("{AYUDA}");
            Ok(())
        }
    };
    match r {
        Ok(()) => ExitCode::SUCCESS,
        Err(e) => {
            if !e.is_empty() {
                eprintln!("{e}");
            }
            ExitCode::FAILURE
        }
    }
}

#[cfg(test)]
mod pruebas {
    use super::*;

    #[test]
    fn da_la_vuelta_entera() {
        let d: Vec<String> = ["low-power", "balanced", "performance"].map(String::from).into();
        assert_eq!(elegir(Silencioso, &d).unwrap(), (Equilibrado, "balanced".into()));
        assert_eq!(elegir(Equilibrado, &d).unwrap(), (Rendimiento, "performance".into()));
        assert_eq!(elegir(Rendimiento, &d).unwrap(), (Silencioso, "low-power".into()));
        // Sin modo de rendimiento se salta.
        assert_eq!(elegir(Equilibrado, &d[..2]).unwrap(), (Silencioso, "low-power".into()));
        assert_eq!(elegir(Equilibrado, &d[1..2]), None);
    }

    #[test]
    fn lista_de_powerprofilesctl() {
        let t = "  performance:\n    CpuDriver:\tintel_pstate\n    Degraded:   no\n\n* balanced:\n    PlatformDriver:\tplatform_profile\n\n  power-saver:\n";
        assert_eq!(perfiles(t), ["performance", "balanced", "power-saver"]);
    }
}
