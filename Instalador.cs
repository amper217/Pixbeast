// Instalador de Pixbeast: un solo archivo (Pixbeast-Setup.exe) que trae adentro el zip del Release (recurso "paquete.zip").
// Doble clic > Instalar: copia Pixbeast a tu usuario (sin permisos de administrador), crea los accesos del menú Inicio
// y del inicio de Windows, la registra en "Agregar o quitar programas" y la abre. Si ya estaba instalada, la actualiza
// en su misma carpeta sin tocar tu partida. Con /desinstalar (el acceso de "Agregar o quitar programas") la quita.
// Se compila con empaquetar.ps1 (C# 5 + WPF, el csc de .NET Framework que ya trae Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalador de Pixbeast")]
[assembly: AssemblyProduct("Pixbeast")]
[assembly: AssemblyDescription("Instala Pixbeast, la mascota pixel para el escritorio de Windows")]

class Instalador : Window
{
    const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Pixbeast";
    static readonly Color Amarillo = Color.FromRgb(0xFF, 0xE4, 0x5C), Claro = Color.FromRgb(0xBF, 0xC8, 0xFF), Rojo = Color.FromRgb(0xFF, 0x80, 0x80);
    static readonly FontFamily Fuente = new FontFamily("Consolas");

    readonly bool desinstalar, prueba;   // prueba: sin accesos, registro ni abrir Pixbeast (para las pruebas automáticas)
    readonly string dir;
    readonly StackPanel cuerpo = new StackPanel();
    readonly TextBlock estado;
    readonly CheckBox opcion;
    readonly Button boton;
    bool terminado;

