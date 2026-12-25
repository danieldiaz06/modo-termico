using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// ModoTermico.exe /actualizar: busca una versión nueva en GitHub y sustituye el ejecutable.
// Lo lanza una tarea programada con permisos de administrador (al iniciar sesión y una vez al día).
// Todo pasa dentro de Archivos de programa, donde un programa sin permisos no puede cambiar nada.
static class Actualizador
{
    const string Origen = "https://github.com/danieldiaz06/modo-termico/releases/latest/download/";

    public static int Ejecutar()
    {
        string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
        string viejo = exe + ".viejo", nuevo = exe + ".nuevo";
        try { File.Delete(viejo); } catch { } // sigue en uso hasta cerrar sesión
        if (Compilacion.Numero <= 0) return 0; // compilado en local

        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var web = new WebClient())
        {
            var ficha = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(web.DownloadString(Origen + "actualizacion.json"));
            if (Convert.ToInt32(ficha["compilacion"]) <= Compilacion.Numero) return 0;
            var archivo = (Dictionary<string, object>)((Dictionary<string, object>)ficha["archivos"])["windows"];
            string nombre = (string)archivo["nombre"];
            if (!Regex.IsMatch(nombre, @"^[A-Za-z0-9._-]+$")) return 1;
            web.DownloadFile(Origen + nombre, nuevo);
            if (!string.Equals(Suma(nuevo), (string)archivo["sha256"], StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(nuevo);
                return 1;
            }
        }
        // Un .exe en marcha no se puede borrar, pero sí cambiar de nombre.
        if (File.Exists(viejo)) return 0; // aún está abierta la versión anterior: otro día
        File.Move(exe, viejo);
        try { File.Move(nuevo, exe); }
        catch { File.Move(viejo, exe); throw; }
        return 0;
    }

    static string Suma(string ruta)
    {
        using (var sha = SHA256.Create())
        using (var f = File.OpenRead(ruta))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
    }
}
