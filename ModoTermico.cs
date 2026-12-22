// Cambia el modo térmico de un Lenovo LOQ/Legion (lo mismo que Fn+Q).
//   ModoTermico.exe          pasa al modo siguiente (necesita administrador)
//   ModoTermico.exe /escuchar Ctrl+Alt+Q
//       se queda esperando la combinación y lanza la tarea programada, que ya tiene permisos
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Programa
{
    public const string Tarea = "ModoTermico";

    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static int Main(string[] args)
    {
        SetProcessDPIAware();
        try
        {
            if (args.Length > 1 && args[0] == "/escuchar") return Escuchar(args[1]);

            uint antes, ahora;
            using (var clase = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM LENOVO_GAMEZONE_DATA"))
            using (var lista = clase.Get())
            {
                ManagementObject equipo = null;
                foreach (ManagementObject o in lista) { equipo = o; break; }
                if (equipo == null) throw new Exception("Este equipo no expone el control térmico de Lenovo.");

                antes = Leer(equipo);
                uint pedido = Siguiente(antes);
                var p = equipo.GetMethodParameters("SetSmartFanMode");
                p["Data"] = pedido;
                equipo.InvokeMethod("SetSmartFanMode", p, null);
                ahora = Leer(equipo);
                Registrar(antes + " -> " + ahora + " (pedido " + pedido + ")");
                if (ahora != pedido)
                {
                    Aviso.Mostrar("No se pudo cambiar: sigue en " + Nombre(ahora), Color.Gray);
                    return 2;
                }
            }
            Aviso.Mostrar(Nombre(ahora), Tono(ahora));
            return 0;
        }
        catch (Exception e)
        {
            Registrar("ERROR " + e.Message);
            Aviso.Mostrar("Error: " + e.Message, Color.Gray);
            return 1;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);

    [DllImport("user32.dll")]
    static extern int GetMessage(out MSG m, IntPtr hWnd, uint min, uint max);

    static int Escuchar(string atajo)
    {
        bool primero;
        using (new Mutex(true, @"Local\ModoTermico", out primero))
        {
            if (!primero) return 0;
            uint mods = 0x4000, tecla = 0; // NOREPEAT: mantenerla pulsada cuenta una vez
            foreach (string parte in atajo.Split('+'))
            {
                string t = parte.Trim().ToLowerInvariant();
                if (t == "alt") mods |= 1;
                else if (t == "ctrl") mods |= 2;
                else if (t == "shift") mods |= 4;
                else if (t == "win") mods |= 8;
                else tecla = (uint)(Keys)Enum.Parse(typeof(Keys), t.Length == 1 && char.IsDigit(t[0]) ? "D" + t : t, true);
            }
            if (!RegisterHotKey(IntPtr.Zero, 1, mods, tecla))
                throw new Exception("otro programa ya usa " + atajo);

            MSG m;
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                if (m.message != 0x312) continue; // WM_HOTKEY
                try { Lanzar(); }
                catch (Exception e) { Aviso.Mostrar("Error: " + e.Message, Color.Gray); }
            }
            return 0;
        }
    }

    static void Lanzar()
    {
        string schtasks = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
        var info = new ProcessStartInfo(schtasks, "/run /tn " + Tarea);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        using (var p = Process.Start(info))
        {
            p.WaitForExit();
            if (p.ExitCode != 0) throw new Exception("no se pudo iniciar la tarea " + Tarea);
        }
    }

    static uint Leer(ManagementObject equipo)
    {
        using (var r = equipo.InvokeMethod("GetSmartFanMode", null, null))
            return Convert.ToUInt32(r["Data"]);
    }

    // Un modo desconocido (por ejemplo 255, personalizado) vuelve a equilibrado.
    static uint Siguiente(uint m) { return m == 1 ? 2u : m == 2 ? 3u : m == 3 ? 1u : 2u; }

    static string Nombre(uint m)
    {
        return m == 1 ? "Silencioso" : m == 2 ? "Equilibrado" : m == 3 ? "Rendimiento" : "Modo " + m;
    }

    // Los mismos colores que el botón de encendido.
    static Color Tono(uint m)
    {
        return m == 1 ? Color.FromArgb(70, 140, 255) : m == 3 ? Color.FromArgb(240, 70, 70) : Color.White;
    }

    // Guarda solo el último resultado, junto al ejecutable.
    static void Registrar(string texto)
    {
        try
        {
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ultimo.log"),
                DateTime.Now.ToString("s") + " " + texto);
        }
        catch { }
    }
}

// Aviso breve en pantalla que no roba el foco ni recibe clics.
class Aviso : Form
{
    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x80 | 0x20 | 0x8; // NOACTIVATE, TOOLWINDOW, TRANSPARENT, TOPMOST
            return p;
        }
    }

    public static void Mostrar(string texto, Color tono)
    {
        using (var f = new Aviso())
        using (var fuente = new Font("Segoe UI Semibold", 16f))
        using (var reloj = new System.Windows.Forms.Timer())
        {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            var t = TextRenderer.MeasureText(texto, fuente);
            f.FormBorderStyle = FormBorderStyle.None;
            f.ShowInTaskbar = false;
            f.AutoScaleMode = AutoScaleMode.None;
            f.StartPosition = FormStartPosition.Manual;
            f.BackColor = Color.FromArgb(32, 32, 32);
            f.Opacity = 0.94;
            f.Size = new Size(Math.Min(t.Width + t.Height * 2, area.Width), t.Height * 2);
            f.Location = new Point(area.Left + (area.Width - f.Width) / 2, area.Bottom - f.Height * 2);
            f.Controls.Add(new Label {
                Text = texto, Font = fuente, ForeColor = tono,
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            reloj.Interval = 1400;
            reloj.Tick += delegate { f.Close(); };
            reloj.Start();
            Application.Run(f);
        }
    }
}
