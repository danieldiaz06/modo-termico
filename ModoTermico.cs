// Cambia el modo térmico de un Lenovo LOQ/Legion (lo mismo que Fn+Q).
//   ModoTermico.exe          pasa al modo siguiente (necesita administrador)
//   ModoTermico.exe /actualizar
//       pone la última versión publicada en GitHub (lo lanza una tarea programada)
//   ModoTermico.exe /escuchar Ctrl+Alt+Q
//       se queda esperando la combinación y lanza la tarea programada, que ya tiene permisos
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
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
            if (args.Length > 0 && args[0] == "/actualizar")
            {
                // Sin red o sin Releases no se molesta con avisos: se reintenta mañana.
                try { return Actualizador.Ejecutar(); }
                catch (Exception e) { Registrar("ERROR al actualizar: " + e.Message); return 1; }
            }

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
                    Aviso.Error("No se pudo cambiar: sigue en " + Nombre(ahora));
                    return 2;
                }
            }
            Aviso.Modo(ahora);
            return 0;
        }
        catch (Exception e)
        {
            Registrar("ERROR " + e.Message);
            Aviso.Error("Error: " + e.Message);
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
                catch (Exception e) { Aviso.Error("Error: " + e.Message); }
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

// Aviso en pantalla como el de Lenovo: panel translúcido con un icono. No roba el foco ni recibe clics.
// Los iconos se dibujan aquí, en un lienzo de 160 x 160 que se escala a los ppp de la pantalla.
class Aviso : Form
{
    const string Titulo = "Aviso de ModoTermico";
    const int Entrada = 120, Espera = 1300, Salida = 250; // milisegundos

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x80000 | 0x80 | 0x20 | 0x8; // NOACTIVATE, LAYERED, TOOLWINDOW, TRANSPARENT, TOPMOST
            return p;
        }
    }

    public static void Modo(uint modo) { Mostrar(modo, null); }

    // Los errores sí llevan texto: un icono no explica qué ha fallado.
    public static void Error(string texto) { Mostrar(0, texto); }

    static void Mostrar(uint modo, string error)
    {
        // Si se pulsa varias veces seguidas, el aviso nuevo sustituye al anterior.
        IntPtr previo = FindWindow(null, Titulo);
        if (previo != IntPtr.Zero) PostMessage(previo, 0x10, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE

        float escala;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) escala = g.DpiX / 96f;

        using (var imagen = Dibujar(modo, error, escala))
        using (var f = new Aviso())
        using (var reloj = new System.Windows.Forms.Timer())
        {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            f.Text = Titulo;
            f.FormBorderStyle = FormBorderStyle.None;
            f.ShowInTaskbar = false;
            f.AutoScaleMode = AutoScaleMode.None;
            f.StartPosition = FormStartPosition.Manual;
            f.Size = imagen.Size;
            f.Location = new Point(area.Left + (area.Width - f.Width) / 2, area.Bottom - f.Height - (int)(64 * escala));

            int espera = error == null ? Espera : Espera * 3;
            bool entra = previo == IntPtr.Zero;
            f.Pintar(imagen, entra ? (byte)0 : (byte)255);
            var tiempo = Stopwatch.StartNew();
            reloj.Interval = 15;
            reloj.Tick += delegate
            {
                long t = tiempo.ElapsedMilliseconds;
                if (t >= Entrada + espera + Salida) { f.Close(); return; }
                double v = t > Entrada + espera ? 1 - (t - Entrada - espera) / (double)Salida
                         : entra && t < Entrada ? t / (double)Entrada : 1;
                f.Pintar(imagen, (byte)(255 * v));
            };
            reloj.Start();
            Application.Run(f);
        }
    }

    public static Bitmap Dibujar(uint modo, string error, float escala)
    {
        using (var fuente = new Font("Segoe UI", 15f, GraphicsUnit.Pixel))
        using (var formato = new StringFormat { Alignment = StringAlignment.Center })
        {
            float ancho = error == null ? 160 : 320, alto = 160;
            if (error != null)
                using (var medida = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(medida))
                    alto = 112 + g.MeasureString(error, fuente, (int)ancho - 40, formato).Height + 20;

            var b = new Bitmap((int)Math.Ceiling(ancho * escala), (int)Math.Ceiling(alto * escala), PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias; // ClearType no sirve sobre transparencia
                g.ScaleTransform(escala, escala);

                using (var panel = Redondeado(new RectangleF(1, 1, ancho - 2, alto - 2), 10))
                using (var fondo = new SolidBrush(Color.FromArgb(235, 32, 34, 38)))
                using (var borde = new Pen(Color.FromArgb(50, 255, 255, 255), 1))
                {
                    g.FillPath(fondo, panel);
                    g.DrawPath(borde, panel);
                }

                if (error == null) Icono(g, modo);
                else
                {
                    g.DrawString(error, fuente, Brushes.White, new RectangleF(20, 112, ancho - 40, alto - 112), formato);
                    g.TranslateTransform(ancho / 2 - 80, -20);
                    Alerta(g);
                }
            }
            return b;
        }
    }

    // El trazo es blanco, como en el original, y el detalle lleva el color del botón de encendido.
    static void Icono(Graphics g, uint modo)
    {
        Color tono = modo == 1 ? Color.FromArgb(90, 160, 255) : modo == 3 ? Color.FromArgb(255, 82, 82) : Color.White;
        using (var linea = Lapiz(Color.White, 3.2f))
        using (var detalle = Lapiz(tono, 3.6f))
        using (var relleno = new SolidBrush(tono))
        {
            if (modo == 1) Silencio(g, linea, relleno);
            else if (modo == 3) Rendimiento(g, relleno);
            else Equilibrado(g, detalle);
            g.DrawEllipse(linea, 36, 36, 88, 88);
        }
    }

    // Perfil de una cara con el dedo en los labios.
    static void Silencio(Graphics g, Pen linea, Brush relleno)
    {
        var estado = g.Save();
        using (var circulo = new GraphicsPath())
        using (var cara = new GraphicsPath())
        using (var mano = new GraphicsPath())
        {
            circulo.AddEllipse(36, 36, 88, 88);
            g.SetClip(circulo);

            cara.AddBezier(59, 36, 69, 43, 72, 50, 71, 60);      // frente
            cara.AddBezier(71, 60, 73, 67, 80, 71, 82, 77);      // nariz
            cara.AddBezier(82, 77, 82, 80, 78, 80, 76, 81);
            cara.AddBezier(76, 81, 76, 84, 79, 84, 79, 87);      // labios
            cara.AddBezier(79, 87, 78, 89, 76, 89, 76, 90);
            cara.AddBezier(76, 90, 79, 91, 79, 94, 76, 96);
            cara.AddBezier(76, 96, 77, 103, 73, 105, 67, 105);   // barbilla
            cara.AddBezier(67, 105, 60, 105, 57, 109, 54, 118);  // cuello
            g.DrawPath(linea, cara);

            mano.AddArc(87, 73, 8, 8, 180, 180);                 // dedo
            mano.AddLine(95, 77, 95, 96);
            mano.AddBezier(95, 96, 101, 93, 106, 97, 106, 102);  // nudillos
            mano.AddBezier(106, 102, 112, 103, 114, 108, 114, 126);
            mano.AddLine(114, 126, 84, 126);
            mano.AddBezier(84, 126, 86, 112, 87, 100, 87, 77);
            mano.CloseFigure();
            g.FillPath(relleno, mano);
        }
        g.Restore(estado);
    }

    // Aguja en el centro de la escala.
    static void Equilibrado(Graphics g, Pen detalle)
    {
        g.DrawArc(detalle, 48, 48, 64, 64, 160, 220);
        g.DrawEllipse(detalle, 74, 78, 12, 12);
        g.DrawLine(detalle, 80, 77, 80, 61);
    }

    // Escala que se ensancha hasta el tope, con la aguja al máximo.
    static void Rendimiento(Graphics g, Brush relleno)
    {
        using (var escala = new GraphicsPath())
        {
            const int pasos = 48;
            var fuera = new PointF[pasos + 1];
            var dentro = new PointF[pasos + 1];
            for (int i = 0; i <= pasos; i++)
            {
                double a = (175 + 205.0 * i / pasos) * Math.PI / 180;
                float grosor = 1 + 10f * i / pasos;
                fuera[i] = Polar(34, a);
                dentro[pasos - i] = Polar(34 - grosor, a);
            }
            escala.AddLines(fuera);
            escala.AddLines(dentro);
            escala.CloseFigure();
            g.FillPath(relleno, escala);
        }
        using (var aguja = Lapiz(Color.White, 3.6f))
        {
            g.DrawEllipse(aguja, 73, 73, 14, 14);
            double a = 29 * Math.PI / 180;
            g.DrawLine(aguja, Polar(8, a), Polar(31, a));
        }
    }

    static void Alerta(Graphics g)
    {
        using (var linea = Lapiz(Color.FromArgb(255, 200, 80), 4))
        {
            g.DrawPolygon(linea, new[] { new PointF(80, 50), new PointF(110, 102), new PointF(50, 102) });
            g.DrawLine(linea, 80, 68, 80, 83);
            g.DrawLine(linea, 80, 92, 80, 92.1f);
        }
    }

    static PointF Polar(double radio, double angulo)
    {
        return new PointF((float)(80 + radio * Math.Cos(angulo)), (float)(80 + radio * Math.Sin(angulo)));
    }

    static Pen Lapiz(Color color, float grosor)
    {
        return new Pen(color, grosor) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    static GraphicsPath Redondeado(RectangleF r, float radio)
    {
        float d = radio * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // Ventana con transparencia por píxel: Form.Opacity dejaría las esquinas con dientes.
    void Pintar(Bitmap imagen, byte opacidad)
    {
        IntPtr pantalla = GetDC(IntPtr.Zero), memoria = CreateCompatibleDC(pantalla);
        IntPtr mapa = imagen.GetHbitmap(Color.FromArgb(0)), anterior = SelectObject(memoria, mapa);
        try
        {
            Point destino = Location, origen = Point.Empty;
            Size tamano = imagen.Size;
            var mezcla = new BLENDFUNCTION { SourceConstantAlpha = opacidad, AlphaFormat = 1 };
            UpdateLayeredWindow(Handle, pantalla, ref destino, ref tamano, memoria, ref origen, 0, ref mezcla, 2);
        }
        finally
        {
            SelectObject(memoria, anterior);
            DeleteObject(mapa);
            DeleteDC(memoria);
            ReleaseDC(IntPtr.Zero, pantalla);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [DllImport("user32.dll")]
    static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, ref Point pDst, ref Size size, IntPtr src, ref Point pSrc, int key, ref BLENDFUNCTION blend, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string clase, string titulo);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr objeto);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr objeto);
}