    [STAThread]
    static int Main(string[] args)
    {
        bool des = false; string probar = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].Equals("/desinstalar", StringComparison.OrdinalIgnoreCase)) des = true;
            if (args[i].Equals("/probar", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) probar = args[i + 1];
        }
        if (args.Length == 2 && args[0].Equals("/vista", StringComparison.OrdinalIgnoreCase))
        {
            // Dibuja la ventana en un PNG sin mostrarla (para la documentación).
            var v = new Instalador(false, Path.Combine(Path.GetTempPath(), "pixbeast_vista_" + Guid.NewGuid()), true);
            var c = (FrameworkElement)v.Content; v.Content = null;
            var b = new Border { Background = v.Background, Child = c };
            b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); b.Arrange(new Rect(b.DesiredSize)); b.UpdateLayout();
            var r = new RenderTargetBitmap((int)Math.Ceiling(b.ActualWidth), (int)Math.Ceiling(b.ActualHeight), 96, 96, PixelFormats.Pbgra32); r.Render(b);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(r));
            using (var fs = File.Create(args[1])) enc.Save(fs);
            return 0;
        }
        if (probar != null)
        {
            // Prueba sin ventana: instala (o desinstala, con /desinstalar) en la carpeta dada y sale con 0 si salió bien.
            var w = new Instalador(des, probar, true);
            try { if (des) w.Quitar(true); else w.Instalar(true); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
        return new Application().Run(new Instalador(des, null, false));
    }

    Instalador(bool desinstalar, string carpeta, bool prueba)
    {
        this.desinstalar = desinstalar; this.prueba = prueba;
        dir = carpeta != null ? Path.GetFullPath(carpeta) : desinstalar ? CarpetaDeEsteExe() : Destino();
        Title = desinstalar ? "Desinstalar Pixbeast" : "Instalar Pixbeast";
        ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var fondo = new LinearGradientBrush(Color.FromRgb(0x2E, 0x44, 0xB8), Color.FromRgb(0x10, 0x14, 0x48), 90);
        Background = fondo;
        cuerpo.Margin = new Thickness(28, 22, 28, 22); cuerpo.Width = 380;
        Content = cuerpo;

        var fila = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 6) };
        foreach (var n in new[] { "brasa_2_brasito", "brasa_4_aurodrake", "marea_3_coralix" })
        {
            var img = Criatura(n);
            if (img != null) fila.Children.Add(new Image { Source = img, Width = 96, Height = 96, Margin = new Thickness(6, 0, 6, 0) });
        }
        foreach (Image i in fila.Children) RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
        cuerpo.Children.Add(fila);
        cuerpo.Children.Add(Texto("PIXBEAST", 34, Amarillo, true));
        cuerpo.Children.Add(Texto("Tu mascota pixel para el escritorio", 13, Claro, false));

        bool yaEsta = File.Exists(Path.Combine(dir, "Pixbeast.exe"));
        if (desinstalar)
        {
            cuerpo.Children.Add(Espacio(16));
            cuerpo.Children.Add(Texto("Se quita del menú Inicio, del inicio de Windows y de tu computadora.", 12, Brushes.White.Color, false));
            opcion = Casilla("Borrar también mi mascota y su partida", false);
        }
        else
        {
            cuerpo.Children.Add(Espacio(16));
            cuerpo.Children.Add(Texto(yaEsta ? "Ya la tienes: se actualiza y tu mascota se conserva." : "Se instala en tu usuario. No necesita permisos de administrador.", 12, Brushes.White.Color, false));
            opcion = Casilla("Abrir sola al prender la computadora", !InicioApagado());
        }
        cuerpo.Children.Add(opcion);
        boton = new Button
        {
            Content = desinstalar ? "Desinstalar" : yaEsta ? "Actualizar" : "Instalar", FontFamily = Fuente, FontWeight = FontWeights.Bold, FontSize = 18,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x14, 0x26)), Background = new SolidColorBrush(Amarillo), BorderThickness = new Thickness(0),
            Padding = new Thickness(36, 8, 36, 8), Margin = new Thickness(0, 16, 0, 8), HorizontalAlignment = HorizontalAlignment.Center, Cursor = Cursors.Hand, IsDefault = true
        };
        boton.Click += (s, e) => { if (terminado) Close(); else Empezar(); };
        cuerpo.Children.Add(boton);
        estado = Texto("", 12, Claro, false);
        cuerpo.Children.Add(estado);
        if (desinstalar && Path.GetFileName(dir) == "" ) { estado.Text = "No encontré la carpeta de Pixbeast."; boton.IsEnabled = false; }
        if (EsCodigoFuente(dir)) { estado.Text = "Esta carpeta tiene el código de Pixbeast: aquí se usan los scripts, no el instalador."; boton.IsEnabled = !desinstalar; }
    }

    // ---------------------------------------------------------------- interfaz
    static TextBlock Texto(string t, double tam, Color c, bool negrita)
    {
        return new TextBlock { Text = t, FontFamily = Fuente, FontSize = tam, Foreground = new SolidColorBrush(c), FontWeight = negrita ? FontWeights.Bold : FontWeights.Normal,
            TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    }
    static FrameworkElement Espacio(double alto) { return new Border { Height = alto }; }
    static CheckBox Casilla(string t, bool marcada)
    {
        return new CheckBox { Content = new TextBlock { Text = t, FontFamily = Fuente, FontSize = 13, Foreground = Brushes.White }, IsChecked = marcada,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0), Cursor = Cursors.Hand };
    }

    // Primer cuadro de la criatura (hoja HD del paquete), para el encabezado.
    static BitmapSource Criatura(string id)
    {
        try
        {
            using (var zip = Paquete())
            {
                if (zip == null) return null;
                var e = zip.GetEntry("Pixbeast/sprites_hd/" + id + ".png") ?? zip.GetEntry("Pixbeast/sprites/" + id + ".png");
                if (e == null) return null;
                var ms = new MemoryStream();
                using (var s = e.Open()) s.CopyTo(ms);
                ms.Position = 0;
                var bi = new BitmapImage(); bi.BeginInit(); bi.StreamSource = ms; bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit();
                int lado = bi.PixelHeight >= 128 ? 64 : 32;
                var c = new CroppedBitmap(bi, new Int32Rect(0, 0, lado, lado)); c.Freeze();
                return c;
            }
        }
        catch { return null; }
    }

    static ZipArchive Paquete()
    {
        var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("paquete.zip");
        return s == null ? null : new ZipArchive(s, ZipArchiveMode.Read);
    }

    void Mostrar(string t, Color c) { if (prueba) return; Dispatcher.Invoke((Action)(() => { estado.Text = t; estado.Foreground = new SolidColorBrush(c); })); }

    void Empezar()
    {
        boton.IsEnabled = false; opcion.IsEnabled = false;
        bool marcada = opcion.IsChecked == true;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string error = null;
            try { if (desinstalar) Quitar(marcada); else Instalar(marcada); }
            catch (Exception ex) { error = ex.Message; }
            Dispatcher.Invoke((Action)(() =>
            {
                boton.IsEnabled = true;
                if (error != null) { estado.Text = "No se pudo: " + error; estado.Foreground = new SolidColorBrush(Rojo); opcion.IsEnabled = true; return; }
                terminado = true; boton.Content = "Cerrar";
                estado.Text = desinstalar ? "Listo. Pixbeast se desinstaló." : "¡Listo! Tu mascota ya está en tu escritorio.\nSi la ocultas, búscala como Pixbeast en el menú Inicio.";
                estado.Foreground = new SolidColorBrush(Amarillo);
                if (desinstalar) BorrarmeAlCerrar();
            }));
        });
    }

    // ---------------------------------------------------------------- dónde
    static string CarpetaDeEsteExe() { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
    static bool EsCodigoFuente(string d) { return File.Exists(Path.Combine(d, "Mascota.cs")); }
    static string Local { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pixbeast"); } }

    // Si ya está instalada (registro, o el acceso del menú Inicio de una instalación anterior), ahí mismo:
    // así la partida se conserva. Si no, en la carpeta de programas de tu usuario.
    static string Destino()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Clave))
            {
                var d = k == null ? null : k.GetValue("InstallLocation") as string;
                if (!string.IsNullOrEmpty(d) && Directory.Exists(d) && !EsCodigoFuente(d)) return d;
            }
        }
        catch { }
        var t = DestinoDe(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Pixbeast.lnk"));
        if (t != null && File.Exists(t) && !EsCodigoFuente(Path.GetDirectoryName(t))) return Path.GetDirectoryName(t);
        return Local;
    }

    // ---------------------------------------------------------------- accesos (.lnk)
    static object Shell() { return Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); }
    static object Acceso(string ruta) { var sh = Shell(); return sh.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { ruta }); }
    static string DestinoDe(string lnk)
    {
        if (!File.Exists(lnk)) return null;
        string tmp = null;
        try
        {
            if (!lnk.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { tmp = Path.Combine(Path.GetTempPath(), "pixbeast_" + Guid.NewGuid() + ".lnk"); File.Copy(lnk, tmp); lnk = tmp; }
            var a = Acceso(lnk);
            return a.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, a, null) as string;
        }
        catch { return null; }
        finally { if (tmp != null) try { File.Delete(tmp); } catch { } }
    }
    static void CrearAcceso(string ruta, string exe, string carpeta)
    {
        var a = Acceso(ruta); var t = a.GetType();
        t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, a, new object[] { exe });
        t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, a, new object[] { carpeta });
        t.InvokeMember("Description", BindingFlags.SetProperty, null, a, new object[] { "Abre Pixbeast, o la hace aparecer si está oculta" });
        t.InvokeMember("Save", BindingFlags.InvokeMethod, null, a, null);
    }
    // ¿Es un acceso de ESTA instalación (o de una carpeta que ya no existe)?
    bool EsMio(string lnk)
    {
        var t = DestinoDe(lnk);
        if (t == null) return true;
        var d = Path.GetDirectoryName(t);
        return string.Equals(Path.GetFullPath(d).TrimEnd('\\'), Path.GetFullPath(dir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || !Directory.Exists(d);
    }
    static string Inicio { get { return Environment.GetFolderPath(Environment.SpecialFolder.Startup); } }
    static string Programas { get { return Environment.GetFolderPath(Environment.SpecialFolder.Programs); } }
    bool InicioApagado() { return File.Exists(Path.Combine(Inicio, "Pixbeast.lnk.desactivado")) && !File.Exists(Path.Combine(Inicio, "Pixbeast.lnk")); }

    // ---------------------------------------------------------------- cerrar la que está abierta
    // Primero le pide cerrarse (guarda la partida); si no responde en 15 s, la cierra a la fuerza.
    void CerrarPixbeast()
    {
        var mias = new List<Process>();
        foreach (var n in new[] { "Pixbeast", "Pixbeast_nueva", "DeskPet", "Mascota" })
            foreach (var p in Process.GetProcessesByName(n))
            {
                string ruta = null;
                try { ruta = p.MainModule.FileName; } catch { }
                if (ruta != null && string.Equals(Path.GetDirectoryName(ruta).TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) mias.Add(p);
            }
        if (mias.Count == 0) return;
        Mostrar("Cerrando tu Pixbeast (guarda la partida)...", Claro);
        try { using (var e = EventWaitHandle.OpenExisting(@"Local\MascotaPixelCerrar")) e.Set(); } catch { }
        foreach (var p in mias)
        {
            if (p.WaitForExit(15000)) continue;
            try { p.Kill(); p.WaitForExit(5000); } catch { }
        }
    }

    // ---------------------------------------------------------------- instalar
    void Instalar(bool conInicio)
    {
        if (EsCodigoFuente(dir)) throw new Exception("esta carpeta tiene el código de Pixbeast");
        using (var zip = Paquete())
        {
            if (zip == null) throw new Exception("el instalador está incompleto (no trae el paquete)");
            Directory.CreateDirectory(dir);
            CerrarPixbeast();
            Mostrar("Copiando archivos...", Claro);
            string raiz = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
            string exe = Path.Combine(dir, "Pixbeast.exe"), ant = Path.Combine(dir, "Pixbeast_anterior.exe");
            foreach (var e in zip.Entries)
            {
                if (!e.FullName.StartsWith("Pixbeast/", StringComparison.Ordinal) || e.FullName.EndsWith("/")) continue;
                string rel = e.FullName.Substring("Pixbeast/".Length).Replace('/', '\\');
                if (rel.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase)) continue;   // los scripts son para instalar a mano
                string dest = Path.GetFullPath(Path.Combine(dir, rel));
                if (!dest.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) continue;
                if (rel.Equals("Pixbeast.exe", StringComparison.OrdinalIgnoreCase) && File.Exists(exe))
                {
                    if (File.Exists(ant)) File.Delete(ant);
                    File.Move(exe, ant);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                e.ExtractToFile(dest, true);
            }
            if (!File.Exists(exe)) { if (File.Exists(ant)) File.Move(ant, exe); throw new Exception("no se pudo copiar Pixbeast.exe"); }
        }
        // El instalador se queda como desinstalador (lo usa "Agregar o quitar programas").
        string yo = Assembly.GetExecutingAssembly().Location, des = Path.Combine(dir, "desinstalar.exe");
        if (!string.Equals(Path.GetFullPath(yo), Path.GetFullPath(des), StringComparison.OrdinalIgnoreCase)) File.Copy(yo, des, true);

        if (prueba) return;
        Mostrar("Creando accesos...", Claro);
        string pix = Path.Combine(dir, "Pixbeast.exe");
        foreach (var carpeta in new[] { Programas, Inicio })
            foreach (var viejo in new[] { "Mascota.lnk", "DeskPet.lnk", "DeskPet.lnk.desactivado", "Pixbeast.lnk", "Pixbeast.lnk.desactivado" })
            {
                var r = Path.Combine(carpeta, viejo);
                if (File.Exists(r) && EsMio(r)) File.Delete(r);
            }
        CrearAcceso(Path.Combine(Programas, "Pixbeast.lnk"), pix, dir);
        string auto = Path.Combine(Inicio, "Pixbeast.lnk");
        CrearAcceso(auto, pix, dir);
        if (!conInicio) File.Move(auto, auto + ".desactivado");   // así se puede encender después desde Ajustes

        long bytes = 0;
        foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) bytes += new FileInfo(f).Length;
        using (var k = Registry.CurrentUser.CreateSubKey(Clave))
        {
            k.SetValue("DisplayName", "Pixbeast");
            k.SetValue("DisplayVersion", FileVersionInfo.GetVersionInfo(pix).FileVersion ?? "");
            k.SetValue("Publisher", "amper217");
            k.SetValue("DisplayIcon", pix);
            k.SetValue("InstallLocation", dir);
            k.SetValue("UninstallString", "\"" + des + "\" /desinstalar");
            k.SetValue("URLInfoAbout", "https://github.com/amper217/Pixbeast");
            k.SetValue("EstimatedSize", (int)(bytes / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        Process.Start(new ProcessStartInfo(pix) { WorkingDirectory = dir });
    }

    // ---------------------------------------------------------------- desinstalar
    // Solo borra lo que instaló. La partida se queda, salvo que marques la casilla.
    void Quitar(bool partida)
    {
        if (EsCodigoFuente(dir)) throw new Exception("esta carpeta tiene el código de Pixbeast: no la toco");
        CerrarPixbeast();
        if (!prueba)
        {
            foreach (var carpeta in new[] { Programas, Inicio })
                foreach (var n in new[] { "Pixbeast.lnk", "Pixbeast.lnk.desactivado" })
                {
                    var r = Path.Combine(carpeta, n);
                    if (File.Exists(r) && EsMio(r)) File.Delete(r);
                }
            try { Registry.CurrentUser.DeleteSubKey(Clave, false); } catch { }
        }
        var archivos = new List<string> { "Pixbeast.exe", "Pixbeast_anterior.exe", "Pixbeast_nueva.exe", "mascota.ico", "LICENSE", "LICENSE-ARTE.md", "LEEME.txt",
            "instalar_mascota.ps1", "desinstalar_mascota.ps1", "log.txt" };
        var carpetas = new List<string> { "sprites", "sprites_hd" };
        if (partida)
        {
            archivos.AddRange(new[] { "mascota.txt", "mascota.txt.bak", "mascota.txt.bak2", "ajustes.txt" });
            carpetas.Add("reserva");
            foreach (var f in Directory.GetFiles(dir, "*.dañado")) archivos.Add(Path.GetFileName(f));
        }
        foreach (var f in archivos) { var r = Path.Combine(dir, f); if (File.Exists(r)) File.Delete(r); }
        foreach (var c in carpetas) { var r = Path.Combine(dir, c); if (Directory.Exists(r)) Directory.Delete(r, true); }
    }

    // El desinstalador no se puede borrar a sí mismo mientras corre: lo borra un momento después de cerrarse,
    // y con él la carpeta si quedó vacía.
    void BorrarmeAlCerrar()
    {
        string yo = Assembly.GetExecutingAssembly().Location;
        if (!string.Equals(Path.GetFileName(yo), "desinstalar.exe", StringComparison.OrdinalIgnoreCase)) return;
        Closed += (s, e) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & del /f /q \"" + yo + "\" & rmdir \"" + dir + "\"")
                    { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            }
            catch { }
        };
    }
}
