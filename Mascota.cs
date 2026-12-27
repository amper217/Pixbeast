// Mascota: criatura pixel art de 16 bits que vive sobre el muelle.
// Nace de un huevo (4 líneas al azar), evoluciona según cómo la cuides y pelea batallas por turnos.
// Sprites en sprites\ (los genera preparar_arte.py a partir de arte\). Estado en mascota.txt.
// "Mascota.exe --vista" dibuja vista_menu.png y vista_batalla.png para revisar sin abrir nada.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Reflection;
using System.Net;
using System.Text;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

[assembly: AssemblyTitle("Pixbeast")]
[assembly: AssemblyProduct("Pixbeast")]
[assembly: AssemblyDescription("Pixbeast: mascota pixel de 16 bits que vive sobre el muelle")]
[assembly: AssemblyVersion("4.22.1.0")]
[assembly: AssemblyFileVersion("4.22.1.0")]

// ======================================================================= ARTE
static class Arte
{
    public static readonly Color K = Color.FromRgb(0x1B, 0x14, 0x26);
    public static double Dpi = 1;                 // píxeles físicos por DIP
    public static double Px(double fisicos) { return fisicos / Dpi; }

    // Cada hoja y cada recorte guardado anota cuándo se pidió por última vez (Environment.TickCount: no crea basura),
    // para que Soltar() pueda tirar lo que lleva rato sin usarse.
    sealed class Pieza { public readonly BitmapSource B; public int Uso; public Pieza(BitmapSource b) { B = b; Uso = Environment.TickCount; } }
    static readonly Dictionary<string, Pieza> hojas = new Dictionary<string, Pieza>();
    // Recortes por hoja, con la clave en un número (x, y, ancho, alto, variante): buscarlos no crea basura.
    static readonly Dictionary<string, Dictionary<long, Pieza>> recortes = new Dictionary<string, Dictionary<long, Pieza>>();

    public static BitmapSource Hoja(string nombre) { return Hoja(nombre, false); }
    static BitmapSource Hoja(string nombre, bool hd)
    {
        BitmapSource b;
        Pieza guardada;
        var cache = hd ? hojasHd : hojas;
        if (cache.TryGetValue(nombre, out guardada)) { guardada.Uso = Environment.TickCount; return guardada.B; }
        // Hojas de los minijuegos: si Codex todavía no las hizo, el juego dibuja las suyas (mismo acomodo).
        Func<BitmapSource> generar;
        if (!hd && Generadas.TryGetValue(nombre, out generar) && !Tiene(nombre))
        {
            b = generar(); b.Freeze(); cache[nombre] = new Pieza(b);
            return b;
        }
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.UriSource = new Uri(Path.Combine(Mascota.Dir, hd ? "sprites_hd" : "sprites", nombre + ".png"));
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bi.EndInit();
            var c = new FormatConvertedBitmap(bi, PixelFormats.Bgra32, null, 0);
            var px = new int[c.PixelWidth * c.PixelHeight];
            c.CopyPixels(px, c.PixelWidth * 4, 0);
            b = BitmapSource.Create(c.PixelWidth, c.PixelHeight, 96, 96, PixelFormats.Bgra32, null, px, c.PixelWidth * 4);
        }
        catch { b = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new int[1], 4); }
        b.Freeze();
        cache[nombre] = new Pieza(b);
        return b;
    }

    // Suelta las hojas y los recortes que nadie ha pedido en los últimos 'segundos'; si se vuelven a pedir, se
    // recortan otra vez (un par de milisegundos). Hace falta en las peleas largas: en HD cada pose nueva guarda su
    // cuadro (64 KB) y su hoja entera, y una pelea de dos minutos juntaba unos 20 MB de imágenes.
    // Devuelve cuántas soltó.
    public static int Soltar(int segundos)
    {
        int ahora = Environment.TickCount, limite = segundos * 1000;
        int n = SoltarDe(hojas, ahora, limite) + SoltarDe(hojasHd, ahora, limite);
        List<string> vacias = null;
        foreach (var e in recortes)
        {
            n += SoltarDe(e.Value, ahora, limite);
            if (e.Value.Count == 0) { if (vacias == null) vacias = new List<string>(); vacias.Add(e.Key); }
        }
        if (vacias != null) foreach (var k in vacias) recortes.Remove(k);
        return n;
    }
    static int SoltarDe<T>(Dictionary<T, Pieza> d, int ahora, int limite)
    {
        List<T> viejas = null;
        foreach (var e in d) if (unchecked(ahora - e.Value.Uso) > limite) { if (viejas == null) viejas = new List<T>(); viejas.Add(e.Key); }
        if (viejas == null) return 0;
        foreach (var k in viejas) d.Remove(k);
        return viejas.Count;
    }

    // Estilo de dibujo: suave (por defecto) redondea las escaleras de píxeles (Scale2x dos veces = x4) y suaviza la orilla.
    // Los cuadros suaves miden 4 veces más en píxeles, pero lo mismo en DIP (96 x 4 ppp): quien los muestra no cambia.
    public static bool Suave = true;
    // HD: las criaturas salen de sprites_hd\ (64x64 por cuadro, sacadas de los originales de Codex), redondeadas a 128x128.
    public static bool Hd = true;
    static readonly Dictionary<string, Pieza> hojasHd = new Dictionary<string, Pieza>();
    static readonly Dictionary<string, bool> existeHd = new Dictionary<string, bool>();
    static bool TieneHd(string nombre)
    {
        bool b;
        if (!existeHd.TryGetValue(nombre, out b)) existeHd[nombre] = b = File.Exists(Path.Combine(Mascota.Dir, "sprites_hd", nombre + ".png"));
        return b;
    }
    public const int Crudo = 16;          // bandera de variante: el cuadro sin suavizar (para leer sus píxeles)
    public static BitmapScalingMode Escalado { get { return Suave ? BitmapScalingMode.HighQuality : BitmapScalingMode.NearestNeighbor; } }
    public static void Escalar(UIElement e) { RenderOptions.SetBitmapScalingMode(e, Escalado); }
    public static void CambiarEstilo(string estilo) { Hd = estilo == "hd"; Suave = estilo != "pixel"; recortes.Clear(); hojasHd.Clear(); Carrera.OlvidarContornos(); }

    static int[] Scale2x(int[] s, int w, int h)
    {
        var o = new int[w * h * 4]; int W = w * 2;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int P = s[y * w + x];
                int A = y > 0 ? s[(y - 1) * w + x] : P, D = y < h - 1 ? s[(y + 1) * w + x] : P;
                int C = x > 0 ? s[y * w + x - 1] : P, B = x < w - 1 ? s[y * w + x + 1] : P;
                int e0 = P, e1 = P, e2 = P, e3 = P;
                if (C == A && C != D && A != B) e0 = A;
                if (A == B && A != C && B != D) e1 = B;
                if (D == C && D != B && C != A) e2 = C;
                if (B == D && B != A && D != C) e3 = D;
                o[2 * y * W + 2 * x] = e0; o[2 * y * W + 2 * x + 1] = e1; o[(2 * y + 1) * W + 2 * x] = e2; o[(2 * y + 1) * W + 2 * x + 1] = e3;
            }
        return o;
    }

    // x4 redondeado y orilla suave: el alfa se promedia con sus vecinos (1-2-1) y lo transparente toma el color del vecino opaco.
    static int[] Suavizar(int[] px, int w, int h) { return Suavizar(px, w, h, 2); }
    static int[] Suavizar(int[] px, int w, int h, int pasos)
    {
        var s = px; int W = w, H = h;
        for (int i = 0; i < pasos; i++) { s = Scale2x(s, W, H); W *= 2; H *= 2; }
        var o = new int[W * H];
        int[] k = { 1, 2, 1 };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int suma = 0, col = s[y * W + x], peso = 0;
                bool opaco = ((col >> 24) & 0xFF) != 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy, q = 0;
                        if (xx >= 0 && yy >= 0 && xx < W && yy < H) q = s[yy * W + xx];
                        int wgt = k[dx + 1] * k[dy + 1];
                        if (((q >> 24) & 0xFF) != 0) { suma += wgt; if (!opaco && wgt > peso) { peso = wgt; col = q; } }
                    }
                int a = suma * 255 / 16;
                if (opaco) a = Math.Max(a, 150);   // lo de adentro no se transparenta de más
                o[y * W + x] = a == 0 ? 0 : (a << 24) | (col & 0xFFFFFF);
            }
        return o;
    }

    // variante: 0 normal, 2 enfermo (verdoso), 3 silueta blanca (evolución); + Crudo = sin suavizar
    public static BitmapSource Recorte(string hoja, int x, int y, int w, int h, int variante)
    {
        bool crudo = !Suave || (variante & Crudo) != 0;
        variante &= ~Crudo;
        long clave = (long)(uint)x | ((long)(uint)y << 16) | ((long)(uint)w << 32) | ((long)(uint)h << 42) | ((long)(uint)variante << 52) | (crudo ? 1L << 60 : 0);
        Dictionary<long, Pieza> deHoja;
        if (!recortes.TryGetValue(hoja, out deHoja)) recortes[hoja] = deHoja = new Dictionary<long, Pieza>();
        BitmapSource b;
        Pieza guardado;
        if (deHoja.TryGetValue(clave, out guardado)) { guardado.Uso = Environment.TickCount; return guardado.B; }
        // En estilo HD las criaturas salen de sprites_hd (el doble de detalle): se recorta el doble y se redondea una vez.
        int k = !crudo && Hd && TieneHd(hoja) ? 2 : 1;
        var src = Hoja(hoja, k == 2);
        int x2 = x * k, y2 = y * k, w2 = w * k, h2 = h * k;
        var px = new int[w2 * h2];
        if (x2 + w2 <= src.PixelWidth && y2 + h2 <= src.PixelHeight) src.CopyPixels(new Int32Rect(x2, y2, w2, h2), px, w2 * 4, 0);
        if (variante != 0)
            for (int i = 0; i < px.Length; i++)
            {
                int p = px[i];
                if (((p >> 24) & 0xFF) == 0) continue;
                int r = (p >> 16) & 0xFF, g = (p >> 8) & 0xFF, bl = p & 0xFF;
                if (variante == 3) { r = 255; g = 255; bl = 255; }
                else if (variante == 4) { r = 0x2A; g = 0x2E; bl = 0x48; }   // silueta oscura (no descubierta)
                else if (variante == 2) { r = (int)(r * 0.55 + 0x7C * 0.45); g = (int)(g * 0.55 + 0xC4 * 0.45); bl = (int)(bl * 0.55 + 0x5A * 0.45); }
                px[i] = (255 << 24) | (r << 16) | (g << 8) | bl;
            }
        if (crudo) b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        else b = BitmapSource.Create(w * 4, h * 4, 384, 384, PixelFormats.Bgra32, null, Suavizar(px, w2, h2, k == 2 ? 1 : 2), w * 16);
        b.Freeze();
        deHoja[clave] = new Pieza(b);
        return b;
    }

    // Hojas que el juego sabe dibujar solo (ver ArteJuegos): nombre -> cómo dibujarla.
    public static readonly Dictionary<string, Func<BitmapSource>> Generadas = new Dictionary<string, Func<BitmapSource>>
    {
        { "resortera", ArteJuegos.Resortera }, { "resortera2", ArteJuegos.Resortera2 }, { "vuelo", ArteJuegos.Vuelo }
    };

    // Píxeles armados por el juego (un bloque, una columna): se dibujan con el estilo actual, igual que un recorte.
    public static BitmapSource DeCrudo(int[] px, int w, int h)
    {
        BitmapSource b = Suave ? BitmapSource.Create(w * 4, h * 4, 384, 384, PixelFormats.Bgra32, null, Suavizar(px, w, h, 2), w * 16)
                               : BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        b.Freeze();
        return b;
    }

    // Los píxeles de un pedazo de hoja, sin suavizar (para armar bloques y columnas).
    public static int[] Pixeles(string hoja, int x, int y, int w, int h)
    {
        var b = Recorte(hoja, x, y, w, h, Crudo);
        var px = new int[w * h];
        b.CopyPixels(px, w * 4, 0);
        return px;
    }

    public static BitmapSource Cuadro(string especie, int cuadro, int variante) { return Recorte(especie, cuadro * 32, 0, 32, 32, variante); }
    public static BitmapSource Icono(int i) { return Recorte("iconos", (i % 8) * 16, (i / 8) * 16, 16, 16, 0); }
    public static BitmapSource Efecto(string linea, int fila, int cuadro) { return Recorte("efectos_" + linea, cuadro * 32, fila * 32, 32, 32, 0); }
    // Objetos de objetos.png (16x16, 8 por fila): pelota, plato, mariposa, luciérnaga, notas, polvo...
    // 0-31 = objetos.png, 32-63 = objetos2.png
    public static string HojaObjeto(int i) { return i < 32 ? "objetos" : "objetos2"; }
    public static BitmapSource Objeto(int i) { int j = i % 32; return Recorte(HojaObjeto(i), (j % 8) * 16, (j / 8) * 16, 16, 16, 0); }
    public const int OBurbuja = 32, OBurbujaGrande = 33, OEscoba = 35, OLimpio = 39, OPastilla = 40, OCruz = 44, OCorazonMas = 45,
        OTermometro = 43, ORemolinoEnfermo = 47, OLuna = 50, OSol = 51, OReloj = 53, OTrofeo = 58, OMedalla = 59,
        OConfeti = 60, OFlechaNivel = 62, OOrbe = 63;
    public const int OPelota = 0, OPelotaPlana = 2, OPlato = 4, OPlatoVacio = 5, OManzana = 6, OGalleta = 7,
        OMariposa = 8, OLuciernaga = 10, ONota = 16, ONotas = 17, OCorazon = 18, OEnojo = 20, OSudor = 21,
        OPolvo = 24, OPolvoGrande = 25, OBrillo = 26, OZz = 28, OEstrellita = 29;

    // ¿Hay hoja para esto? Las de reposo y acciones pueden faltar: entonces usa los cuadros de siempre.
    static readonly Dictionary<string, bool> existe = new Dictionary<string, bool>();
    public static bool Tiene(string nombre)
    {
        bool b;
        if (!existe.TryGetValue(nombre, out b)) existe[nombre] = b = File.Exists(Path.Combine(Mascota.Dir, "sprites", nombre + ".png"));
        return b;
    }

    // Suelta todo lo que no sea de lo que se está usando (la memoria queda en lo mínimo).
    // Conservar "brasa_2_brasito" también conserva brasa_2_brasito_reposo y _acciones.
    public static void Olvidar(params string[] conservar)
    {
        Func<string, bool> sirve = k => { foreach (var c in conservar) if (k == c || k.StartsWith(c + "_")) return true; return k == "iconos" || k.StartsWith("objetos"); };
        foreach (var k in new List<string>(hojas.Keys)) if (!sirve(k)) hojas.Remove(k);
        foreach (var k in new List<string>(hojasHd.Keys)) if (!sirve(k)) hojasHd.Remove(k);
        foreach (var k in new List<string>(recortes.Keys)) if (!sirve(k)) recortes.Remove(k);
        Carrera.OlvidarContornos();
    }

    // Imagen con escala entera en píxeles físicos (nítida a cualquier escala de Windows).
    public static Image Imagen(BitmapSource bmp, int fisicosPorPixel)
    {
        var i = new Image { Source = bmp, Width = Px(Math.Round(bmp.Width) * fisicosPorPixel), Height = Px(Math.Round(bmp.Height) * fisicosPorPixel), Stretch = Stretch.Fill };
        Escalar(i);
        return i;
    }

    // Íconos de iconos.png
    public const int ICarne = 0, IGolosina = 1, IPelota = 2, IEspada = 3, IEscoba = 4, IMedicina = 5, ILuna = 6, ISol = 7,
        ICorazon = 8, ICorazonVacio = 9, IRayo = 10, IEstrella = 11, ICaca = 12, IEnfermo = 13, IZz = 14, IAlerta = 15,
        ITrofeo = 16, IBascula = 17, IReloj = 18, ITriste = 19, IFeliz = 20, IEnojado = 21, INota = 22, IBrillo = 23;
    public static int Insignia(string linea) { return linea == "brasa" ? 24 : linea == "marea" ? 25 : linea == "bosque" ? 26 : 27; }

    // ---------------------------------------------------------------- texto y cajas 16-bit
    public static readonly FontFamily Fuente = new FontFamily("Consolas");

    public static TextBlock Texto(string t, double tam, Color col)
    {
        var tb = new TextBlock { Text = t, FontFamily = Fuente, FontSize = tam, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(col) };
        TextOptions.SetTextRenderingMode(tb, TextRenderingMode.Aliased);
        TextOptions.SetTextFormattingMode(tb, TextFormattingMode.Display);
        return tb;
    }

    public static Color Hex(string h)
    {
        return Color.FromRgb(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16));
    }

    // Ventana de diálogo de consola de 16 bits: borde oscuro, marco blanco, fondo azul degradado.
    public static Border Caja(UIElement contenido)
    {
        var interior = new Border { Background = new LinearGradientBrush(Hex("2E44B8"), Hex("101848"), 90), Padding = new Thickness(12, 10, 12, 10), Child = contenido, CornerRadius = new CornerRadius(2) };
        var marco = new Border { BorderBrush = new SolidColorBrush(Hex("E8ECFF")), BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(5), Child = interior };
        return new Border { BorderBrush = new SolidColorBrush(K), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(7), Background = new SolidColorBrush(K), Child = marco };
    }

    public static UIElement Corazones(double valor)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        int llenos = (int)Math.Round(Math.Max(0, Math.Min(100, valor)) / 20.0);
        for (int i = 0; i < 5; i++)
        {
            var img = Imagen(Icono(i < llenos ? ICorazon : ICorazonVacio), 1);
            img.Margin = new Thickness(0, 0, 2, 0);
            sp.Children.Add(img);
        }
        return sp;
    }

    public static Border Barra(double frac, double ancho, Color col)
    {
        frac = Math.Max(0, Math.Min(1, frac));
        var lleno = new Border { Width = Math.Max(0, (ancho - 4) * frac), HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(col) };
        return new Border { Width = ancho, Height = 10, Background = new SolidColorBrush(Hex("2A2238")), BorderBrush = new SolidColorBrush(K), BorderThickness = new Thickness(2), Child = lleno };
    }
}

// ======================================================================= ESPECIES
class Especie
{
    public string Id, Nombre, Linea, Rama;   // Rama: "", "bueno", "malo"
    public int Etapa;                         // 0 huevo, 1 bebé, 2 niño, 3 adulto, 4 perfecto, 5 definitivo

    public static readonly Dictionary<string, Especie> Todas = new Dictionary<string, Especie>();
    public static readonly List<Especie> Orden = new List<Especie>();   // por línea: huevo, bebé, niño, adultos, perfectos, definitivo
    public static readonly string[] Lineas = { "brasa", "marea", "bosque", "tormenta" };
    public static readonly string[] Etapas = { "Huevo", "Bebé", "Niño", "Adulto", "Perfecto", "Definitivo" };

    static void Agregar(string linea, params string[] e)
    {
        // orden: huevo, bebé, niño, adulto bueno, adulto malo, perfecto bueno, perfecto malo, definitivo
        int[] etapa = { 0, 1, 2, 3, 3, 4, 4, 5 };
        string[] rama = { "", "", "", "bueno", "malo", "bueno", "malo", "bueno" };
        for (int i = 0; i < 8; i++)
        {
            var p = e[i].Split('|');
            Todas[p[0]] = new Especie { Id = p[0], Nombre = p[1], Linea = linea, Etapa = etapa[i], Rama = rama[i] };
            Orden.Add(Todas[p[0]]);
        }
    }

    static Especie()
    {
        Agregar("brasa", "brasa_0_huevo|Huevo Brasa", "brasa_1_pixi|Pixi", "brasa_2_brasito|Brasito", "brasa_3_dracoryx|Dracoryx", "brasa_3_grumbo|Grumbo",
              "brasa_4_aurodrake|Aurodrake", "brasa_4_espectro|Espectro", "brasa_5_solarion|Solarion");
        Agregar("marea", "marea_0_huevo|Huevo Marea", "marea_1_gotin|Gotín", "marea_2_aletin|Aletín", "marea_3_coralix|Corálix", "marea_3_lodazal|Lodazal",
              "marea_4_abisaurio|Abisaurio", "marea_4_neblina|Neblina", "marea_5_marenova|Marenova");
        Agregar("bosque", "bosque_0_huevo|Huevo Bosque", "bosque_1_brotin|Brotín", "bosque_2_hojito|Hojito", "bosque_3_silvacorn|Silvacorn", "bosque_3_espinoso|Espinoso",
              "bosque_4_arboreo|Arbóreo", "bosque_4_marchito|Marchito", "bosque_5_gaialith|Gaialith");
        Agregar("tormenta", "tormenta_0_huevo|Huevo Tormenta", "tormenta_1_chispi|Chispi", "tormenta_2_voltin|Voltín", "tormenta_3_truenox|Truenox", "tormenta_3_estatico|Estático",
              "tormenta_4_tempestad|Tempestad", "tormenta_4_vacio|Vacío", "tormenta_5_zenitron|Zenitron");
    }

    public static Especie Buscar(string linea, int etapa, string rama)
    {
        foreach (var e in Todas.Values)
            if (e.Linea == linea && e.Etapa == etapa && (rama == null || e.Rama == rama || e.Rama == "")) return e;
        return null;
    }

    // Ataques por línea: fila 0..3 de efectos_<linea>.png
    static readonly Dictionary<string, string[]> ataques = new Dictionary<string, string[]> {
        { "brasa", new[] { "Ascua", "Aliento ígneo", "Rayo solar", "Tajo de luz" } },
        { "marea", new[] { "Chorro", "Remolino", "Bomba de lodo", "Maremoto" } },
        { "bosque", new[] { "Espora", "Hojas filo", "Látigo espina", "Raíz furiosa" } },
        { "tormenta", new[] { "Chispazo", "Anillo eléctrico", "Relámpago", "Agujero negro" } } };

    public int FilaEspecial { get { return Etapa <= 2 ? 1 : Etapa == 3 ? (Rama == "malo" ? 2 : 1) : Etapa == 4 ? 2 : 3; } }
    public string Ataque(int fila) { return ataques[Linea][fila]; }
    public static string NombreAtaque(string linea, int fila) { return ataques[linea][fila]; }
    public static readonly Dictionary<string, string> Elemento = new Dictionary<string, string> {
        { "brasa", "Fuego" }, { "marea", "Agua" }, { "bosque", "Planta" }, { "tormenta", "Tormenta" } };

    // La primera forma (en orden de etapa) que desbloquea ese ataque.
    public static Especie QuienDesbloquea(string linea, int fila)
    {
        Especie mejor = null;
        foreach (var e in Todas.Values)
            if (e.Linea == linea && e.Etapa >= 1 && (fila == 0 || e.FilaEspecial == fila) && (mejor == null || e.Etapa < mejor.Etapa)) mejor = e;
        return mejor;
    }

    // brasa > bosque > tormenta > marea > brasa
    public static bool Ventaja(string a, string b)
    {
        return (a == "brasa" && b == "bosque") || (a == "bosque" && b == "tormenta") || (a == "tormenta" && b == "marea") || (a == "marea" && b == "brasa");
    }

    public static Especie Rival(Especie yo, Random rnd)
    {
        var lista = new List<Especie>();
        int min = Math.Max(1, yo.Etapa - 1), max = Math.Max(1, yo.Etapa);
        foreach (var e in Todas.Values) if (e.Etapa >= min && e.Etapa <= max && e.Id != yo.Id) lista.Add(e);
        return lista[rnd.Next(lista.Count)];
    }
}

// ======================================================================= MOVIMIENTOS
// Un ataque = línea (elemento) + fila de su hoja de efectos. Más fuerte, más caro y menos preciso.
class Movimiento
{
    public string Linea; public int Fila;
    static readonly double[] poder = { 1.0, 1.4, 1.8, 2.3 }, precision = { 1.0, 0.95, 0.85, 0.75 };
    static readonly int[] costo = { 0, 8, 15, 25 };
    public double Poder { get { return poder[Fila]; } }
    public double Precision { get { return precision[Fila]; } }
    public int Costo { get { return costo[Fila]; } }
    public string Nombre { get { return Especie.NombreAtaque(Linea, Fila); } }
    public string Clave { get { return Linea + ":" + Fila; } }

    public static Movimiento De(string clave)
    {
        var p = clave.Split(':');
        int f;
        if (p.Length != 2 || !Especie.Elemento.ContainsKey(p[0]) || !int.TryParse(p[1], out f) || f < 0 || f > 3) return null;
        return new Movimiento { Linea = p[0], Fila = f };
    }

    public static IEnumerable<Movimiento> Todos()
    {
        foreach (var l in Especie.Lineas) for (int f = 0; f < 4; f++) yield return new Movimiento { Linea = l, Fila = f };
    }
}

// ======================================================================= DATOS
class Datos
{
    public List<string> Set = new List<string>();     // ataques elegidos ("linea:fila"), máx 4

    // Cada forma conseguida desbloquea el ataque básico de su línea y su especial.
    public HashSet<string> Desbloqueados()
    {
        var h = new HashSet<string>();
        foreach (var id in Album)
        {
            Especie e;
            if (!Especie.Todas.TryGetValue(id, out e) || e.Etapa < 1) continue;
            h.Add(e.Linea + ":0"); h.Add(e.Linea + ":" + e.FilaEspecial);
        }
        return h;
    }

    // El set que usa en batalla: el que armaste, o si no armaste ninguno, los dos de su forma actual.
    public List<Movimiento> SetActivo()
    {
        var des = Desbloqueados();
        var r = new List<Movimiento>();
        foreach (var c in Set) { var m = Movimiento.De(c); if (m != null && des.Contains(c) && r.Count < 4 && !r.Exists(x => x.Clave == c)) r.Add(m); }
        if (r.Count == 0 && Esp.Etapa > 0)
        {
            r.Add(new Movimiento { Linea = Esp.Linea, Fila = 0 });
            r.Add(new Movimiento { Linea = Esp.Linea, Fila = Esp.FilaEspecial });
        }
        return r;
    }

    public string Id;
    public string Apodo;   // el nombre que le pusiste (null = el de su especie)
    public const int MaxApodo = 14;
    // Su nombre: el que le pusiste o, si no, el de su especie.
    public string Nombre { get { return string.IsNullOrEmpty(Apodo) ? Esp.Nombre : Apodo; } }
    // Deja el apodo listo para guardar: sin saltos de línea ni caracteres de control, sin espacios de sobra, máximo 14.
    public static string LimpiarApodo(string s)
    {
        if (s == null) return null;
        var sb = new System.Text.StringBuilder();
        foreach (var c in s) sb.Append(char.IsControl(c) ? ' ' : c);
        var r = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
        if (r.Length > MaxApodo) r = r.Substring(0, MaxApodo).TrimEnd();
        return r.Length == 0 ? null : r;
    }
    public DateTime Nacio = DateTime.Now, UltimaEvo = DateTime.Now, Guardado = DateTime.Now, DespiertoHasta = DateTime.MinValue, OcultoHasta = DateTime.MinValue;
    public double Hambre = 80, Animo = 80, Energia = 100;
    public int Peso = 5, Errores = 0, Victorias = 0, Derrotas = 0, Nivel = 1, Xp = 0, Generacion = 1;
    public bool Enfermo = false, Durmiendo = false, AvisoHambre = false, AvisoAnimo = false;
    public double MinEnfermo = 0, MinCacaSucia = 0;
    public List<double> Cacas = new List<double>();

    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public List<string> Album = new List<string>();   // especies que ya tuvo (colección)
    public void Anotar(string id) { if (!Album.Contains(id)) Album.Add(id); }

    public static Datos NuevoHuevo(int generacion) { return NuevoHuevo(generacion, Especie.Lineas[new Random().Next(4)]); }

    public static Datos NuevoHuevo(int generacion, string linea)
    {
        var d = new Datos { Id = Especie.Buscar(linea, 0, null).Id, Generacion = generacion };
        d.Anotar(d.Id);
        return d;
    }

    // 3 líneas distintas al azar para elegir huevo.
    public static string[] TresLineas()
    {
        var l = new List<string>(Especie.Lineas);
        l.RemoveAt(new Random().Next(l.Count));
        return l.ToArray();
    }

    public static Datos LeerArchivo(string ruta) { return Leer(ruta, true) ?? Leer(ruta, false); }

    // Lee mascota.txt; si falta o está dañado, el respaldo (.bak) y luego el respaldo anterior (.bak2).
    // Huevo nuevo solo si no hay ningún archivo. Si todos están dañados, los aparta (.dañado) antes de empezar de cero,
    // para que el primer guardado no los pise.
    public static Datos Cargar(string ruta, out string origen)
    {
        string[] rutas = { ruta, ruta + ".bak", ruta + ".bak2" };
        string[] nombres = { "principal", "respaldo", "respaldo2" };
        bool alguno = false;
        // Primero solo archivos completos (un archivo cortado a la mitad no cuenta); si ninguno lo está,
        // el primero que se pueda leer aunque le falten datos (mejor que perder la mascota).
        foreach (bool estricto in new[] { true, false })
            for (int i = 0; i < rutas.Length; i++)
            {
                if (!File.Exists(rutas[i])) continue;
                alguno = true;
                var d = Leer(rutas[i], estricto);
                if (d != null) { origen = nombres[i] + (estricto ? "" : "-incompleto"); return d; }
            }
        if (!alguno) { origen = "nuevo"; return NuevoHuevo(1); }
        // Todo dañado: se aparta una copia antes de empezar de cero. Si no se puede apartar, no se guarda nada
        // encima (origen "dañado-sin-copia": la mascota avisa y no escribe su partida).
        bool apartado = true;
        string sello = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        foreach (var r in rutas)
        {
            if (!File.Exists(r)) continue;
            bool ok = false;
            foreach (var destino in new[] { r + ".dañado", r + "." + sello + ".dañado" })
                try { if (!Directory.Exists(destino)) { File.Copy(r, destino, true); ok = true; break; } } catch { }
            if (!ok) apartado = false;
        }
        origen = apartado ? "dañado" : "dañado-sin-copia"; return NuevoHuevo(1);
    }

    static Datos Leer(string ruta) { return Leer(ruta, false); }
    // Claves que toda partida guardada trae: si falta alguna, el archivo quedó cortado.
    static readonly string[] Esenciales = { "especie", "nacio", "ultimaEvo", "guardado", "hambre", "animo", "energia", "peso", "nivel", "xp" };
    static Datos Leer(string ruta, bool estricto)
    {
        if (!File.Exists(ruta)) return null;
        var d = new Datos();
        string[] lineas;
        try { lineas = File.ReadAllLines(ruta); } catch { return null; }
        var vistas = new HashSet<string>();
        foreach (var linea in lineas)
            {
                int i = linea.IndexOf('=');
                if (i < 0) continue;
                string k = linea.Substring(0, i), v = linea.Substring(i + 1);
                vistas.Add(k);
                try
                {
                    switch (k)
                    {
                        case "especie": d.Id = v; break;
                        case "apodo": d.Apodo = v; break;
                        case "nacio": d.Nacio = DateTime.Parse(v, C); break;
                        case "ultimaEvo": d.UltimaEvo = DateTime.Parse(v, C); break;
                        case "guardado": d.Guardado = DateTime.Parse(v, C); break;
                        case "despiertoHasta": d.DespiertoHasta = DateTime.Parse(v, C); break;
                        case "ocultoHasta": d.OcultoHasta = DateTime.Parse(v, C); break;
                        case "hambre": d.Hambre = double.Parse(v, C); break;
                        case "animo": d.Animo = double.Parse(v, C); break;
                        case "energia": d.Energia = double.Parse(v, C); break;
                        case "peso": d.Peso = int.Parse(v); break;
                        case "errores": d.Errores = int.Parse(v); break;
                        case "victorias": d.Victorias = int.Parse(v); break;
                        case "derrotas": d.Derrotas = int.Parse(v); break;
                        case "nivel": d.Nivel = int.Parse(v); break;
                        case "xp": d.Xp = int.Parse(v); break;
                        case "generacion": d.Generacion = int.Parse(v); break;
                        case "enfermo": d.Enfermo = v == "1"; break;
                        case "durmiendo": d.Durmiendo = v == "1"; break;
                        case "avisoHambre": d.AvisoHambre = v == "1"; break;
                        case "avisoAnimo": d.AvisoAnimo = v == "1"; break;
                        case "minEnfermo": d.MinEnfermo = double.Parse(v, C); break;
                        case "minCacaSucia": d.MinCacaSucia = double.Parse(v, C); break;
                        case "cacas": foreach (var p in v.Split(';')) if (p.Length > 0) d.Cacas.Add(double.Parse(p, C)); break;
                        case "album": foreach (var p in v.Split(';')) if (p.Length > 0) d.Album.Add(p); break;
                        case "set": foreach (var p in v.Split(';')) if (p.Length > 0) d.Set.Add(p); break;
                    }
                }
                catch { return null; }   // un dato que no se entiende = archivo dañado: mejor usar el respaldo
            }
        if (estricto) foreach (var k in Esenciales) if (!vistas.Contains(k)) return null;
        if (!d.Validar()) return null;
        // Mascotas de la primera versión: todas eran de la línea Brasa.
        if (d.Id != null && !Especie.Todas.ContainsKey(d.Id))
            foreach (var e in Especie.Todas.Values)
                if (e.Linea == "brasa" && (e.Id.EndsWith("_" + d.Id) || (d.Id == "huevo" && e.Etapa == 0))) { d.Id = e.Id; break; }
        if (d.Id == null || !Especie.Todas.ContainsKey(d.Id)) return null;
        d.Album.RemoveAll(a => !Especie.Todas.ContainsKey(a));
        d.Anotar(d.Id);
        return d;
    }

    // Revisa lo leído: números que no son números (NaN, infinito) = dañado; lo que solo está fuera de rango se acomoda.
    bool Validar()
    {
        foreach (var x in new[] { Hambre, Animo, Energia, MinEnfermo, MinCacaSucia })
            if (double.IsNaN(x) || double.IsInfinity(x)) return false;
        foreach (var x in Cacas)
            if (double.IsNaN(x) || double.IsInfinity(x)) return false;
        Apodo = LimpiarApodo(Apodo);
        Hambre = Lim(Hambre); Animo = Lim(Animo); Energia = Lim(Energia);
        MinEnfermo = Math.Max(0, Math.Min(100000, MinEnfermo)); MinCacaSucia = Math.Max(0, Math.Min(100000, MinCacaSucia));
        Peso = Math.Max(1, Math.Min(99, Peso));
        Nivel = Math.Max(1, Math.Min(999, Nivel));
        Xp = Math.Max(0, Xp); Errores = Math.Max(0, Errores); Victorias = Math.Max(0, Victorias); Derrotas = Math.Max(0, Derrotas);
        Generacion = Math.Max(1, Generacion);
        if (Cacas.Count > 30) Cacas.RemoveRange(30, Cacas.Count - 30);
        for (int i = 0; i < Cacas.Count; i++) Cacas[i] = Math.Max(-10000, Math.Min(100000, Cacas[i]));
        if (Album.Count > 200) Album.RemoveRange(200, Album.Count - 200);
        if (Set.Count > 4) Set.RemoveRange(4, Set.Count - 4);
        // Fechas: nada antes del 2000 ni en el futuro (un reloj adelantado o un archivo editado rompían las cuentas).
        var ahora = DateTime.Now; var min = new DateTime(2000, 1, 1);
        Func<DateTime, DateTime> pasado = f => f < min || f > ahora.AddDays(1) ? ahora : f;
        Func<DateTime, DateTime> hasta = f => f == DateTime.MinValue || (f >= min && f <= ahora.AddDays(2)) ? f : DateTime.MinValue;
        Nacio = pasado(Nacio); UltimaEvo = pasado(UltimaEvo); Guardado = pasado(Guardado);
        if (UltimaEvo < Nacio) UltimaEvo = Nacio;
        DespiertoHasta = hasta(DespiertoHasta); OcultoHasta = hasta(OcultoHasta);
        return true;
    }

    public int PesoBase { get { return 5 + Esp.Etapa * 4; } }

    public void Guardar(string ruta)
    {
        Guardado = DateTime.Now;
        var cacas = new List<string>();
        foreach (var c in Cacas) cacas.Add(c.ToString("0", C));
        var l = new[] {
            "# Estado de la mascota. Para un huevo nuevo usa la opción del menú (o borra este archivo y mascota.txt.bak).",
            "especie=" + Id, "apodo=" + (Apodo ?? ""), "nacio=" + Nacio.ToString("s", C), "ultimaEvo=" + UltimaEvo.ToString("s", C),
            "guardado=" + Guardado.ToString("s", C), "despiertoHasta=" + DespiertoHasta.ToString("s", C), "ocultoHasta=" + OcultoHasta.ToString("s", C),
            "hambre=" + Hambre.ToString("0.##", C), "animo=" + Animo.ToString("0.##", C), "energia=" + Energia.ToString("0.##", C),
            "peso=" + Peso, "errores=" + Errores, "victorias=" + Victorias, "derrotas=" + Derrotas, "nivel=" + Nivel, "xp=" + Xp, "generacion=" + Generacion,
            "enfermo=" + (Enfermo ? "1" : "0"), "durmiendo=" + (Durmiendo ? "1" : "0"),
            "avisoHambre=" + (AvisoHambre ? "1" : "0"), "avisoAnimo=" + (AvisoAnimo ? "1" : "0"),
            "minEnfermo=" + MinEnfermo.ToString("0.#", C), "minCacaSucia=" + MinCacaSucia.ToString("0.#", C),
            "cacas=" + string.Join(";", cacas.ToArray()), "album=" + string.Join(";", Album.ToArray()), "set=" + string.Join(";", Set.ToArray()) };
        var tmp = ruta + ".tmp";
        File.WriteAllLines(tmp, l);
        for (int intento = 1; ; intento++)
            try { if (File.Exists(ruta)) File.Replace(tmp, ruta, null); else File.Move(tmp, ruta); break; }
            catch (IOException) { if (intento >= 5) throw; Thread.Sleep(60 * intento); }
    }

    public Especie Esp { get { return Especie.Todas[Id]; } }
    public int XpParaSubir { get { return Nivel * 15; } }

    public static string Duracion(TimeSpan t)
    {
        if (t.TotalDays >= 1) return string.Format("{0}d {1}h", (int)t.TotalDays, t.Hours);
        if (t.TotalHours >= 1) return string.Format("{0}h {1}m", (int)t.TotalHours, t.Minutes);
        return string.Format("{0}m", Math.Max(1, (int)Math.Ceiling(t.TotalMinutes)));
    }
    public string Edad { get { return Duracion(DateTime.Now - Nacio); } }

    // Qué falta para la siguiente evolución (null = ya está lista o no hay más).
    public static readonly double[] HorasEtapa = { 1 / 60.0, 1, 12, 48, 72 };
    public static readonly int[] VictoriasEtapa = { 0, 0, 0, 10, 25 };
    public string Falta()
    {
        var e = Esp;
        if (e.Etapa >= 5 || (e.Etapa == 4 && e.Rama == "malo")) return "Forma final";
        var resta = UltimaEvo.AddHours(HorasEtapa[e.Etapa]) - DateTime.Now;
        int v = VictoriasEtapa[e.Etapa] - Victorias;
        var partes = new List<string>();
        if (resta.TotalMinutes > 0) partes.Add(Duracion(resta));
        if (v > 0) partes.Add(v + (v == 1 ? " victoria" : " victorias"));
        return partes.Count == 0 ? "¡Ya casi evoluciona!" : "Evoluciona en " + string.Join(" + ", partes.ToArray());
    }

    public static double Lim(double v) { return Math.Max(0, Math.Min(100, v)); }
}

// ======================================================================= MASCOTA
class Mascota : Window
{
    [STAThread]
    static void Main(string[] args)
    {
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;   // sin GPU: el driver pesaría cientos de MB
        Arte.CambiarEstilo(Ajustes.Estilo);
        try { Arte.Dpi = Win.GetDpiForSystem() / 96.0; } catch { }
        Actualizada = args.Length > 0 && args[0] == "--actualizada";
        Recuperada = args.Length > 0 && args[0] == "--recuperada";
        if (args.Length > 0 && args[0] == "--buscar-actualizacion") { File.WriteAllText(Path.Combine(Dir, "prueba_actualizacion.txt"), Actualizador.Buscar(false) + "\r\n"); return; }
        if (args.Length > 0 && args[0] == "--vista") { Vista.Generar(); return; }
        if (args.Length > 0 && args[0] == "--prueba") { Vista.ProbarBatalla(); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-datos") { ProbarDatos(); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-equipo") { ProbarEquipo(); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-reposo") { Arte.Dpi = 1; ProbarReposo(); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-pelea") { Arte.Dpi = 1; ProbarPelea(args.Length > 1 ? args[1] : null); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--pelea-sola") { PeleaSola(args); return; }
        if (args.Length > 0 && args[0] == "--prueba-muelle") { Arte.Dpi = 1; ProbarMuelle(args.Length > 1 ? args[1] : null); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-carrera") { Arte.Dpi = 1; ProbarCarrera(args.Length > 1 ? args[1] : null); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-vuelo") { Arte.Dpi = 1; ProbarVuelo(args.Length > 1 ? args[1] : null); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        if (args.Length > 0 && args[0] == "--prueba-resortera") { Arte.Dpi = 1; ProbarResortera(args.Length > 1 ? args[1] : null); Environment.ExitCode = Fallas > 0 ? 1 : 0; return; }
        // --medir <segundos> [sin-recoger] [sin-bandeja]: corre una copia casi invisible (en otra carpeta, con su propia
        // partida) para medir la memoria, y se cierra sola. No choca con la Pixbeast que tengas abierta.
        Mutex unico = null;
        if (args.Length > 0 && args[0] == "--medir")
        {
            int seg; MedirSegundos = args.Length > 1 && int.TryParse(args[1], out seg) ? seg : 120;
            foreach (var a in args)
            {
                if (a == "sin-recoger") Win.SinRecoger = true;
                if (a == "sin-bandeja") MedirSinBandeja = true;
                if (a == "tierra") MedirCarrera = 0;          // corre en el muelle una y otra vez
                if (a == "aire") MedirCarrera = 1;            // vuela en las nubes una y otra vez
                if (a == "tamanos") MedirTamanos = true;      // cambia de tamaño cada 5 s y anota cómo queda
                if (a == "resortera") MedirJuego = 1;         // juega sola a la resortera una y otra vez
                if (a == "vuelo") MedirJuego = 2;             // vuela sola una y otra vez
            }
        }
        else
        {
            bool nuevo;
            unico = new Mutex(true, "Local\\MascotaPixel", out nuevo);
            // Abrirla otra vez mientras ya corre = "¡aparece!" (sirve si estaba oculta).
            Senal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\MascotaPixelMostrar");
            // El instalador pide cerrarla con esta señal: se cierra normal y guarda la partida.
            SenalCerrar = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\MascotaPixelCerrar");
            if (!nuevo) { Senal.Set(); return; }
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        // Un error raro no debe matarla en silencio: se anota y sigue viva.
        // Un error suelto se anota y sigue viva; si caen más de 20 en un minuto, algo quedó roto: guarda y se cierra.
        var erroresSeguidos = new Queue<DateTime>();
        app.DispatcherUnhandledException += (s, e) =>
        {
            Log("error: " + e.Exception.GetType().Name + ": " + e.Exception.Message + " @ " + e.Exception.StackTrace);
            e.Handled = true;
            erroresSeguidos.Enqueue(DateTime.Now);
            while (erroresSeguidos.Count > 0 && (DateTime.Now - erroresSeguidos.Peek()).TotalSeconds > 60) erroresSeguidos.Dequeue();
            if (erroresSeguidos.Count > 20 && app.MainWindow != null) { Log("error: demasiados errores seguidos; se cierra guardando"); try { app.MainWindow.Close(); } catch { app.Shutdown(); } }
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) => Log("error fatal: " + e.ExceptionObject);
        var ventana = new Mascota();
        app.SessionEnding += (s, e) => ventana.Guardar();   // apagar o cerrar sesión
        app.Run(ventana);
        if (Actualizador.Reiniciar || Reabrir)
        {
            // Suelta el seguro de una sola copia y se vuelve a abrir: la versión nueva (ya quedó como Pixbeast.exe)
            // o, tras recuperar un respaldo, este mismo programa con la partida recuperada.
            try { if (unico != null) { unico.ReleaseMutex(); unico.Dispose(); unico = null; } } catch { }
            string exe = Actualizador.Reiniciar ? Path.Combine(Dir, "Pixbeast.exe") : Assembly.GetExecutingAssembly().Location;
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, Actualizador.Reiniciar ? "--actualizada" : "--recuperada") { WorkingDirectory = Dir }); }
            catch (Exception ex) { Log("error: no pude volver a abrirme: " + ex.Message); }
        }
        GC.KeepAlive(unico);
    }

    public static EventWaitHandle Senal, SenalCerrar;
    public static int Fallas;                // pruebas: cuántas comprobaciones fallaron (el exe sale con código 1)
    static int errores, repetidos;
    static string ultimoError;
    IntPtr hwnd;                             // para moverla en un solo paso (Win.Mover)
    static int MedirSegundos;                // > 0: modo --medir
    static bool MedirSinBandeja;
    static int MedirCarrera = -1;
    static int MedirJuego;                   // 1 resortera, 2 vuelo
    static bool MedirTamanos;
    static bool Actualizada;                 // se abrió tras actualizarse sola
    static bool Recuperada, Reabrir;         // se abrió tras recuperar un respaldo / al cerrar, volver a abrirse

    // log.txt nunca pasa de ~64 KB y no se llena si un error se repite.
    public static void Log(string texto)
    {
        try
        {
            if (texto.StartsWith("error"))
            {
                // El mismo error seguido se anota 3 veces; errores distintos sí se anotan (hasta 500 por sesión).
                if (texto == ultimoError) { if (++repetidos > 3) return; } else { ultimoError = texto; repetidos = 0; }
                if (++errores > 500) return;
            }
            var ruta = Path.Combine(Dir, "log.txt");
            var fi = new FileInfo(ruta);
            if (fi.Exists && fi.Length > 64 * 1024)
            {
                var l = File.ReadAllLines(ruta);
                File.WriteAllLines(ruta, l.Length > 150 ? new List<string>(l).GetRange(l.Length - 150, 150).ToArray() : l);
            }
            File.AppendAllText(ruta, string.Format("{0:s} {1}\r\n", DateTime.Now, texto));
        }
        catch { }
    }

    public static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    public static readonly string RutaDatos = Path.Combine(Dir, "mascota.txt");
    public Datos D;
    readonly Random rnd = new Random();

    static int Fisicos = Ajustes.Tamano;     // cada píxel del sprite = 2, 3, 4 o 6 píxeles de pantalla (Chica, Normal, Grande, Gigante)
    Bandeja bandeja;
    static double Ancho = 160, Alto = 150;   // la ventana crece con el tamaño (ver AjustarMedidas)
    readonly Canvas lienzo = new Canvas();
    readonly Image img = new Image { Stretch = Stretch.Fill };
    readonly ScaleTransform voltear = new ScaleTransform(1, 1);
    readonly Border burbuja = new Border();
    readonly DispatcherTimer anim = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
    readonly DispatcherTimer vida = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
    readonly DispatcherTimer vigia = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    readonly List<Window> ventanasCaca = new List<Window>();

    enum Estado { Quieto, Caminando, Comiendo, Saltando, Evolucionando, Eclosion,
        Sentado, Bostezando, Bailando, Persiguiendo, Jugando, Colgando, Cayendo, Aplastado, Pose, Limpiando, Corriendo }
    Estado estado = Estado.Quieto;
    double x;
    int dir = 1, pasos, t, tEstado, burbujaHasta, minutosVivo;
    double salto;

    // Reposo y juegos: arrastrarla con el mouse, caer, sentarse, bailar, la mariposa, la pelota...
    double altura, vy;                     // altura sobre el muelle mientras la cargas o cae
    bool apretado, arrastrando, golosina, caidaFuerte;
    Point apretadoEn;
    double cursorAntes;
    int duracion, truco, trucoHasta, ultimoMimo = -999;

    // Descanso entre espectáculos (carreras solas y peleas que llegan solas). Como salen al azar, sin esto podían caer
    // varios seguidos: uno acababa, o lo detenías, y el siguiente empezaba a los pocos segundos.
    public const int MinDescanso = 15, MinPausa = 60;   // al terminar uno; si lo quitas con clic derecho ("ahora no")
    DateTime descansaHasta = DateTime.Now.AddMinutes(10);   // recién abierta tampoco empieza de inmediato
    public void Descansar(int minutos)
    {
        var hasta = DateTime.Now.AddMinutes(minutos);
        if (!Descansando || hasta > descansaHasta) descansaHasta = hasta;
    }
    // El tope es por si alguien atrasa el reloj de Windows: nunca descansa más que la pausa más larga.
    bool Descansando { get { double falta = (descansaHasta - DateTime.Now).TotalMinutes; return falta > 0 && falta <= MinPausa; } }
    string poseHoja; int poseCuadro; bool poseTiembla;
    readonly Image accesorio = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    class Particula { public Image I; public double X, Y, Vx, Vy; public int Vida, Max, A, B; }
    // Corre sola en el muelle: los obstáculos llegan desde la izquierda y ella los brinca (o los vuela).
    class ObsMuelle { public Bala W; public int Tipo, Px = 32, Carril; public bool Alto, Paso, Tropieza, Choco, Salto; public Int32Rect C; }
    readonly List<Bala> nubesMuelle = new List<Bala>();
    bool aereo; int faseAire, carrilObj, proxNube;
    public readonly List<string> DetalleChoques = new List<string>();
    readonly List<ObsMuelle> obsMuelle = new List<ObsMuelle>();
    int faltanObs, proxObs, tropiezaHasta;
    double corrVy, corrG;
    bool volando, sinVentanas;
    public int ChoquesMuelle, SaltosMuelle;
    readonly List<Particula> particulas = new List<Particula>();
    Especie evoDestino;
    public bool MenuAbierto, EnBatalla;
    bool oculta;

    bool peleando;                     // está peleando en el escritorio (su ventana se esconde: pelea su luchador)
    public double CentroX { get { return x + Ancho / 2; } }
    bool siesta;                       // dormida porque no estás en la PC
    bool eligiendo;                    // primera vez: escondida hasta que elijas huevo
    public const int MaxReserva = 8;
    public static readonly string DirReserva = Path.Combine(Dir, "reserva");
    DateTime ultimoRespaldo = DateTime.MinValue;
    string origen;

    Mascota()
    {
        D = Datos.Cargar(RutaDatos, out origen);
        // Respaldo en el primer guardado solo si todavía no hay ninguno; si no, el primero sale a las 6 h
        // (así una partida rara al arrancar no pisa enseguida el respaldo bueno).
        ultimoRespaldo = origen == "principal" && !File.Exists(RutaDatos + ".bak") ? DateTime.MinValue : DateTime.Now;
        sinGuardar = origen == "dañado-sin-copia";
        D.OcultoHasta = DateTime.MinValue;                               // al arrancar siempre se ve
        PonerseAlDia();

        Title = "Pixbeast";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize;
        Opacity = Ajustes.Alfa;
        AjustarMedidas();

        Arte.Escalar(img);
        img.RenderTransformOrigin = new Point(0.5, 0.5);
        img.RenderTransform = voltear;
        img.Cursor = Cursors.Hand;
        // Clic = menú. Apretar y mover = la cargas del pellejo; al soltarla cae y se aplasta.
        img.MouseLeftButtonDown += (s, e) =>
        {
            if (estado == Estado.Evolucionando || estado == Estado.Eclosion || EnBatalla) return;
            apretado = true; apretadoEn = Win.Cursor(); cursorAntes = apretadoEn.X; img.CaptureMouse(); e.Handled = true;
        };
        img.MouseMove += (s, e) =>
        {
            if (!apretado || arrastrando || MenuAbierto) return;
            var c = Win.Cursor();
            if (Math.Abs(c.X - apretadoEn.X) + Math.Abs(c.Y - apretadoEn.Y) < 6) return;
            arrastrando = true; estado = Estado.Colgando; tEstado = 0;
            burbuja.Visibility = Visibility.Collapsed;
        };
        img.MouseLeftButtonUp += (s, e) => { bool clic = apretado && !arrastrando; Soltar(); if (clic) AbrirMenu(); };
        // Clic derecho mientras corre o vuela sola = que pare (si iba arriba, baja).
        img.MouseRightButtonUp += (s, e) => { if (estado == Estado.Corriendo) { e.Handled = true; DetenerCarrera("clic derecho"); } };
        img.LostMouseCapture += (s, e) => { if (arrastrando) Soltar(); apretado = false; };
        // Pasarle el mouse por encima = cariño.
        img.MouseEnter += (s, e) =>
        {
            if (apretado || D.Durmiendo || D.Esp.Etapa == 0 || t - ultimoMimo < 60 || estado != Estado.Quieto && estado != Estado.Sentado) return;
            ultimoMimo = t;
            Brotar(Arte.OCorazon, -1, Ancho / 2 + dir * 10, Alto - img.Height - 4, dir * 0.3, -1.2, 26);
        };
        lienzo.Children.Add(img);
        Arte.Escalar(accesorio);
        accesorio.Width = accesorio.Height = Arte.Px(32);
        lienzo.Children.Add(accesorio);

        burbuja.Background = Brushes.White;
        burbuja.BorderBrush = new SolidColorBrush(Arte.K);
        burbuja.BorderThickness = new Thickness(2);
        burbuja.CornerRadius = new CornerRadius(4);
        burbuja.Padding = new Thickness(5, 3, 5, 3);
        burbuja.Visibility = Visibility.Collapsed;
        burbuja.IsHitTestVisible = false;
        lienzo.Children.Add(burbuja);
        Content = lienzo;

        var wa = SystemParameters.WorkArea;
        x = wa.Left + wa.Width * 0.25 + rnd.Next((int)(wa.Width * 0.5));
        Colocar();

        SourceInitialized += (s, e) => { Win.SinFoco(this); hwnd = new WindowInteropHelper(this).Handle; };
        Loaded += (s, e) =>
        {
            foreach (var cx in D.Cacas) CrearCaca(cx);
            Animar();
            if (origen == "nuevo") { D.Album.Clear(); eligiendo = true; Vigilar(); PedirHuevo(false); }
            else if (Actualizada) Decir("¡Me actualicé a la " + Actualizador.Actual.ToString(2) + "!", 90);
            else if (Recuperada) Decir("¡Volví! Recuperé mi partida", 90);
            else if (D.Esp.Etapa == 0) Decir("¡Un huevo!", 60);
            Log(string.Format("inicio {0} nivel {1} (datos: {2})", D.Id, D.Nivel, origen));
            if (!MedirSinBandeja) try { bandeja = new Bandeja(this); } catch (Exception ex) { Log("error: sin ícono en la bandeja: " + ex.Message); }
            if (MedirSegundos > 0)
            {
                // En la prueba de tamaños se ve (para capturar la pantalla); las demás mediciones van casi invisibles.
                Opacity = MedirTamanos ? 1 : 0.03; Despues(MedirSegundos * 1000, Close);
                if (MedirTamanos) { var zona0 = SystemParameters.WorkArea; x = zona0.Left + zona0.Width / 2 - Ancho / 2; estado = Estado.Sentado; duracion = 99999; }
                // Comprueba que WPF sigue sabiendo dónde está la ventana después de moverla con Win.Mover.
                Despues(20000, () => { var zona = SystemParameters.WorkArea; Log(string.Format("medir: Left {0} (esperado {1}), Top {2} (esperado {3})", Left, Math.Round(x), Top, Math.Round(zona.Bottom - Alto + 4 - altura))); });
                if (MedirTamanos)
                {
                    int[] serie = { 2, 3, 4, 6, 4, 3 };
                    int paso = 0;
                    var cambio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                    cambio.Tick += (s2, e2) =>
                    {
                        if (paso >= serie.Length) { cambio.Stop(); return; }
                        int tam = serie[paso++];
                        CambiarTamano(tam);
                        Despues(1200, () =>
                        {
                            Log(string.Format("tamaños: {0} -> WPF {1}x{2} en ({3:0.#},{4:0.#}); Windows {5}; sprite {6:0.#} en ({7:0.#},{8:0.#}); Ancho {9} Alto {10}; estado {11}",
                                tam, ActualWidth, ActualHeight, Left, Top, Win.Rectangulo(hwnd), img.Width, Canvas.GetLeft(img), Canvas.GetTop(img), Ancho, Alto, estado));
                            lienzo.Measure(new Size(Ancho, Alto)); lienzo.Arrange(new Rect(0, 0, Ancho, Alto));
                            var rt = new RenderTargetBitmap((int)Ancho, (int)Alto, 96, 96, PixelFormats.Pbgra32);
                            var fondo = new Border { Width = Ancho, Height = Alto, Background = new SolidColorBrush(Arte.Hex("2B3A55")) };
                            fondo.Measure(new Size(Ancho, Alto)); fondo.Arrange(new Rect(0, 0, Ancho, Alto));
                            rt.Render(fondo); rt.Render(lienzo);
                            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rt));
                            using (var fs = File.Create(Path.Combine(Dir, "vista_tam_" + paso + "_" + tam + ".png"))) enc.Save(fs);
                        });
                    };
                    cambio.Start();
                }
                if (MedirCarrera >= 0)
                {
                    var otra = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    otra.Tick += (s2, e2) => { D.Energia = 100; if (estado != Estado.Corriendo) CorrerEnMuelle(true, MedirCarrera); };
                    otra.Start();
                }
                if (MedirJuego > 0)
                {
                    var otra = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                    otra.Tick += (s2, e2) =>
                    {
                        D.Energia = 100; D.Durmiendo = false; D.Enfermo = false;
                        if (MedirJuego == 1 && Resortera.Actual == null) { var r = EmpezarResortera(true); if (r != null) Log("medir: resortera: " + r); }
                        if (MedirJuego == 2 && !MenuAbierto) AbrirVuelo(true);
                    };
                    otra.Start();
                }
            }
            Despues(4000, Win.Adelgazar);
        };
        Closing += (s, e) =>
        {
            // Mientras se cierra ya no se le puede cambiar la visibilidad: Vigilar no hace nada (antes, cerrar a media
            // pelea fallaba ahí y se saltaba el guardado).
            cerrando = true;
            if (PeleaEscritorio.Actual != null) PeleaEscritorio.Actual.Terminar(true);
            if (Resortera.Actual != null) Resortera.Actual.Terminar(true);
            Guardar();
            if (bandeja != null) bandeja.Quitar();
        };
        SystemParameters.StaticPropertyChanged += (s, e) => { if (e.PropertyName == "WorkArea") Dispatcher.BeginInvoke((Action)(() => { Colocar(); RecolocarCacas(); })); };

        anim.Tick += (s, e) => Animar();
        vida.Tick += (s, e) => Vivir(1);
        vigia.Tick += (s, e) => Vigilar();
        anim.Start(); vida.Start(); vigia.Start();
    }

    public static void Despues(int ms, Action a)
    {
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        tm.Tick += (s, e) => { tm.Stop(); a(); };
        tm.Start();
    }

    // Guarda cada minuto; cada 6 h deja una copia (.bak) por si el archivo se daña en un apagón,
    // y antes pasa la copia anterior a .bak2 (así un error nunca se lleva los dos respaldos de un golpe).
    // Devuelve false si no pudo; la primera vez lo avisa en pantalla (por ejemplo, si la carpeta no deja escribir).
    bool avisoSinGuardar, sinGuardar;   // sinGuardar: la partida dañada no se pudo apartar; no se escribe encima
    bool recuperada;                    // ya se puso la partida de un respaldo: al cerrar no se escribe encima
    public bool Guardar()
    {
        if (recuperada) return false;
        if (sinGuardar)
        {
            if (!avisoSinGuardar) { avisoSinGuardar = true; Log("error: partida dañada sin copia: no se guarda encima"); }
            return false;
        }
        try
        {
            D.Guardar(RutaDatos);
            if ((DateTime.Now - ultimoRespaldo).TotalHours >= 6)
            {
                string bak = RutaDatos + ".bak";
                if (File.Exists(bak)) File.Copy(bak, RutaDatos + ".bak2", true);
                File.Copy(RutaDatos, bak, true);
                ultimoRespaldo = DateTime.Now;
            }
            avisoSinGuardar = false;
            return true;
        }
        catch (Exception ex)
        {
            Log("error: no pude guardar: " + ex.Message);
            if (!avisoSinGuardar && !sinVentanas) { avisoSinGuardar = true; Decir("¡No puedo guardar mi partida!", 120); }
            return false;
        }
    }

    // Con la PC apagada el tiempo pasa más lento y no la lastima: nunca baja de 15.
    void PonerseAlDia()
    {
        double min = Math.Min((DateTime.Now - D.Guardado).TotalMinutes, 7 * 24 * 60);
        if (min < 2) return;
        D.Hambre = Math.Max(Math.Min(D.Hambre, 15), D.Hambre - min * 0.12);
        D.Animo = Math.Max(Math.Min(D.Animo, 15), D.Animo - min * 0.08);
        D.Energia = Datos.Lim(D.Energia + min * 0.5);
        D.Durmiendo = false;
    }

    // ------------------------------------------------------------ vida (cada minuto)
    void Vivir(double min)
    {
        if (++minutosVivo % 5 == 0 && !MenuAbierto && !EnBatalla) Win.Adelgazar();
        if (D.Esp.Etapa == 0) { RevisarEvolucion(); Guardar(); return; }
        bool noche = EsDeNoche();
        // Si llevas 15 min sin tocar la PC, se echa una siesta y casi no gasta: solo pide atención cuando estás.
        bool ausente = Win.InactivoMs() > 15 * 60 * 1000 && !EnBatalla && !MenuAbierto;
        if (ausente && !D.Durmiendo) { D.Durmiendo = true; siesta = true; Calmar(); }
        if (noche && !D.Durmiendo && DateTime.Now > D.DespiertoHasta && !EnBatalla) { D.Durmiendo = true; Calmar(); }
        if (!noche && !siesta && D.Durmiendo && D.Energia >= 95) D.Durmiendo = false;
        if (!D.Durmiendo && D.Energia < 5 && !EnBatalla) { D.Durmiendo = true; DecirIcono(Arte.IZz, 40); }

        double f = ausente ? 0.25 : D.Durmiendo ? 0.4 : 1;
        double hambre = D.Hambre - 0.5 * f * min, animo = D.Animo - (D.Enfermo ? 0.7 : 0.35) * f * min;
        D.Hambre = ausente ? Math.Max(Math.Min(D.Hambre, 15), hambre) : Datos.Lim(hambre);
        D.Animo = ausente ? Math.Max(Math.Min(D.Animo, 15), animo) : Datos.Lim(animo);
        // Dormida recupera 4 por minuto: de 0 a 100 en unos 25 min (antes 1.5, más de una hora).
        D.Energia = Datos.Lim(D.Energia + (D.Durmiendo ? 4 : -0.25) * min);
        // Baja de peso poco a poco si está pasado (camina, juega).
        if (!D.Durmiendo && minutosVivo % 120 == 0 && D.Peso > D.PesoBase) D.Peso--;

        // Errores de cuidado: deciden si evoluciona por la rama buena o la mala.
        if (D.Hambre <= 0 && !D.AvisoHambre) { D.AvisoHambre = true; D.Errores++; }
        if (D.Hambre > 30) D.AvisoHambre = false;
        if (D.Animo <= 0 && !D.AvisoAnimo) { D.AvisoAnimo = true; D.Errores++; }
        if (D.Animo > 30) D.AvisoAnimo = false;

        if (!D.Durmiendo && D.Cacas.Count < 4 && rnd.NextDouble() < min / 90.0)
        {
            double cx = x + Ancho / 2 + (dir > 0 ? -45 : 20);
            D.Cacas.Add(cx); CrearCaca(cx); DecirIcono(Arte.IAlerta, 25);
        }
        if (D.Cacas.Count == 0) D.MinCacaSucia = 0; else if (!ausente) D.MinCacaSucia += min;
        if (!D.Enfermo && !ausente && ((D.MinCacaSucia > 60 && rnd.NextDouble() < 0.03 * min) || (D.Hambre <= 0 && rnd.NextDouble() < 0.01 * min)))
        { D.Enfermo = true; D.MinEnfermo = 0; Decir("Me siento mal...", 60); }
        if (D.Enfermo && !ausente) { D.MinEnfermo += min; if (D.MinEnfermo >= 120) { D.Errores++; D.MinEnfermo = 0; } }

        if (!D.Durmiendo && t > burbujaHasta)
        {
            if (D.Enfermo) { DecirIcono(Arte.IEnfermo, 50); Brotar(rnd.Next(2) == 0 ? Arte.ORemolinoEnfermo : Arte.OTermometro, -1, Ancho / 2 - 50, Alto - img.Height, 0.1, -0.4, 40); }
            else if (D.Hambre < 25) DecirIcono(Arte.ICarne, 50);
            else if (D.Animo < 25)
            {
                DecirIcono(Arte.ITriste, 40);
                // A veces hace berrinche: patalea con la marca de enojo.
                if (estado == Estado.Quieto && rnd.Next(3) == 0 && Arte.Tiene(D.Id + "_acciones"))
                { Pose(D.Id + "_acciones", 6, 30, true); Brotar(Arte.OEnojo, -1, Ancho / 2 + dir * 18, Alto - img.Height - 6, 0, -0.4, 30); }
            }
            else if (rnd.Next(12) == 0) DecirIcono(rnd.Next(2) == 0 ? Arte.INota : Arte.IFeliz, 30);
        }
        // Frases de ánimo: más o menos cada 20 minutos que estás en la PC. A los 90 minutos seguidos, te pide descansar.
        if (ausente) minutosSeguidos = 0; else minutosSeguidos++;
        bool puedeHablar = Ajustes.Frases && !ausente && !D.Durmiendo && t > burbujaHasta && !MenuAbierto && !EnBatalla && estado != Estado.Corriendo;
        if (puedeHablar && minutosSeguidos >= 90) { minutosSeguidos = 0; Animarte(false, "Llevas un buen rato: estírate y toma agua"); }
        else if (puedeHablar && rnd.NextDouble() < min / 20.0) Animarte(false, null);
        // Más o menos una vez por hora (si estás en la PC y es de día) llega una Pixbeast salvaje y se arma la pelea.
        // El dado es de 1 en 30 y no de 1 en 60 porque los minutos de descanso no cuentan.
        if (Ajustes.Peleas && !ausente && !EsDeNoche() && !Descansando && rnd.NextDouble() < min / 30.0) EmpezarPelea(false);
        RevisarEvolucion();
        Guardar();
        Actualizador.Revisar(this, false);
        if (Actualizador.Pendiente != null) InstalarActualizacion();
    }

    // Resultado de buscar: si la activaste hace un momento, te dice qué encontró; si no, solo queda en log.txt.
    public void TrasBuscar(string res, bool ahora)
    {
        if (Actualizador.Pendiente != null) { if (ahora) Decir("¡Hay versión nueva! Me actualizo en un momento", 90); InstalarActualizacion(); return; }
        if (!ahora) return;
        Decir(res.StartsWith("al día") ? "Estoy al día" : res.StartsWith("error") ? "No pude revisar: sin internet?" : "No hay versión firmada nueva", 80);
    }

    // Instala cuando está libre (sin pelea, carrera ni ventanas abiertas) y se reinicia en la versión nueva.
    void InstalarActualizacion()
    {
        if (Actualizador.Pendiente == null || EnBatalla || MenuAbierto || PeleaEscritorio.Actual != null || estado == Estado.Corriendo) return;
        string err = Actualizador.Instalar(Actualizador.Pendiente, Dir);
        Actualizador.Pendiente = null;
        if (err != null) { Log("error: actualización: " + err); return; }
        Log("actualización: instalada la " + Actualizador.VersionPendiente + "; reinicio");
        // Si se instaló con Pixbeast-Setup.exe, "Agregar o quitar programas" también muestra la versión nueva.
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Pixbeast", true))
                if (k != null && string.Equals(((k.GetValue("InstallLocation") as string) ?? "").TrimEnd('\\'), Dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    k.SetValue("DisplayVersion", Actualizador.VersionPendiente.TrimStart('v'));
        }
        catch { }
        Actualizador.Reiniciar = true;
        Apagar();
    }

    static bool EsDeNoche() { int h = DateTime.Now.Hour; return h >= 23 || h < 7; }

    void RevisarEvolucion()
    {
        // Espera a que estés presente y la veas: no evoluciona oculta ni mientras no estás.
        if (estado == Estado.Evolucionando || estado == Estado.Eclosion || EnBatalla || MenuAbierto || oculta || arrastrando || altura > 0 || Win.InactivoMs() > 5 * 60 * 1000) return;
        var e = D.Esp;
        if (e.Etapa >= 5 || (e.Etapa == 4 && e.Rama == "malo")) return;
        if ((DateTime.Now - D.UltimaEvo).TotalHours < Datos.HorasEtapa[e.Etapa] || D.Victorias < Datos.VictoriasEtapa[e.Etapa]) return;
        string rama = e.Etapa == 2 ? (D.Errores <= 3 ? "bueno" : "malo") : (e.Etapa >= 3 ? e.Rama : null);
        evoDestino = Especie.Buscar(e.Linea, e.Etapa + 1, rama);
        if (evoDestino == null) return;
        D.Durmiendo = false;
        estado = e.Etapa == 0 ? Estado.Eclosion : Estado.Evolucionando;
        tEstado = 0;
        if (e.Etapa == 0) Decir("¡Se mueve!", 30); else { DecirIcono(Arte.IBrillo, 40); Brotar(Arte.OOrbe, -1, Ancho / 2 - 14, Alto - img.Height - 30, 0, 0.3, 70); }
    }

    void TerminarEvolucion()
    {
        var antes = D.Esp;
        D.Id = evoDestino.Id;
        D.UltimaEvo = DateTime.Now;
        if (evoDestino.Etapa <= 3) D.Errores = 0;
        if (evoDestino.Etapa >= 3) D.Victorias = 0;   // cada salto desde adulto pide victorias nuevas
        D.Animo = Datos.Lim(D.Animo + 20);
        D.Anotar(D.Id);
        Festejar(evoDestino.Etapa >= 5 ? Arte.OMedalla : -1);
        siesta = false;
        estado = Estado.Saltando; tEstado = 0;
        string quien = string.IsNullOrEmpty(D.Apodo) ? antes.Nombre : D.Apodo;
        Decir(antes.Etapa == 0 ? "¡Nació " + D.Nombre + "!" : "¡" + quien + " evolucionó a " + D.Esp.Nombre + "!", 90);
        Arte.Olvidar(D.Id);
        Guardar();
        Despues(3000, Win.Adelgazar);
    }

    // ------------------------------------------------------------ animación (cada 70 ms)
    // Hoja normal:   0-1 reposo, 2-3 caminar, 4 preparar ataque, 5 golpe, 6 herido, 7 dormido.
    // Huevo:         0-1 reposo, 2-3 se mece, 4-5 grietas, 6 se abre, 7 cáscaras.
    // _reposo:       0-1 sentada, 2 bostezo, 3 estirarse, 4-5 baile, 6 colgando, 7 aplastada.
    //   (huevo:      0-1 se inclina, 2 brinco, 3 gira, 4-5 se menea, 6 colgando, 7 aplastado)
    // _acciones:     0-1 comer, 2 agazaparse, 3 salto, 4 estornudo, 5 saludo, 6 enojo, 7 susto.
    // Si una hoja _reposo o _acciones no existe, usa los cuadros de la hoja normal.
    void Animar()
    {
        t++; tEstado++;
        if ((MenuAbierto || EnBatalla) && (estado == Estado.Caminando || estado == Estado.Persiguiendo || estado == Estado.Bailando || estado == Estado.Sentado || estado == Estado.Corriendo)) { estado = altura > 0 ? Estado.Cayendo : Estado.Quieto; vy = 0; }   // si iba en el aire, cae

        Especie e = D.Esp;
        bool huevo = e.Etapa == 0;
        string reposo = HojaDe("reposo"), acciones = HojaDe("acciones"), hoja = null;
        bool hayReposo = Arte.Tiene(reposo), hayAcciones = Arte.Tiene(acciones);
        int cuadro = 0, variante = D.Enfermo ? 2 : 0;
        double bob = 0, alza = 0;
        bool conAccesorio = false;
        var wa = SystemParameters.WorkArea;
        double arriba = Alto - img.Height;       // dónde empieza el sprite dentro de la ventana

        switch (estado)
        {
            case Estado.Quieto:
                if (huevo)
                {
                    if (hayReposo && t < trucoHasta)
                    {
                        hoja = reposo;
                        int k = 24 - (trucoHasta - t);
                        if (truco == 0) cuadro = (t / 4) % 2;
                        else if (truco == 1) { cuadro = 2; alza = Math.Sin(k / 24.0 * Math.PI) * 20; }
                        else if (truco == 2) { cuadro = (t / 3) % 2 == 0 ? 3 : 0; dir = (t / 3) % 2 == 0 ? 1 : -1; }
                        else cuadro = 4 + (t / 3) % 2;
                    }
                    else
                    {
                        cuadro = (t % 60 < 8) ? 2 + (t / 2) % 2 : (t / 10) % 2;
                        if (hayReposo && !MenuAbierto && rnd.Next(110) == 0)
                        {
                            truco = rnd.Next(4); trucoHasta = t + 24;
                            if (truco == 3) Brotar(Arte.OBrillo, Arte.OBrillo + 1, Ancho / 2 + 14, arriba + 6, 0.2, -0.6, 22);
                        }
                    }
                    break;
                }
                if (D.Durmiendo)
                {
                    cuadro = 7; bob = (t / 14) % 2;
                    if (t % 60 == 0) Brotar(Arte.OZz, -1, Ancho / 2 + dir * 14, arriba + 4, dir * 0.25, -0.5, 40);
                    // De noche, luciérnagas alrededor.
                    if (EsDeNoche() && rnd.Next(110) == 0)
                        Brotar(Arte.OLuciernaga, Arte.OLuciernaga + 1, rnd.Next((int)Ancho - 30), 10 + rnd.Next((int)(arriba + 20)), (rnd.NextDouble() - 0.5) * 0.8, (rnd.NextDouble() - 0.5) * 0.4, 90);
                    break;
                }
                cuadro = (t / 8) % 2;
                MirarCursor();
                if (!MenuAbierto && !EnBatalla && rnd.Next(D.Enfermo || D.Energia < 20 ? 140 : 45) == 0) Elegir(hayReposo, hayAcciones);
                break;
            case Estado.Caminando:
                cuadro = 2 + (t / 3) % 2;
                Avanzar(D.Animo < 25 || D.Hambre < 20 ? 1.2 : (e.Etapa >= 3 ? 2.6 : 2));
                if (--pasos <= 0) estado = Estado.Quieto;
                break;
            case Estado.Sentado:
                hoja = reposo; cuadro = (t / 12) % 2;
                MirarCursor();
                if (tEstado >= duracion) { if (D.Energia < 60 && rnd.Next(2) == 0) { estado = Estado.Bostezando; tEstado = 0; } else estado = Estado.Quieto; }
                break;
            case Estado.Bostezando:
                hoja = reposo; cuadro = tEstado < 22 ? 2 : 3;
                if (tEstado >= 38) estado = Estado.Quieto;
                break;
            case Estado.Bailando:
                hoja = reposo; cuadro = 4 + (t / 5) % 2; bob = (t / 5) % 2;
                if (tEstado % 14 == 1) Brotar(rnd.Next(2) == 0 ? Arte.ONota : Arte.ONotas, -1, Ancho / 2 + (rnd.Next(2) == 0 ? -40 : 20), arriba + 2, (rnd.NextDouble() - 0.5) * 0.8, -1.0, 30);
                if (tEstado >= duracion) estado = Estado.Quieto;
                break;
            case Estado.Persiguiendo:
                // Una mariposa revolotea delante y la sigue; al final salta a atraparla y se escapa.
                cuadro = 2 + (t / 3) % 2;
                if (rnd.Next(80) == 0) dir = -dir;
                Avanzar(2.4);
                conAccesorio = true;
                accesorio.Source = Arte.Objeto(Arte.OMariposa + (t / 3) % 2);
                Canvas.SetLeft(accesorio, Ancho / 2 + dir * 46 + Math.Sin(t / 6.0) * 8 - accesorio.Width / 2);
                Canvas.SetTop(accesorio, arriba - 4 + Math.Sin(t / 4.0) * 10);
                if (tEstado >= duracion)
                {
                    Brotar(Arte.OMariposa, Arte.OMariposa + 1, Ancho / 2 + dir * 46 - accesorio.Width / 2, arriba - 4, dir * 1.4, -2.2, 40);
                    estado = Estado.Saltando; tEstado = 0;
                }
                break;
            case Estado.Comiendo:
                if (hayAcciones) { hoja = acciones; cuadro = (t / 4) % 2; }
                else cuadro = (t / 2) % 2 == 0 ? 0 : 5;
                conAccesorio = true;
                accesorio.Source = Arte.Objeto(golosina ? (tEstado < 18 ? Arte.OGalleta : Arte.OManzana) : (tEstado < 20 ? Arte.OPlato : Arte.OPlatoVacio));
                Canvas.SetLeft(accesorio, Ancho / 2 + dir * 44 - accesorio.Width / 2);
                Canvas.SetTop(accesorio, Alto - accesorio.Height);
                if (tEstado > 36) { estado = Estado.Quieto; Brotar(Arte.OCorazon, -1, Ancho / 2 + dir * 10, arriba, 0, -1, 24); }
                break;
            case Estado.Jugando:
            {
                // La pelota rebota delante; salta cuando baja.
                double fase = tEstado / 7.0, h = Math.Abs(Math.Sin(fase)) * 46;
                conAccesorio = true;
                accesorio.Source = Arte.Objeto(h < 6 ? Arte.OPelotaPlana : Arte.OPelota + (t / 3) % 2);
                Canvas.SetLeft(accesorio, Ancho / 2 + dir * (48 + Math.Sin(fase * 0.5) * 6) - accesorio.Width / 2);
                Canvas.SetTop(accesorio, Alto - accesorio.Height - h);
                bool brinca = h < 16;
                if (hayAcciones) { hoja = acciones; cuadro = brinca ? 3 : 2; }
                else cuadro = brinca ? 5 : 4;
                if (brinca) alza = 10;
                if (tEstado >= 56)
                {
                    estado = Estado.Saltando; tEstado = 0;
                    Brotar(Arte.OCorazon, -1, Ancho / 2 - 30, arriba, -0.4, -1.1, 28);
                    Brotar(Arte.OCorazon, -1, Ancho / 2 + 10, arriba - 6, 0.4, -1.3, 28);
                }
                break;
            }
            case Estado.Saltando:
                if (hayAcciones && !huevo) { hoja = acciones; cuadro = (tEstado % 10) < 5 ? 2 : 3; }
                else cuadro = (tEstado % 10) < 5 ? 4 : 5;
                if (huevo) cuadro = (t / 2) % 2;
                salto = Math.Sin((tEstado % 10) / 10.0 * Math.PI) * 22;
                if (tEstado >= 30) { estado = Estado.Quieto; salto = 0; }
                break;
            case Estado.Colgando:
            {
                // Sigue al cursor, colgando del pellejo.
                var c = Win.Cursor();
                if (c.X - cursorAntes > 2) dir = 1; else if (c.X - cursorAntes < -2) dir = -1;
                cursorAntes = c.X;
                x = Math.Max(wa.Left - 30, Math.Min(wa.Right - Ancho + 30, c.X - Ancho / 2));
                double suelo = wa.Bottom - Alto + 4;
                altura = Math.Max(0, Math.Min(suelo - wa.Top + arriba, suelo - (c.Y - arriba - 6)));
                hoja = hayReposo ? reposo : null; cuadro = hayReposo ? 6 : (huevo ? 2 + (t / 2) % 2 : 6);
                break;
            }
            case Estado.Cayendo:
                vy += 1.4; altura -= vy;
                hoja = hayReposo ? reposo : null; cuadro = hayReposo ? 6 : (huevo ? 0 : 6);
                if (altura <= 0)
                {
                    altura = 0;
                    caidaFuerte = vy > 11;
                    Brotar(caidaFuerte ? Arte.OPolvoGrande : Arte.OPolvo, -1, Ancho / 2 - 50, Alto - 26, -0.6, -0.3, 16);
                    Brotar(caidaFuerte ? Arte.OPolvoGrande : Arte.OPolvo, -1, Ancho / 2 + 22, Alto - 26, 0.6, -0.3, 16);
                    vy = 0;
                    if (caidaFuerte) { estado = Estado.Aplastado; tEstado = 0; duracion = 24; }
                    else estado = Estado.Quieto;
                }
                break;
            case Estado.Aplastado:
                hoja = hayReposo ? reposo : null; cuadro = hayReposo ? 7 : (huevo ? 0 : 6);
                if (tEstado >= duracion)
                {
                    estado = Estado.Quieto;
                    if (!huevo && hayAcciones) Pose(acciones, 7, 22, true);   // del susto, tiembla
                    if (!huevo) Brotar(Arte.OSudor, -1, Ancho / 2 + dir * 22, arriba, dir * 0.3, -0.6, 22);
                }
                break;
            case Estado.Limpiando:
                // Barre con la escoba delante y salen burbujas.
                if (huevo) cuadro = (t / 4) % 2; else cuadro = (t / 3) % 2 == 0 ? 0 : 1;
                conAccesorio = true;
                accesorio.Source = Arte.Objeto(Arte.OEscoba + (t / 3) % 2);
                Canvas.SetLeft(accesorio, Ancho / 2 + dir * 44 - accesorio.Width / 2 + ((t / 3) % 2) * 4);
                Canvas.SetTop(accesorio, Alto - accesorio.Height);
                if (tEstado % 7 == 1) Brotar(rnd.Next(2) == 0 ? Arte.OBurbuja : Arte.OBurbujaGrande, -1, Ancho / 2 + dir * 30 + rnd.Next(30) - 15, Alto - 30, (rnd.NextDouble() - 0.5) * 0.6, -1.0, 26);
                if (tEstado >= 30) { estado = Estado.Quieto; Brotar(Arte.OLimpio, -1, Ancho / 2 - 8, arriba, 0, -0.5, 20); }
                break;
            case Estado.Corriendo:
            {
                // Corre (o vuela) mirando a la derecha; los obstáculos llegan desde la derecha.
                dir = 1;
                string h; int c;
                if (aereo) PasoAire(out h, out c); else PasoTierra(out h, out c);
                hoja = h; cuadro = c;
                break;
            }
            case Estado.Pose:
                hoja = poseHoja; cuadro = poseCuadro;
                if (poseTiembla) bob = (t / 2) % 2;
                if (tEstado >= duracion) estado = Estado.Quieto;
                break;
            case Estado.Eclosion:
                cuadro = tEstado < 20 ? 2 + (tEstado / 2) % 2 : tEstado < 32 ? 4 : tEstado < 44 ? 5 : 6;
                if (tEstado >= 44 && (tEstado / 2) % 2 == 0) variante = 3;
                if (tEstado >= 56) TerminarEvolucion();
                break;
            case Estado.Evolucionando:
                int periodo = tEstado < 30 ? 6 : (tEstado < 55 ? 3 : 1);
                bool blanco = (tEstado / periodo) % 2 == 0;
                if (tEstado > 40 && !blanco) e = evoDestino;
                variante = blanco ? 3 : variante;
                cuadro = (t / 4) % 2;
                if (tEstado >= 75) TerminarEvolucion();
                break;
        }
        if (estado != Estado.Saltando) salto = 0;
        // Si algo la sacó de la carrera (la cargaste, abriste su menú...), se van los obstáculos.
        if (estado != Estado.Corriendo && (obsMuelle.Count > 0 || nubesMuelle.Count > 0)) TerminarMuelle(false);
        if (estado == Estado.Eclosion || estado == Estado.Evolucionando) { e = (estado == Estado.Evolucionando && tEstado > 40 && variante != 3) ? evoDestino : e; hoja = null; }

        var bmp = Arte.Recorte(hoja ?? e.Id, cuadro * 32, 0, 32, 32, variante);
        if (!ReferenceEquals(img.Source, bmp)) img.Source = bmp;
        voltear.ScaleX = dir < 0 ? -1 : 1;
        Canvas.SetLeft(img, (Ancho - img.Width) / 2);
        Canvas.SetTop(img, arriba - Arte.Px(bob * Fisicos) - salto - alza);
        var vis = conAccesorio ? Visibility.Visible : Visibility.Collapsed;
        if (accesorio.Visibility != vis) accesorio.Visibility = vis;
        MoverParticulas();

        if (burbuja.Visibility == Visibility.Visible)
        {
            if (t > burbujaHasta || estado == Estado.Colgando) burbuja.Visibility = Visibility.Collapsed;
            else
            {
                burbuja.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var bs = burbuja.DesiredSize;
                Canvas.SetLeft(burbuja, Math.Max(0, Math.Min(Ancho - bs.Width, (Ancho - bs.Width) / 2 + 12)));
                Canvas.SetTop(burbuja, Math.Max(0, Alto - img.Height * 0.8 - bs.Height - salto - alza));
            }
        }
        Colocar();
        if (t % 30 == 0) Win.RecogerBasura();   // cada ~2 s
    }

    // "<especie>_<sufijo>" sin armar el texto en cada cuadro (cada texto nuevo es basura que hace crecer la memoria).
    string idHojas;
    readonly Dictionary<string, string> nombresHoja = new Dictionary<string, string>();
    string HojaDe(string sufijo)
    {
        if (idHojas != D.Id) { idHojas = D.Id; nombresHoja.Clear(); }
        string n;
        if (!nombresHoja.TryGetValue(sufijo, out n)) nombresHoja[sufijo] = n = D.Id + "_" + sufijo;
        return n;
    }

    // Qué hace cuando se aburre de estar parada.
    void Elegir(bool hayReposo, bool hayAcciones)
    {
        int r = rnd.Next(100);
        tEstado = 0;
        if (D.Enfermo && hayAcciones && r < 30) { Pose(D.Id + "_acciones", 4, 14, false); return; }   // estornudo
        if (hayReposo && r < 20) { estado = Estado.Sentado; duracion = 80 + rnd.Next(160); return; }
        if (hayReposo && r < 28 && D.Energia < 70) { estado = Estado.Bostezando; return; }
        if (hayReposo && r < 36 && D.Animo >= 60 && !D.Enfermo) { estado = Estado.Bailando; duracion = 50 + rnd.Next(40); return; }
        if (r < 42 && D.Animo >= 40 && !D.Enfermo && !EsDeNoche() && Arte.Tiene("objetos"))
        { estado = Estado.Persiguiendo; duracion = 70 + rnd.Next(80); dir = rnd.Next(2) == 0 ? -1 : 1; return; }
        // A ratos se pone a correr en el muelle o a volar en las nubes: una o dos veces por hora, contando el descanso.
        if (r == 42 && CorrerEnMuelle(false, -1) == null) return;
        estado = Estado.Caminando; pasos = 25 + rnd.Next(90); dir = rnd.Next(2) == 0 ? -1 : 1;
    }

    void Avanzar(double vel)
    {
        var wa = SystemParameters.WorkArea;
        x += dir * vel;
        if (x < wa.Left - 30) { x = wa.Left - 30; dir = 1; }
        if (x > wa.Right - Ancho + 30) { x = wa.Right - Ancho + 30; dir = -1; }
    }

    // Voltea a ver el cursor cuando anda cerca.
    void MirarCursor()
    {
        if (t % 6 != 0) return;
        var c = Win.Cursor();
        double dx = c.X - (Left + Ancho / 2);
        if (Math.Abs(dx) > 25 && Math.Abs(dx) < 260 && c.Y > Top - 220) dir = dx > 0 ? 1 : -1;
    }

    void Pose(string hoja, int cuadro, int ticks, bool tiembla)
    {
        if (arrastrando) return;
        estado = Estado.Pose; tEstado = 0; poseHoja = hoja; poseCuadro = cuadro; duracion = ticks; poseTiembla = tiembla;
    }

    // Vuelve a quieta, salvo que la estés cargando o vaya cayendo.
    void Calmar() { if (estado != Estado.Colgando && estado != Estado.Cayendo) estado = Estado.Quieto; }

    void Soltar()
    {
        bool cargaba = arrastrando;
        apretado = false; arrastrando = false;
        if (img.IsMouseCaptured) img.ReleaseMouseCapture();
        if (cargaba) { estado = Estado.Cayendo; tEstado = 0; vy = 0; }
    }

    void Saludar()
    {
        if (arrastrando || D.Esp.Etapa == 0) return;
        if (Arte.Tiene(D.Id + "_acciones")) Pose(D.Id + "_acciones", 5, 32, false);
        else { estado = Estado.Saltando; tEstado = 0; }
        Brotar(Arte.OCorazon, -1, Ancho / 2 + dir * 16, Alto - img.Height - 4, dir * 0.3, -1.2, 28);
        if (Ajustes.Frases) Decir(regresos[rnd.Next(regresos.Length)], 70);
    }
    static readonly string[] regresos = { "¡Volviste! Qué gusto", "¡Hola de nuevo! ¡Ánimo!", "¡Aquí estás! A darle", "Te extrañé. ¡Vamos!" };

    // ------------------------------------------------------------ frases de ánimo
    static readonly string[] frasesAnimo = {
        "¡Ánimo!", "¡Lo haces muy bien!", "Enfócate, tú puedes", "Todo pasa", "¡Eres el mejor!",
        "¡Tú puedes con esto!", "Un paso a la vez", "Respira hondo", "Vas por buen camino", "Confía en ti",
        "Cada intento cuenta", "¡Échale ganas!", "Eres más fuerte de lo que crees", "Tu esfuerzo vale la pena",
        "Aquí estoy contigo", "Lo difícil también se termina", "Un error no te define", "Paso a pasito se llega lejos",
        "¡Qué bien trabajas!", "Ya casi, ¡sigue así!", "Me da gusto verte", "Hoy lo vas a lograr",
        "Si te cansas, descansa, pero no te rindas", "Eres capaz de mucho", "¡Vamos, campeón!", "Sonríe, lo haces bien" };
    readonly List<int> bolsaFrases = new List<int>();    // salen todas antes de repetir
    int minutosSeguidos;                                  // minutos seguidos que llevas en la PC

    string FraseDeAnimo()
    {
        // A veces, una según la hora.
        int h = DateTime.Now.Hour;
        if (rnd.Next(5) == 0)
        {
            if (h >= 6 && h < 12) return "¡Buenos días! Hoy sale bien";
            if (h >= 14 && h < 18) return "Ya vas a media tarde, ¡sigue así!";
            if (h >= 21 || h < 2) return "No te desveles mucho, mañana sigues";
        }
        if (bolsaFrases.Count == 0) for (int i = 0; i < frasesAnimo.Length; i++) bolsaFrases.Add(i);
        int k = rnd.Next(bolsaFrases.Count), f = bolsaFrases[k];
        bolsaFrases.RemoveAt(k);
        return frasesAnimo[f];
    }

    // Te dice una frase de ánimo (o la que se le pase), saluda con la mano y le sale un corazón.
    public string Animarte(bool pedida, string frase)
    {
        if (D.Esp.Etapa == 0) return "Todavía es un huevo.";
        if (oculta || peleando || EnBatalla) return "Ahora no puede.";
        Decir(frase ?? FraseDeAnimo(), 95);
        if (!arrastrando && (estado == Estado.Quieto || estado == Estado.Sentado || estado == Estado.Caminando))
        {
            if (Arte.Tiene(HojaDe("acciones")) && !D.Durmiendo) Pose(HojaDe("acciones"), 5, 30, false);
        }
        Brotar(Arte.OCorazon, -1, Ancho / 2 + dir * 16, Alto - img.Height - 4, dir * 0.3, -1.2, 28);
        return null;
    }

    // ------------------------------------------------------------ partículas (notas, corazones, polvo, luciérnagas)
    // Máximo 8 a la vez; cada una es una imagen de 16x16 de objetos.png que flota y se desvanece.
    void Brotar(int a, int b, double px, double py, double vx, double vy, int vida)
    {
        if (particulas.Count >= 8 || oculta || !Arte.Tiene(Arte.HojaObjeto(a))) return;
        var im = Arte.Imagen(Arte.Objeto(a), 2);
        im.IsHitTestVisible = false;
        var p = new Particula { I = im, X = px, Y = py, Vx = vx, Vy = vy, Max = vida, A = a, B = b };
        Canvas.SetLeft(im, px); Canvas.SetTop(im, py);
        lienzo.Children.Insert(lienzo.Children.IndexOf(burbuja), im);
        particulas.Add(p);
    }

    void MoverParticulas()
    {
        for (int i = particulas.Count - 1; i >= 0; i--)
        {
            var p = particulas[i];
            if (++p.Vida >= p.Max) { lienzo.Children.Remove(p.I); particulas.RemoveAt(i); continue; }
            p.X += p.Vx; p.Y += p.Vy;
            var bmp = Arte.Objeto(p.B >= 0 && (p.Vida / 4) % 2 == 1 ? p.B : p.A);
            if (!ReferenceEquals(p.I.Source, bmp)) p.I.Source = bmp;
            double op = Math.Min(1, (p.Max - p.Vida) / 8.0);
            if (p.I.Opacity != op) p.I.Opacity = op;
            Canvas.SetLeft(p.I, p.X); Canvas.SetTop(p.I, p.Y);
        }
    }

    void Colocar()
    {
        var wa = SystemParameters.WorkArea;
        double l = Math.Round(x), tp = Math.Round(wa.Bottom - Alto + 4 - altura);   // apoyada sobre el borde del muelle
        Win.Mover(this, hwnd, l, tp, ref ultL, ref ultT);
    }
    double ultL = double.NaN, ultT = double.NaN;

    // ------------------------------------------------------------ burbujas
    public void Decir(string texto, int ticks)
    {
        var tb = Arte.Texto(texto, 12, Arte.K);
        tb.MaxWidth = Ancho - 16; tb.TextWrapping = TextWrapping.Wrap; tb.TextAlignment = TextAlignment.Center;
        burbuja.Child = tb; burbuja.Visibility = Visibility.Visible; burbujaHasta = t + ticks;
    }

    public void DecirIcono(int icono, int ticks)
    {
        burbuja.Child = Arte.Imagen(Arte.Icono(icono), 2);
        burbuja.Visibility = Visibility.Visible; burbujaHasta = t + ticks;
    }

    // ------------------------------------------------------------ popó
    void CrearCaca(double cx)
    {
        var im = Arte.Imagen(Arte.Icono(Arte.ICaca), 2);
        var w = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
            ShowInTaskbar = false, Topmost = true, ResizeMode = ResizeMode.NoResize, Width = im.Width, Height = im.Height, ShowActivated = false,
            Opacity = Ajustes.Alfa
        };
        im.Cursor = Cursors.Hand; im.ToolTip = "Clic para limpiar";
        w.Content = im; w.Tag = cx;
        var wa = SystemParameters.WorkArea;
        w.Left = Math.Max(wa.Left, Math.Min(wa.Right - im.Width, cx)); w.Top = wa.Bottom - im.Height + 2;
        im.MouseLeftButtonUp += (s, e) => LimpiarUna(w);
        w.SourceInitialized += (s, e) => Win.SinFoco(w);
        ventanasCaca.Add(w);
        if (!oculta) w.Show();
    }

    // Si el muelle o la resolución cambian, las popós se reacomodan al nuevo borde.
    void RecolocarCacas()
    {
        var wa = SystemParameters.WorkArea;
        foreach (var w in ventanasCaca)
        {
            w.Left = Math.Max(wa.Left, Math.Min(wa.Right - w.Width, (double)w.Tag));
            w.Top = wa.Bottom - w.Height + 2;
        }
    }

    // ------------------------------------------------------------ equipo: reserva, intercambio y huevos
    public List<KeyValuePair<string, Datos>> Reserva()
    {
        var r = new List<KeyValuePair<string, Datos>>();
        try
        {
            if (Directory.Exists(DirReserva))
                foreach (var f in Directory.GetFiles(DirReserva, "*.txt"))
                {
                    var d = Datos.LeerArchivo(f);
                    if (d != null) r.Add(new KeyValuePair<string, Datos>(f, d));
                }
        }
        catch (Exception ex) { Log("error: no pude leer la reserva: " + ex.Message); }
        r.Sort((a, b) => b.Value.Nivel != a.Value.Nivel ? b.Value.Nivel.CompareTo(a.Value.Nivel) : b.Value.Esp.Etapa.CompareTo(a.Value.Esp.Etapa));
        return r;
    }

    // A la reserva va limpia y despierta; ahí no le da hambre ni envejece.
    // Guarda una mascota en la reserva (sin cacas, despierta) y devuelve el archivo. Si no puede, lanza la excepción
    // sin cambiar nada de la mascota en memoria.
    string GuardarEnReserva(Datos d)
    {
        Directory.CreateDirectory(DirReserva);
        var cacas = new List<double>(d.Cacas); double sucia = d.MinCacaSucia; bool dormia = d.Durmiendo; var oculto = d.OcultoHasta;
        d.Cacas.Clear(); d.MinCacaSucia = 0; d.Durmiendo = false; d.OcultoHasta = DateTime.MinValue;
        try
        {
            string r = Path.Combine(DirReserva, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + d.Id + ".txt");
            d.Guardar(r);
            return r;
        }
        finally { d.Cacas.Clear(); d.Cacas.AddRange(cacas); d.MinCacaSucia = sucia; d.Durmiendo = dormia; d.OcultoHasta = oculto; }
    }

    // Lo que estuvo guardada no cuenta: sus relojes de edad y evolución se corren ese tiempo.
    static void Descongelar(Datos d)
    {
        var pausa = DateTime.Now - d.Guardado;
        if (pausa.TotalSeconds > 0) { d.Nacio += pausa; d.UltimaEvo += pausa; }
        d.DespiertoHasta = DateTime.MinValue; d.OcultoHasta = DateTime.MinValue; d.Durmiendo = false;
    }

    // Pone otra mascota en pantalla. La colección (álbum) es de todo el equipo: se suma.
    void Poner(Datos nuevo, string saludo)
    {
        foreach (var a in D.Album) nuevo.Anotar(a);
        foreach (var w in ventanasCaca.ToArray()) w.Close();
        ventanasCaca.Clear();
        D = nuevo;
        estado = Estado.Quieto; siesta = false; tEstado = 0;
        Arte.Olvidar(D.Id);
        Decir(saludo, 60);
        Guardar();
        Despues(2000, Win.Adelgazar);
    }

    public string Intercambiar(string ruta)
    {
        var entra = Datos.LeerArchivo(ruta);
        if (entra == null) return "No pude leer esa mascota.";
        Descongelar(entra);
        Log(string.Format("intercambio: guarda {0} nivel {1}, saca {2} nivel {3}", D.Id, D.Nivel, entra.Id, entra.Nivel));
        // Todo queda en disco antes de borrar algo: si falla un paso, se deshace y no se pierde ninguna mascota.
        string sale;
        try { sale = GuardarEnReserva(D); }
        catch (Exception ex) { Log("error: intercambio, no pude guardar la que sale: " + ex.Message); return "No pude guardar a tu mascota en la reserva. No cambié nada."; }
        foreach (var a in D.Album) entra.Anotar(a);
        try { entra.Guardar(RutaDatos); }
        catch (Exception ex)
        {
            Log("error: intercambio, no pude guardar la que entra: " + ex.Message);
            try { File.Delete(sale); } catch { }
            return "No pude guardar el cambio. No cambié nada.";
        }
        Poner(entra, "¡Hola de nuevo!");
        try { File.Delete(ruta); } catch (Exception ex) { Log("error: no pude quitar de la reserva: " + ex.Message); }
        return null;
    }

    // Liberar no borra: la mueve a reserva\liberadas por si te arrepientes.
    public string Liberar(string ruta)
    {
        try
        {
            var dir = Path.Combine(DirReserva, "liberadas");
            Directory.CreateDirectory(dir);
            var destino = Path.Combine(dir, Path.GetFileName(ruta));
            if (File.Exists(destino)) destino = Path.Combine(dir, DateTime.Now.ToString("HHmmss_fff_") + Path.GetFileName(ruta));
            File.Move(ruta, destino);
            Log("liberada " + Path.GetFileName(ruta));
            return null;
        }
        catch (Exception ex) { Log("error: no pude liberar: " + ex.Message); return "No pude liberarla. Sigue en la reserva."; }
    }

    // Elegir entre 3 huevos. guardarActual = la mascota de ahora pasa a la reserva (desde la colección).
    public void PedirHuevo(bool guardarActual)
    {
        MenuAbierto = true;
        var lineas = Datos.TresLineas();
        bool elegido = false;
        var w = new ElegirHuevo(lineas, guardarActual, linea =>
        {
            elegido = true;
            Log(string.Format("huevo elegido: {0} (de {1})", linea, string.Join(", ", lineas)));
            HuevoElegido(linea, guardarActual);
        });
        w.Closed += (s, e) =>
        {
            MenuAbierto = false;
            // Primera vez: si cierras sin elegir, sale uno de los 3 al azar.
            if (!elegido && !guardarActual) Poner(Datos.NuevoHuevo(1, lineas[new Random().Next(lineas.Length)]), "¡Un huevo!");
            eligiendo = false;
            Vigilar();
        };
        w.Show(); w.Activate();
    }

    public void HuevoElegido(string linea, bool guardarActual)
    {
        int gen = guardarActual ? D.Generacion + 1 : 1;
        if (guardarActual)
            try { GuardarEnReserva(D); }
            catch (Exception ex) { Log("error: huevo nuevo, no pude guardar la actual: " + ex.Message); Decir("No pude guardarla en la reserva", 80); return; }
        Poner(Datos.NuevoHuevo(gen, linea), "¡Un huevo!");
    }

    // Prueba del equipo sin ventanas (corre en una copia de la carpeta: Mascota.exe --prueba-equipo).
    // Dibuja cada animación de reposo en vista_reposo.png (correr en una carpeta aparte: crea su propia partida).
    public static void ProbarReposo()
    {
        var m = new Mascota();
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        var fotos = new List<KeyValuePair<string, BitmapSource>>();
        Action<string, string, Estado, int, Action> foto = (titulo, id, est, ticks, prep) =>
        {
            foreach (var p in m.particulas) m.lienzo.Children.Remove(p.I);
            m.particulas.Clear();
            m.D.Id = id; m.D.Durmiendo = false; m.D.Enfermo = false; m.dir = 1; m.arrastrando = false;
            m.estado = est; m.tEstado = 0; m.duracion = 9999; m.altura = 0;
            if (prep != null) prep();
            for (int i = 0; i < ticks; i++) m.Animar();
            m.lienzo.Measure(new Size(Ancho, Alto)); m.lienzo.Arrange(new Rect(0, 0, Ancho, Alto)); m.lienzo.UpdateLayout();
            var rtb = new RenderTargetBitmap((int)Ancho, (int)Alto, 96, 96, PixelFormats.Pbgra32);
            var fondo = new Border { Width = Ancho, Height = Alto, Background = new SolidColorBrush(Arte.Hex("2B3A55")) };
            fondo.Measure(new Size(Ancho, Alto)); fondo.Arrange(new Rect(0, 0, Ancho, Alto));
            rtb.Render(fondo); rtb.Render(m.lienzo); rtb.Freeze();
            fotos.Add(new KeyValuePair<string, BitmapSource>(titulo + " (" + m.estado + ")", rtb));
        };
        string b = "brasa_2_brasito", a = "marea_2_aletin", h = "marea_0_huevo";
        foto("sentado", b, Estado.Sentado, 3, null);
        foto("bostezo", a, Estado.Bostezando, 10, null);
        foto("se estira", a, Estado.Bostezando, 26, null);
        foto("baile", b, Estado.Bailando, 20, null);
        foto("mariposa", a, Estado.Persiguiendo, 12, null);
        foto("come", b, Estado.Comiendo, 8, () => m.golosina = false);
        foto("plato vacío", b, Estado.Comiendo, 28, () => m.golosina = false);
        foto("galleta", a, Estado.Comiendo, 8, () => m.golosina = true);
        foto("pelota arriba", b, Estado.Jugando, 10, null);
        foto("pelota abajo", b, Estado.Jugando, 21, null);
        foto("colgando", a, Estado.Colgando, 2, () => m.arrastrando = true);
        foto("aplastado", b, Estado.Aplastado, 3, () => { m.duracion = 24; m.arrastrando = false; });
        foto("cae y aterriza", b, Estado.Cayendo, 16, () => m.altura = 150);
        foto("huevo brinca", h, Estado.Quieto, 1, () => { m.truco = 1; m.trucoHasta = m.t + 14; });
        foto("huevo gira", h, Estado.Quieto, 1, () => { m.truco = 2; m.trucoHasta = m.t + 14; });
        foto("huevo colgando", h, Estado.Colgando, 2, () => m.arrastrando = true);
        foto("dormida", b, Estado.Quieto, 1, () => { m.D.Durmiendo = true; m.t = 59; m.Brotar(Arte.OLuciernaga, Arte.OLuciernaga + 1, 20, 30, 0, 0, 90); });
        foto("pixi colgando", "brasa_1_pixi", Estado.Colgando, 2, () => m.arrastrando = true);
        foto("barre", "bosque_2_hojito", Estado.Limpiando, 9, null);
        foto("curada", "tormenta_2_voltin", Estado.Quieto, 4, () => m.Curar());
        foto("sube de nivel", "brasa_3_dracoryx", Estado.Saltando, 4, () => m.Festejar(Arte.OFlechaNivel));
        foto("estornudo", "marea_3_coralix", Estado.Pose, 2, () => { m.poseHoja = "marea_3_coralix_acciones"; m.poseCuadro = 4; });
        foto("saludo", "bosque_3_silvacorn", Estado.Pose, 2, () => { m.poseHoja = "bosque_3_silvacorn_acciones"; m.poseCuadro = 5; });
        foto("frase corta", "brasa_3_dracoryx", Estado.Quieto, 3, () => m.Animarte(true, "¡Eres el mejor!"));
        foto("frase larga", "brasa_3_dracoryx", Estado.Quieto, 3, () => m.Animarte(true, "Si te cansas, descansa, pero no te rindas"));
        foto("frase al azar", "marea_3_coralix", Estado.Quieto, 3, () => m.Animarte(true, null));

        var grid = new UniformGrid { Columns = 6, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos)
        {
            var sp = new StackPanel { Margin = new Thickness(4) };
            sp.Children.Add(new Image { Source = f.Value, Width = Ancho, Height = Alto });
            sp.Children.Add(Arte.Texto(f.Key, 11, Colors.White));
            grid.Children.Add(sp);
        }
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var r = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        r.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(r));
        using (var fs = File.Create(Path.Combine(Dir, "vista_reposo.png"))) enc.Save(fs);
        File.WriteAllText(Path.Combine(Dir, "prueba_reposo.txt"), "RAM " + (System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576) + " MB, partículas " + m.particulas.Count);
    }

    // Las pruebas que crean partidas necesitan una carpeta vacía (solo el exe, sprites\ y mascota.ico).
    static bool CarpetaLimpia(string salida)
    {
        if (!File.Exists(RutaDatos) && !File.Exists(RutaDatos + ".bak") && !File.Exists(RutaDatos + ".bak2") && !Directory.Exists(DirReserva)) return true;
        Fallas++;
        File.WriteAllText(Path.Combine(Dir, salida), "FALLA esta carpeta ya tiene partida (mascota.txt, sus respaldos o reserva\\): corre la prueba en una carpeta vacía con solo el exe, sprites\\ y mascota.ico.\r\n");
        return false;
    }

    static void Bombear(int ms)
    {
        var f = new DispatcherFrame();
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        tm.Tick += (s, e) => { tm.Stop(); f.Continue = false; };
        tm.Start(); Dispatcher.PushFrame(f);
    }

    // Partidas, respaldos, intercambio y cierres a medias (correr en una carpeta vacía: Pixbeast.exe --prueba-datos).
    // Deja prueba_datos.txt; el exe sale con código 1 si algo falla.
    public static void ProbarDatos()
    {
        var r = new List<string>();
        Action<bool, string> ok = (cond, que) => { if (!cond) Fallas++; r.Add((cond ? "OK    " : "FALLA ") + que); };
        if (!CarpetaLimpia("prueba_datos.txt")) return;
        var bf = BindingFlags.NonPublic | BindingFlags.Instance;
        try
        {
            string dir = Path.Combine(Dir, "prueba_datos"); Directory.CreateDirectory(dir);
            string o, p; Datos d;
            var buena = new Datos { Id = "marea_3_coralix", Nivel = 42 }; buena.Anotar(buena.Id);

            p = Path.Combine(dir, "falta.txt"); buena.Guardar(p + ".bak");
            d = Datos.Cargar(p, out o); ok(o == "respaldo" && d.Nivel == 42, "sin mascota.txt usa el respaldo (.bak)");
            p = Path.Combine(dir, "parcial.txt"); buena.Guardar(p + ".bak"); File.WriteAllText(p, "especie=marea_3_coralix\nnivel=roto\n");
            d = Datos.Cargar(p, out o); ok(o == "respaldo" && d.Nivel == 42, "un dato roto = usa el respaldo, no una partida a medias");
            p = Path.Combine(dir, "nan.txt"); buena.Guardar(p + ".bak"); File.WriteAllText(p, "especie=marea_3_coralix\nanimo=NaN\nenergia=Infinity\ncacas=NaN\n");
            d = Datos.Cargar(p, out o); ok(o == "respaldo", "NaN o infinito = usa el respaldo");
            p = Path.Combine(dir, "rangos.txt"); File.WriteAllText(p, "especie=marea_3_coralix\nnivel=-100\npeso=-10\nhambre=500\nxp=-5\nultimaEvo=9999-12-31T23:59:59\ncacas=5;6\n");
            d = Datos.Cargar(p, out o);
            bool sinError = true; try { d.Falta(); } catch { sinError = false; }
            ok(o == "principal-incompleto" && d.Nivel == 1 && d.Peso >= 1 && d.Hambre == 100 && d.Xp == 0 && d.UltimaEvo <= DateTime.Now.AddDays(1) && sinError,
                "valores fuera de rango se acomodan y una fecha extrema no truena");
            p = Path.Combine(dir, "bak2.txt"); buena.Guardar(p + ".bak2"); File.WriteAllText(p, "basura"); File.WriteAllText(p + ".bak", "especie=no_existe\n");
            d = Datos.Cargar(p, out o); ok(o == "respaldo2" && d.Nivel == 42, "si el .bak también está dañado usa el .bak2");
            p = Path.Combine(dir, "todo_mal.txt"); File.WriteAllText(p, "basura");
            d = Datos.Cargar(p, out o); ok(o == "dañado" && File.Exists(p + ".dañado"), "todo dañado: lo aparta (.dañado) antes de empezar de cero");
            p = Path.Combine(dir, "cortado.txt"); var buena2 = new Datos { Id = "marea_3_coralix", Nivel = 42, Victorias = 25 }; buena2.Anotar(buena2.Id); buena2.Guardar(p + ".bak"); File.WriteAllText(p, "especie=marea_3_coralix\n");
            d = Datos.Cargar(p, out o); ok(o == "respaldo" && d.Nivel == 42 && d.Victorias == 25, "un archivo cortado (le faltan datos) = usa el respaldo completo");
            p = Path.Combine(dir, "solo_cortado.txt"); File.WriteAllText(p, "especie=marea_3_coralix\nnivel=9\n");
            d = Datos.Cargar(p, out o); ok(o == "principal-incompleto" && d.Nivel == 9, "si solo hay un archivo cortado, se rescata lo que tiene");
            p = Path.Combine(dir, "sin_copia.txt"); File.WriteAllText(p, "basura"); Directory.CreateDirectory(p + ".dañado");
            d = Datos.Cargar(p, out o); ok(o == "dañado" && Directory.GetFiles(dir, "sin_copia.txt.*.dañado").Length == 1, "si no se puede apartar con el nombre de siempre, usa otro");

            // Respaldo: armar el zip, leerlo, recuperarlo en otra carpeta y no dejar pasar nombres raros.
            string rsA = Path.Combine(dir, "respaldo_a"), rsB = Path.Combine(dir, "respaldo_b"), rsZip = Path.Combine(dir, "respaldo.zip"), rsErr;
            Directory.CreateDirectory(Path.Combine(rsA, "reserva", "liberadas"));
            var rsMia = new Datos { Id = "brasa_4_aurodrake", Nivel = 14, Apodo = "Chispa" }; rsMia.Anotar(rsMia.Id); rsMia.Guardar(Path.Combine(rsA, "mascota.txt"));
            buena.Guardar(Path.Combine(rsA, "reserva", "20261208_120000_000_marea_3_coralix.txt"));
            buena.Guardar(Path.Combine(rsA, "reserva", "liberadas", "20261208_120001_000_marea_3_coralix.txt"));
            File.WriteAllText(Path.Combine(rsA, "ajustes.txt"), "tamano=5\nrecordVuelo=77\n");
            File.WriteAllText(Path.Combine(rsA, "log.txt"), "no va en el respaldo");
            rsErr = Respaldo.Crear(rsA, rsZip);
            Respaldo.Contenido rsCont = null;
            if (rsErr == null) rsCont = Respaldo.Leer(rsZip, out rsErr);
            ok(rsErr == null && rsCont != null && rsCont.Mascota.Nivel == 14 && rsCont.Mascota.Apodo == "Chispa" && rsCont.Reserva == 1 && rsCont.Archivos.Count == 4 && !rsCont.Archivos.ContainsKey("log.txt"),
                "el respaldo .zip lleva mascota, reserva, liberadas y ajustes (no el log) y se vuelve a leer" + (rsErr != null ? " (" + rsErr + ")" : ""));
            // Recuperar en una carpeta con otra partida: la de antes queda en antes_de_recuperar\<fecha>.
            Directory.CreateDirectory(Path.Combine(rsB, "reserva"));
            var rsOtra = new Datos { Id = "marea_2_aletin", Nivel = 3 }; rsOtra.Anotar(rsOtra.Id); rsOtra.Guardar(Path.Combine(rsB, "mascota.txt"));
            File.WriteAllText(Path.Combine(rsB, "reserva", "vieja.txt"), "x");
            rsErr = rsCont != null ? Respaldo.Aplicar(rsCont, rsB) : "sin respaldo";
            var rsYa = Datos.LeerArchivo(Path.Combine(rsB, "mascota.txt"));
            var rsApartes = Directory.Exists(Path.Combine(rsB, "antes_de_recuperar")) ? Directory.GetDirectories(Path.Combine(rsB, "antes_de_recuperar")) : new string[0];
            ok(rsErr == null && rsYa != null && rsYa.Nivel == 14 && File.ReadAllText(Path.Combine(rsB, "ajustes.txt")).Contains("recordVuelo=77")
                && File.Exists(Path.Combine(rsB, "reserva", "20261208_120000_000_marea_3_coralix.txt")) && !File.Exists(Path.Combine(rsB, "reserva", "vieja.txt"))
                && rsApartes.Length == 1 && Datos.LeerArchivo(Path.Combine(rsApartes[0], "mascota.txt")).Id == "marea_2_aletin" && File.Exists(Path.Combine(rsApartes[0], "reserva", "vieja.txt")),
                "recuperar pone la partida del respaldo y aparta la de antes en antes_de_recuperar" + (rsErr != null ? " (" + rsErr + ")" : ""));
            // Una carpeta de Pixbeast copiada a mano también sirve: se elige su mascota.txt.
            rsCont = Respaldo.Leer(Path.Combine(rsA, "mascota.txt"), out rsErr);
            ok(rsCont != null && rsCont.Mascota.Nivel == 14 && rsCont.Archivos.ContainsKey("reserva/liberadas/20261208_120001_000_marea_3_coralix.txt") && !rsCont.Archivos.ContainsKey("log.txt"),
                "también se recupera desde el mascota.txt de una carpeta copiada a mano");
            // Nombres raros dentro del zip (../, rutas absolutas, subcarpetas) se ignoran: nada se escribe fuera de la carpeta.
            string rsMalo = Path.Combine(dir, "malo.zip");
            using (var zz = ZipFile.Open(rsMalo, ZipArchiveMode.Create))
            {
                foreach (var nn in new[] { "../fuera.txt", "reserva/../../fuera2.txt", "C:/fuera3.txt", "reserva/sub/x.txt", "/fuera4.txt" })
                    using (var ww = new StreamWriter(zz.CreateEntry(nn).Open())) ww.Write("x");
                using (var ww = new StreamWriter(zz.CreateEntry("mascota.txt").Open())) ww.Write(File.ReadAllText(Path.Combine(rsA, "mascota.txt")));
            }
            rsCont = Respaldo.Leer(rsMalo, out rsErr);
            ok(rsCont != null && rsCont.Archivos.Count == 1 && rsCont.Archivos.ContainsKey("mascota.txt") && Respaldo.Aplicar(rsCont, rsB) == null
                && !File.Exists(Path.Combine(dir, "fuera.txt")) && !File.Exists(Path.Combine(dir, "fuera2.txt")) && !Directory.Exists(Path.Combine(rsB, "reserva", "sub")),
                "los nombres raros dentro del zip se ignoran (nada se escribe fuera de la carpeta)");
            ok(!Respaldo.Valido("../x.txt") && !Respaldo.Valido("reserva/../x.txt") && !Respaldo.Valido("C:/x.txt") && !Respaldo.Valido("reserva/a/b.txt") && !Respaldo.Valido("log.txt")
                && Respaldo.Valido("reserva/liberadas/a.txt") && Respaldo.Valido("mascota.txt.bak2"), "solo los nombres de una partida son válidos");
            string rsSin = Path.Combine(dir, "sin_mascota.zip"), rsDañada = Path.Combine(dir, "dañada.zip"), rsE1 = null, rsE2 = null;
            using (var zz = ZipFile.Open(rsSin, ZipArchiveMode.Create)) using (var ww = new StreamWriter(zz.CreateEntry("ajustes.txt").Open())) ww.Write("tamano=3");
            using (var zz = ZipFile.Open(rsDañada, ZipArchiveMode.Create)) using (var ww = new StreamWriter(zz.CreateEntry("mascota.txt").Open())) ww.Write("basura");
            ok(Respaldo.Leer(rsSin, out rsE1) == null && Respaldo.Leer(rsDañada, out rsE2) == null && Respaldo.Leer(Path.Combine(rsA, "log.txt"), out rsErr) == null,
                "un zip sin mascota, con la mascota dañada u otro archivo se rechaza (" + rsE1 + "; " + rsE2 + "; " + rsErr + ")");
            using (var rsa = Actualizador.NuevoRsa())
            {
                rsa.KeySize.ToString();
                string pub = rsa.ToXmlString(false);
                var paquete = Encoding.UTF8.GetBytes("Pixbeast 9.9 de prueba");
                var firma = rsa.SignData(paquete, "SHA256");
                ok(Actualizador.FirmaValida(paquete, firma, pub), "una firma buena se acepta");
                paquete[3] ^= 1;
                ok(!Actualizador.FirmaValida(paquete, firma, pub), "un zip cambiado después de firmar se rechaza");
                paquete[3] ^= 1;
                using (var otra = Actualizador.NuevoRsa())
                    ok(!Actualizador.FirmaValida(paquete, otra.SignData(paquete, "SHA256"), pub), "una firma de otra llave se rechaza");
                ok(!Actualizador.FirmaValida(paquete, firma, ""), "sin llave pública no se acepta nada");
            }
            ok(Actualizador.LeerVersion("v4.19") > new Version(4, 18, 0, 0) && Actualizador.LeerVersion("basura") == null, "lee el número de versión de GitHub");
            string inst = Path.Combine(dir, "instalada"), nueva = Path.Combine(dir, "nueva");
            Directory.CreateDirectory(Path.Combine(nueva, "sprites")); Directory.CreateDirectory(inst);
            File.WriteAllText(Path.Combine(inst, "Pixbeast.exe"), "vieja"); File.WriteAllText(Path.Combine(inst, "mascota.txt"), "mi partida");
            File.WriteAllText(Path.Combine(nueva, "Pixbeast.exe"), "nueva"); File.WriteAllText(Path.Combine(nueva, "sprites", "x.png"), "png");
            string ie = Actualizador.Instalar(nueva, inst);
            ok(ie == null && File.ReadAllText(Path.Combine(inst, "Pixbeast.exe")) == "nueva" && File.ReadAllText(Path.Combine(inst, "Pixbeast_anterior.exe")) == "vieja"
               && File.Exists(Path.Combine(inst, "sprites", "x.png")) && File.ReadAllText(Path.Combine(inst, "mascota.txt")) == "mi partida",
               "instalar deja la versión nueva, guarda la anterior y no toca la partida");
            p = Path.Combine(dir, "apodo.txt"); var conApodo = new Datos { Id = "marea_3_coralix", Apodo = Datos.LimpiarApodo("  Mi\r\nbicho=lindo  muy largo de verdad ") }; conApodo.Anotar(conApodo.Id); conApodo.Guardar(p);
            d = Datos.Cargar(p, out o); ok(o == "principal" && d.Apodo == conApodo.Apodo && d.Apodo != null && d.Apodo.Length <= Datos.MaxApodo && d.Apodo.IndexOf('\n') < 0 && d.Nombre == d.Apodo, "el apodo se limpia, se guarda y se lee igual (" + d.Apodo + ")");
            ok(Datos.LimpiarApodo("   ") == null && new Datos { Id = "marea_3_coralix" }.Nombre == "Corálix", "sin apodo se llama como su especie");
            p = Path.Combine(dir, "ida_vuelta.txt"); buena.Guardar(p);
            d = Datos.Cargar(p, out o); ok(o == "principal" && d.Id == buena.Id && d.Nivel == 42, "guardar y volver a leer da lo mismo");

            var m = new Mascota { sinVentanas = true };
            m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
            m.D = new Datos { Id = "brasa_3_dracoryx", Nivel = 7 }; m.D.Anotar(m.D.Id); m.Guardar();
            Directory.CreateDirectory(DirReserva);
            string entra = Path.Combine(DirReserva, "entra.txt");
            new Datos { Id = "marea_3_coralix", Nivel = 42 }.Guardar(entra);
            int enReserva = Directory.GetFiles(DirReserva, "*.txt").Length;
            Directory.CreateDirectory(RutaDatos + ".tmp");   // así falla el guardado de mascota.txt
            string res = m.Intercambiar(entra);
            Directory.Delete(RutaDatos + ".tmp");
            var disco = Datos.LeerArchivo(RutaDatos);
            ok(res != null && File.Exists(entra) && m.D.Id == "brasa_3_dracoryx" && disco != null && disco.Id == "brasa_3_dracoryx" && Directory.GetFiles(DirReserva, "*.txt").Length == enReserva,
                "si falla el guardado, el intercambio avisa y no pierde ninguna mascota");
            res = m.Intercambiar(entra);
            disco = Datos.LeerArchivo(RutaDatos);
            ok(res == null && !File.Exists(entra) && disco != null && disco.Id == "marea_3_coralix" && Directory.GetFiles(DirReserva, "*.txt").Length == enReserva,
                "intercambio normal: entra Corálix y Dracoryx queda en la reserva");

            var bd = new Datos { Id = "brasa_3_dracoryx", Nivel = 1, Energia = 100, Animo = 80 }; bd.Anotar(bd.Id);
            var bat = new Batalla(null, bd, new Random(5));
            double hp = bat.RivalHp; bat.ProbarTurno(0); bat.Close(); Bombear(1800);
            ok(bat.RivalHp == hp, "al cerrar la batalla se detienen los ataques pendientes");

            m.D = new Datos { Id = "brasa_3_dracoryx", Energia = 100, Hambre = 70, Animo = 70 }; m.D.Anotar(m.D.Id);
            int recAntes = Ajustes.Record; Ajustes.Record = 0;
            var c = new Carrera(m);
            typeof(Carrera).GetMethod("Empezar", bf).Invoke(c, null);
            typeof(Carrera).GetField("proximo", bf).SetValue(c, double.MaxValue);
            for (int i = 0; i < 500; i++) c.Paso();
            int pts = (int)typeof(Carrera).GetField("puntos", bf).GetValue(c);
            c.Close();
            ok(pts > 0 && Ajustes.Record == pts, "salir a media carrera cuenta ese intento (" + pts + " puntos)");
            Ajustes.Record = recAntes;

            Ajustes.Tamano = 3;
            var pe = new PeleaEscritorio(m, new Random(5), Especie.Todas["brasa_3_dracoryx"], Especie.Todas["marea_3_coralix"], true, true);
            pe.CambiarEscala(2);
            var zona = (Rect)typeof(PeleaEscritorio).GetField("wa", bf).GetValue(pe);
            ok(Math.Abs(zona.Width - pe.A.Zona.Width) < 0.5, "cambiar el tamaño a media pelea actualiza el área de la pelea");
            pe.Cortar("prueba");
            ok(PeleaEscritorio.Actual == null && pe.Terminada, "cortar la pelea (clic derecho) la termina");

            m.D = new Datos { Id = "brasa_3_dracoryx", Energia = 100 }; m.D.Anotar(m.D.Id);
            string vuelo = m.CorrerEnMuelle(true, 1);
            for (int i = 0; i < 3 && m.nubesMuelle.Count == 0; i++) m.Animar();
            int nubes = m.nubesMuelle.Count;
            m.MenuAbierto = true; m.Animar();
            ok(vuelo == null && nubes > 0 && m.nubesMuelle.Count == 0 && m.obsMuelle.Count == 0, "interrumpir un vuelo limpia las nubes (" + nubes + " antes)");
            m.MenuAbierto = false; m.estado = Estado.Quieto; m.altura = 0;
            string tierra = m.CorrerEnMuelle(true, 0);
            for (int i = 0; i < 3; i++) m.Animar();
            bool corria = m.estado == Estado.Corriendo;
            m.DetenerCarrera("prueba");
            ok(tierra == null && corria && m.estado != Estado.Corriendo && m.obsMuelle.Count == 0, "detener la carrera (clic derecho) la para y limpia los obstáculos (" + (tierra ?? "ok") + ", corría " + corria + ", estado " + m.estado + ")");

            // El descanso: después de una carrera o una pelea no empieza otra sola; si la pides tú, sí.
            Func<double> falta = () => (m.descansaHasta - DateTime.Now).TotalMinutes;
            Action libre = () => { m.estado = Estado.Quieto; m.altura = 0; m.descansaHasta = DateTime.MinValue; m.D.Energia = 100; };
            bool corrian = Ajustes.Correr; Ajustes.Correr = true;
            libre(); string sola = m.CorrerEnMuelle(false, 0); m.TerminarMuelle(true);
            double trasUna = falta(); string otraSola = m.CorrerEnMuelle(false, 0);
            ok(sola == null && trasUna > MinDescanso - 1 && trasUna <= MinDescanso && otraSola == "descansando", "al terminar una carrera sola descansa " + MinDescanso + " min antes de otra (" + (sola ?? "corrió") + ", luego " + (otraSola ?? "corrió") + ")");
            string aPedido = m.CorrerEnMuelle(true, 0); m.TerminarMuelle(false);
            ok(aPedido == null, "si la pides tú, corre aunque esté descansando");
            libre(); m.CorrerEnMuelle(false, 0); m.DetenerCarrera("clic derecho");
            double trasClic = falta(); m.Descansar(MinDescanso);
            ok(trasClic > MinPausa - 1 && falta() > MinPausa - 1, "si la detienes con clic derecho descansa " + MinPausa + " min, y un descanso corto no lo acorta");
            libre(); m.TrasPelea(false, false, false, 0);
            ok(m.CorrerEnMuelle(false, 0) == "descansando", "después de una pelea también descansa");
            m.descansaHasta = DateTime.Now.AddDays(3);
            ok(!m.Descansando, "atrasar el reloj de Windows no la deja descansando por días");
            Ajustes.Correr = corrian;
        }
        catch (Exception ex) { Fallas++; r.Add("FALLA la prueba tronó: " + ex.GetType().Name + ": " + ex.Message); }
        File.WriteAllLines(Path.Combine(Dir, "prueba_datos.txt"), r.ToArray());
    }

    public static void ProbarEquipo()
    {
        var r = new List<string>();
        Action<bool, string> ok = (cond, que) => { if (!cond) Fallas++; r.Add((cond ? "OK    " : "FALLA ") + que); };
        if (!CarpetaLimpia("prueba_equipo.txt")) return;
        var m = new Mascota();
        ok(m.origen == "nuevo", "sin partida = huevo a elegir");
        m.D.Album.Clear();
        m.HuevoElegido("marea", false);
        ok(m.D.Id == "marea_0_huevo" && File.Exists(RutaDatos), "elegir huevo Marea la primera vez");
        m.D.Id = "marea_2_aletin"; m.D.Nivel = 4; m.D.Anotar("marea_1_gotin"); m.D.Anotar("marea_2_aletin");
        m.HuevoElegido("brasa", true);
        var res = m.Reserva();
        ok(m.D.Id == "brasa_0_huevo" && res.Count == 1 && res[0].Value.Id == "marea_2_aletin" && res[0].Value.Nivel == 4, "huevo nuevo manda a Aletín Lv4 a la reserva");
        ok(m.D.Album.Contains("marea_2_aletin") && m.D.Album.Contains("brasa_0_huevo") && m.D.Album.Count == 4, "el álbum se conserva y suma (4)");
        // Simula que Aletín lleva 5 h en la reserva.
        var lineas = File.ReadAllLines(res[0].Key);
        for (int i = 0; i < lineas.Length; i++)
            if (lineas[i].StartsWith("guardado=")) lineas[i] = "guardado=" + DateTime.Now.AddHours(-5).ToString("s", CultureInfo.InvariantCulture);
        File.WriteAllLines(res[0].Key, lineas);
        var nacioAntes = Datos.LeerArchivo(res[0].Key).Nacio;
        m.Intercambiar(res[0].Key);
        res = m.Reserva();
        ok(m.D.Id == "marea_2_aletin" && res.Count == 1 && res[0].Value.Id == "brasa_0_huevo", "sacar a Aletín guarda el huevo Brasa");
        ok(Math.Abs((m.D.Nacio - nacioAntes).TotalHours - 5) < 0.05, "las 5 h en la reserva no cuentan para su edad");
        // El ícono junto al reloj se arma con la especie actual (huevo, la que sale de la reserva...).
        ok(Bandeja.Probar("brasa_0_huevo") && Bandeja.Probar(m.D.Id), "ícono de la bandeja para el huevo Brasa y para " + m.D.Id);
        ok(Bandeja.CrearIcono("no_existe", 16) == IntPtr.Zero, "sin sprite no hay ícono (usa el de siempre)");
        // El mismo camino de la copia normal: cambia el ícono al eclosionar, evolucionar y cambiar de mascota.
        string fallaBandeja = Bandeja.ProbarCambios(m, new[] { "brasa_0_huevo", "brasa_1_pixi", "brasa_2_brasito", "marea_2_aletin" });
        ok(fallaBandeja == null, "la bandeja cambia de ícono y destruye el viejo" + (fallaBandeja == null ? "" : " (" + fallaBandeja + ")"));
        m.D.Set = new List<string> { "marea:0", "brasa:1", "marea:1", "tormenta:3" };
        var set = m.D.SetActivo();
        ok(set.Count == 2 && set[0].Clave == "marea:0" && set[1].Clave == "marea:1", "el set ignora ataques no desbloqueados (" + string.Join(",", set.ConvertAll(x => x.Clave).ToArray()) + ")");
        m.Liberar(res[0].Key);
        ok(m.Reserva().Count == 0 && Directory.GetFiles(Path.Combine(DirReserva, "liberadas")).Length == 1, "liberar la mueve a reserva\\liberadas");
        m.Guardar();
        var leido = Datos.LeerArchivo(RutaDatos);
        ok(leido != null && leido.Id == "marea_2_aletin" && leido.Set.Count == 4 && leido.Album.Count == 4, "la partida (con set y álbum) se guarda y se vuelve a leer");
        File.WriteAllLines(Path.Combine(Dir, "prueba_equipo.txt"), r.ToArray());
    }

    void AbrirVentana(Window w)
    {
        MenuAbierto = true;
        w.Closed += (s, e) => { MenuAbierto = false; Dispatcher.BeginInvoke((Action)Win.Adelgazar, DispatcherPriority.ApplicationIdle); };
        w.Show(); if (!Midiendo) w.Activate();
    }
    public void AbrirColeccion() { AbrirVentana(new Coleccion(this, D, Reserva())); }
    public void AbrirAtaques() { AbrirVentana(new AtaquesVentana(this, D)); }
    public void AbrirNombre() { AbrirVentana(new PonerNombre(D, CambiarNombre)); }
    public void AbrirAjustes() { AbrirVentana(new AjustesVentana(this)); }

    // Respaldar: guarda la partida al momento y la empaqueta en un .zip donde tú digas. Devuelve null o el error.
    public string Respaldar(string destino)
    {
        if (!Guardar()) return "no pude guardar la partida de ahora";
        Ajustes.Guardar();
        string err = Respaldo.Crear(Dir, destino);
        Log(err == null ? "respaldo: guardado en " + Path.GetFileName(destino) : "error: respaldo: " + err);
        return err;
    }

    // Recuperar: pone la partida del respaldo (la de ahora queda en antes_de_recuperar\) y se vuelve a abrir.
    // Solo si está libre (sin pelea, carrera, resortera ni batalla), para que nada guarde encima a medio camino.
    public string Recuperar(Respaldo.Contenido c)
    {
        if (EnBatalla || PeleaEscritorio.Actual != null || Resortera.Actual != null || estado == Estado.Corriendo) return "Espera a que termine de jugar";
        Guardar();
        string err = Respaldo.Aplicar(c, Dir);
        if (err != null) { Log("error: recuperar respaldo: " + err); return "No pude recuperarlo: " + err; }
        Log(string.Format("respaldo: recuperado {0} nivel {1} desde {2}", c.Mascota.Id, c.Mascota.Nivel, c.Origen));
        recuperada = true;   // la partida nueva ya está en su lugar: cerrar no debe escribir la de antes encima
        Ajustes.Congelados = true;   // ni los ajustes (una carrera o un vuelo abiertos guardan su récord al cerrarse)
        Reabrir = true;
        Close();
        return null;
    }
    // Suave o pixel: se ve al momento (los cuadros se vuelven a armar con el estilo nuevo).
    public void CambiarEstilo(string estilo)
    {
        Ajustes.Estilo = estilo; Ajustes.Guardar();
        Arte.CambiarEstilo(estilo);
        Arte.Escalar(img); Arte.Escalar(accesorio);
        Animar();
        Log("estilo: " + estilo);
    }
    public void CambiarNombre(string nombre)
    {
        D.Apodo = Datos.LimpiarApodo(nombre);
        Log("nombre: " + (D.Apodo ?? "(el de su especie)"));
        Guardar();
        Decir("¡Me llamo " + D.Nombre + "!", 70);
    }
    public void CambiarSet(List<string> set) { D.Set = set; Guardar(); DecirIcono(Arte.IEspada, 30); }

    void LimpiarUna(Window w)
    {
        ventanasCaca.Remove(w); D.Cacas.Remove((double)w.Tag); w.Close();
        if (D.Cacas.Count == 0) D.MinCacaSucia = 0;
        DecirIcono(Arte.IBrillo, 20);
        Barrer();
        Guardar();
    }

    public void LimpiarTodo()
    {
        foreach (var w in ventanasCaca.ToArray()) w.Close();
        ventanasCaca.Clear(); D.Cacas.Clear(); D.MinCacaSucia = 0;
        DecirIcono(Arte.IBrillo, 30); Barrer(); Guardar();
    }

    void Barrer()
    {
        if (arrastrando || D.Durmiendo || estado == Estado.Evolucionando || estado == Estado.Eclosion || !Arte.Tiene("objetos2")) return;
        estado = Estado.Limpiando; tEstado = 0;
    }

    // Lluvia de festejo: confeti y lo que toque (trofeo, flecha de nivel, medalla).
    void Festejar(int premio)
    {
        double y = Alto - img.Height - 10;
        Brotar(Arte.OConfeti, Arte.OConfeti + 1, Ancho / 2 - 60, y, 0.5, -0.9, 34);
        Brotar(Arte.OConfeti + 1, Arte.OConfeti, Ancho / 2 + 30, y, -0.5, -1.0, 34);
        if (premio >= 0) Brotar(premio, -1, Ancho / 2 - 14, y - 6, 0, -0.8, 40);
    }

    // ------------------------------------------------------------ acciones del menú
    public string Comer()
    {
        if (D.Durmiendo) return "Está dormido...";
        if (D.Hambre >= 95) { D.Peso = Math.Min(99, D.Peso + 1); D.Animo = Datos.Lim(D.Animo - 3); Decir("¡Ya no puedo más!", 30); return null; }
        D.Hambre = Datos.Lim(D.Hambre + 25); D.Peso = Math.Min(99, D.Peso + 1);
        golosina = false; estado = Estado.Comiendo; tEstado = 0; DecirIcono(Arte.ICarne, 30); Guardar(); return null;
    }

    public string Golosina()
    {
        if (D.Durmiendo) return "Está dormido...";
        D.Animo = Datos.Lim(D.Animo + 20); D.Hambre = Datos.Lim(D.Hambre + 5); D.Peso = Math.Min(99, D.Peso + 2);
        golosina = true; estado = Estado.Comiendo; tEstado = 0; DecirIcono(Arte.IGolosina, 30); Guardar(); return null;
    }

    public string Jugar()
    {
        if (D.Durmiendo) return "Está dormido...";
        if (D.Energia < 10) return "Está muy cansado.";
        D.Animo = Datos.Lim(D.Animo + 15); D.Energia = Datos.Lim(D.Energia - 8); D.Hambre = Datos.Lim(D.Hambre - 5);
        if (D.Peso > 5 && rnd.Next(2) == 0) D.Peso--;
        estado = Arte.Tiene("objetos") ? Estado.Jugando : Estado.Saltando; tEstado = 0; DecirIcono(Arte.ICorazon, 30); Guardar(); return null;
    }

    public void Curar()
    {
        D.Enfermo = false; D.MinEnfermo = 0; Decir("¡Me siento mejor!", 35);
        double y = Alto - img.Height;
        Brotar(Arte.OPastilla, -1, Ancho / 2 + dir * 30, y + 10, -dir * 0.6, -0.2, 18);
        Brotar(Arte.OCruz, -1, Ancho / 2 - 40, y, 0, -0.7, 34);
        Brotar(Arte.OCorazonMas, -1, Ancho / 2 + 16, y - 4, 0.2, -0.9, 34);
        if (estado == Estado.Quieto) { estado = Estado.Saltando; tEstado = 0; }
        Guardar();
    }

    public void Luz()
    {
        siesta = false;
        if (D.Durmiendo) { D.Durmiendo = false; D.DespiertoHasta = DateTime.Now.AddMinutes(30); DecirIcono(Arte.ISol, 30); Brotar(Arte.OReloj, -1, Ancho / 2 + dir * 24, Alto - img.Height - 8, 0, -0.6, 26); }
        else { D.Durmiendo = true; D.DespiertoHasta = DateTime.MinValue; Calmar(); Brotar(Arte.OLuna, -1, Ancho / 2 - 50, Alto - img.Height - 6, 0, -0.4, 40); }
        Guardar();
    }

    public void Ocultar(int minutos) { D.OcultoHasta = DateTime.Now.AddMinutes(minutos); Guardar(); Vigilar(); }

    // ------------------------------------------------------------ desde el ícono de la bandeja
    public bool Escondida { get { return DateTime.Now < D.OcultoHasta; } }
    public void Mostrar() { D.OcultoHasta = DateTime.MinValue; Guardar(); Vigilar(); if (!oculta) DecirIcono(Arte.IFeliz, 40); }
    public void Apagar() { Log("apagada desde la bandeja"); Close(); }
    public void CambiarTamano(int fisicos)
    {
        Fisicos = Ajustes.Tamano = fisicos; Ajustes.Guardar();
        Log("tamaño: " + fisicos + (PeleaEscritorio.Actual != null ? " (en pelea)" : Resortera.Actual != null ? " (en la resortera)" : estado == Estado.Corriendo ? " (corriendo)" : ""));
        // La resortera se arma con el tamaño de cuando empezó: termina y tu mascota regresa con el tamaño nuevo.
        if (Resortera.Actual != null) Resortera.Actual.Terminar(true);
        // Si está peleando, el luchador (y todo lo de la pelea) cambia al momento.
        if (PeleaEscritorio.Actual != null) PeleaEscritorio.Actual.CambiarEscala(fisicos / 3.0);
        // Si está corriendo o volando, termina la carrera (los obstáculos y carriles eran del tamaño anterior); si iba arriba, cae.
        if (estado == Estado.Corriendo) { if (altura > 0) { estado = Estado.Cayendo; vy = 0; } TerminarMuelle(false); }
        AjustarMedidas();
        Animar();
    }

    // Transparencia: la mascota, sus cacas y la pelea en curso cambian al momento.
    public void CambiarOpacidad(int opacidad)
    {
        Ajustes.Opacidad = Math.Max(30, Math.Min(100, opacidad)); Ajustes.Guardar();
        Opacity = Ajustes.Alfa;
        foreach (var w in ventanasCaca) w.Opacity = Ajustes.Alfa;
        if (PeleaEscritorio.Actual != null) PeleaEscritorio.Actual.CambiarOpacidad(Ajustes.Alfa);
        if (Resortera.Actual != null) Resortera.Actual.CambiarOpacidad(Ajustes.Alfa);
    }

    // La ventana deja espacio alrededor del sprite para la burbuja y las partículas.
    void AjustarMedidas()
    {
        double l = Arte.Px(32 * Fisicos);
        Ancho = Math.Max(160, Math.Round(l + 64)); Alto = Math.Max(150, Math.Round(l + 54));
        Width = Ancho; Height = Alto;
        img.Width = img.Height = l;
        Colocar();
    }

    public void TrasBatalla(bool gano, bool huyo, int xp)
    {
        EnBatalla = false;
        if (huyo) D.Energia = Datos.Lim(D.Energia - 5);
        else if (gano)
        {
            D.Victorias++; D.Xp += xp; D.Animo = Datos.Lim(D.Animo + 10); D.Energia = Datos.Lim(D.Energia - 10); D.Hambre = Datos.Lim(D.Hambre - 8);
            bool subio = false;
            while (D.Xp >= D.XpParaSubir) { D.Xp -= D.XpParaSubir; D.Nivel++; subio = true; }
            if (subio) { Decir("¡Subí a nivel " + D.Nivel + "!", 60); Festejar(Arte.OFlechaNivel); } else { DecirIcono(Arte.ITrofeo, 35); Festejar(Arte.OTrofeo); }
            estado = Estado.Saltando; tEstado = 0;
        }
        else { D.Derrotas++; D.Animo = Datos.Lim(D.Animo - 15); D.Energia = Datos.Lim(D.Energia - 20); DecirIcono(Arte.ITriste, 40); }
        Guardar();
        Arte.Olvidar(D.Id);
        Dispatcher.BeginInvoke((Action)Win.Adelgazar, DispatcherPriority.ApplicationIdle);
    }

    public void AbrirMenu()
    {
        if (MenuAbierto || EnBatalla || estado == Estado.Evolucionando || estado == Estado.Eclosion) return;
        MenuAbierto = true;
        var m = new MenuMascota(this);
        m.Closed += (s, e) => { MenuAbierto = false; Dispatcher.BeginInvoke((Action)Win.Adelgazar, DispatcherPriority.ApplicationIdle); };
        var wa = SystemParameters.WorkArea;
        m.Loaded += (s, e) =>
        {
            double l = Left + Ancho / 2 - m.ActualWidth / 2;
            m.Left = Math.Max(wa.Left + 4, Math.Min(wa.Right - m.ActualWidth - 4, l));
            m.Top = Top + Alto - img.Height - m.ActualHeight - 8;
        };
        m.Show(); m.Activate();
    }

    public void AbrirBatalla()
    {
        EnBatalla = true; D.Durmiendo = false;
        var b = new Batalla(this, D, rnd);
        b.Show(); b.Activate();
    }

    // ------------------------------------------------------------ esconderse con juegos a pantalla completa
    bool cerrando;
    void Vigilar()
    {
        if (cerrando) return;
        // Alguien abrió Mascota.exe otra vez: que aparezca ya.
        if (SenalCerrar != null && SenalCerrar.WaitOne(0)) { Log("cerrada por el instalador"); Apagar(); return; }
        if (Senal != null && Senal.WaitOne(0)) { D.OcultoHasta = DateTime.MinValue; DecirIcono(Arte.IFeliz, 40); Guardar(); }
        // El ícono junto al reloj sigue a la especie actual (nace, evoluciona o cambias de mascota).
        if (bandeja != null) bandeja.Actualizar();
        // Volviste a la PC: se despierta de la siesta (de noche sigue dormida).
        if (siesta && Win.InactivoMs() < 5000)
        {
            siesta = false;
            if (!EsDeNoche()) { D.Durmiendo = false; DecirIcono(Arte.ISol, 30); Saludar(); }
        }
        bool ocultar = eligiendo || DateTime.Now < D.OcultoHasta || Win.HayPantallaCompleta(new WindowInteropHelper(this).Handle);
        // Un juego o video a pantalla completa corta la pelea en el escritorio.
        if (ocultar && PeleaEscritorio.Actual != null) PeleaEscritorio.Actual.Terminar(true);
        if (ocultar && Resortera.Actual != null) Resortera.Actual.Terminar(true);
        if (ocultar && estado == Estado.Corriendo) TerminarMuelle(false);
        if (ocultar != oculta)
        {
            oculta = ocultar;
            foreach (var w in ventanasCaca) { if (ocultar) w.Hide(); else w.Show(); }
        }
        // Oculta (o peleando con su luchador) no anima nada: cero CPU mientras juegas.
        bool yo = ocultar || peleando;
        var vis = yo ? Visibility.Hidden : Visibility.Visible;
        if (Visibility != vis) Visibility = vis;
        if (yo && anim.IsEnabled) anim.Stop(); else if (!yo && !anim.IsEnabled) anim.Start();
    }

    // ------------------------------------------------------------ pelea en el escritorio
    // Si es una adulta con hojas de pelea y está en forma, pelea ella; si no, mira cómo pelean dos salvajes.
    public string EmpezarPelea(bool pedida)
    {
        if (PeleaEscritorio.Actual != null) return "Ya hay una pelea.";
        // No se cruza con la carrera del muelle: la salvaje espera a otra vez; si tú pides el duelo, deja de correr.
        if (estado == Estado.Corriendo) { if (!pedida) return null; TerminarMuelle(false); }
        if (EnBatalla || oculta || eligiendo || arrastrando || altura > 0 || estado == Estado.Evolucionando || estado == Estado.Eclosion) return pedida ? "Ahora no puede." : null;
        if (!pedida && MenuAbierto) return null;
        var lista = Pelea.Luchadores();
        if (lista.Count < 2) return pedida ? "Faltan las hojas de pelea en sprites\\." : null;
        bool puede = D.Esp.Etapa >= 3 && Pelea.Puede(D.Id) && !D.Durmiendo && !D.Enfermo && D.Energia >= (pedida ? 20 : 30);
        if (pedida && D.Esp.Etapa >= 3 && Pelea.Puede(D.Id) && !puede)
            return D.Enfermo ? "Está enfermo: cúralo primero." : D.Durmiendo ? "Está dormido..." : "Muy cansado para pelear.";
        Especie a, b;
        if (puede)
        {
            a = D.Esp;
            lista.RemoveAll(e => e.Id == a.Id);
            b = lista[rnd.Next(lista.Count)];
        }
        else
        {
            a = lista[rnd.Next(lista.Count)];
            lista.Remove(a);
            b = lista[rnd.Next(lista.Count)];
        }
        Log(string.Format("pelea en el escritorio: {0} vs {1}{2}", a.Nombre, b.Nombre, puede ? " (la tuya)" : " (miras)"));
        if (puede)
        {
            EnBatalla = true; D.Durmiendo = false; peleando = true; estado = Estado.Quieto;
            burbuja.Visibility = Visibility.Collapsed;
            new PeleaEscritorio(this, rnd, a, b, true, false);
            Vigilar();
        }
        else
        {
            new PeleaEscritorio(this, rnd, a, b, false, false);
            if (D.Esp.Etapa > 0 && !D.Durmiendo)
            {
                DecirIcono(Arte.IAlerta, 40);
                if (Arte.Tiene(D.Id + "_acciones")) Pose(D.Id + "_acciones", 7, 30, true);
            }
        }
        return null;
    }

    public void TrasPelea(bool conMascota, bool gano, bool abortada, double xLuchador)
    {
        Descansar(MinDescanso);
        var wa = SystemParameters.WorkArea;
        if (conMascota)
        {
            peleando = false;
            x = Math.Max(wa.Left - 30, Math.Min(wa.Right - Ancho + 30, xLuchador - Ancho / 2));
            altura = 0; estado = Estado.Quieto;
            if (abortada) EnBatalla = false; else TrasBatalla(gano, false, 25);
            Vigilar(); Colocar();
        }
        else if (!abortada && D.Esp.Etapa > 0 && !D.Durmiendo && !EnBatalla) { DecirIcono(Arte.IFeliz, 30); estado = Estado.Saltando; tEstado = 0; }
        Log("pelea en el escritorio: " + (abortada ? "interrumpida" : conMascota ? (gano ? "ganó la tuya" : "perdió la tuya") : "terminó"));
        Arte.Olvidar(D.Id);
        Despues(2500, Win.Adelgazar);
    }

    // ------------------------------------------------------------ carreras solas: en el muelle y en las nubes
    // Tierra: corre en su lugar mirando a la derecha; los obstáculos llegan deslizándose desde la derecha y ella
    // los brinca (o los vuela, si su especie vuela). Aire: sube a las nubes y esquiva cambiando entre 3 carriles.
    public void DetenerCarrera(string por)
    {
        if (estado != Estado.Corriendo) return;
        Log("carrera sola: detenida por " + por);
        if (altura > 0) { estado = Estado.Cayendo; vy = 0; }
        TerminarMuelle(false);
        if (por == "clic derecho") Descansar(MinPausa);
    }

    public bool PuedeVolar { get { return D.Esp.Etapa > 0 && Arte.Tiene(D.Id + "_vuelo"); } }

    // modo: -1 al azar, 0 tierra, 1 aire.
    public string CorrerEnMuelle(bool pedida, int modo)
    {
        if (!pedida && !Ajustes.Correr) return "apagado";
        if (!pedida && Descansando) return "descansando";
        if (D.Esp.Etapa == 0) return "Todavía es un huevo.";
        if (D.Durmiendo) return "Está dormido...";
        if (D.Enfermo) return "Está enfermo: cúralo primero.";
        if (D.Energia < (pedida ? 10 : 30)) return "Muy cansado para correr.";
        if (EnBatalla || peleando || PeleaEscritorio.Actual != null) return "Está peleando.";
        if (MenuAbierto || oculta || arrastrando || altura > 0 || estado == Estado.Evolucionando || estado == Estado.Eclosion) return "Ahora no puede.";
        if (!Arte.Tiene("carrera")) return "Falta carrera.png en sprites\\.";
        if (modo == 1 && !PuedeVolar) return "Su especie no vuela.";
        if (estado == Estado.Corriendo) return null;
        aereo = modo == 1 || (modo == -1 && PuedeVolar && rnd.Next(2) == 0);
        estado = Estado.Corriendo; tEstado = 0; dir = 1;
        faltanObs = aereo ? 7 + rnd.Next(6) : 5 + rnd.Next(6);
        proxObs = aereo ? 6 : 8; proxNube = 0; faseAire = 0; carrilObj = 1;
        tropiezaHasta = 0; corrVy = 0; volando = false;
        DecirIcono(aereo ? Arte.ISol : Arte.IEstrella, 25);
        Log("carrera sola: " + (aereo ? "vuela en las nubes" : "corre en el muelle"));
        return null;
    }

    // Medidas de un obstáculo, en DIP: bordes izquierdo y derecho en la pantalla, y alturas sobre el muelle.
    double EscObs(ObsMuelle o) { return o.W.Lado / o.Px; }
    double IzqObs(ObsMuelle o) { return o.W.X - o.W.Lado / 2 + o.C.X * EscObs(o); }
    double DerObs(ObsMuelle o) { return IzqObs(o) + o.C.Width * EscObs(o); }
    double BaseObs(ObsMuelle o) { return SystemParameters.WorkArea.Bottom + 4 - (o.W.Y - o.W.Lado / 2 + (o.C.Y + o.C.Height) * EscObs(o)); }
    double TopeObs(ObsMuelle o) { return BaseObs(o) + o.C.Height * EscObs(o); }

    ObsMuelle CrearObs(BitmapSource[] cs, int px, int fis, int tipo, double xc, double yc, int dirObj)
    {
        var b = new Bala(cs, px, img.Width + 10, fis);
        b.Libre = true; b.Dir = dirObj; b.X = xc; b.Y = yc; b.Opacity = 0.05;   // aparece poco a poco
        var c = Carrera.Contorno(cs[0]);
        if (dirObj < 0) c = new Int32Rect(px - c.X - c.Width, c.Y, c.Width, c.Height);   // volteado: el contorno también
        var o = new ObsMuelle { W = b, Tipo = tipo, C = c, Px = px };
        b.Colocar();
        if (!sinVentanas) b.Show();
        obsMuelle.Add(o);
        return o;
    }

    // Tierra: pino chico, pino alto, arbusto, roca, tronco o dos piedras.
    void NuevoObsTierra(double cx)
    {
        var wa = SystemParameters.WorkArea;
        int[] tipos = { 0, 0, 1, 2, 3, 4, 5 };              // en tierra no hay pájaros
        int tipo = tipos[rnd.Next(tipos.Length)];
        var cs = new[] { Arte.Recorte("carrera", (tipo % 4) * 32, (tipo / 4) * 32, 32, 32, 0) };
        double lado = img.Width, suelo = wa.Bottom + 4;
        // Aparecen en el lado derecho del muelle (al 82 % de la pantalla) y avanzan hacia ella.
        double xi = Math.Max(cx + lado * 3, wa.Left + wa.Width * 0.82);
        var o = CrearObs(cs, 32, Fisicos, tipo, xi, suelo - lado / 2, 1);
        o.Tropieza = rnd.Next(14) == 0;
    }

    // Aire: una "ola" tapa 1 o 2 de los 3 carriles (nunca los 3) con pájaros, nubes de tormenta, bolas eléctricas,
    // rocas que giran o bolas de fuego.
    void NuevaOla(double cx, double crucero, double paso)
    {
        var wa = SystemParameters.WorkArea;
        double lado = img.Width, suelo = wa.Bottom + 4, xi = wa.Right + lado * 0.3;   // entran por el borde derecho
        int n = rnd.Next(100) < 40 ? 2 : 1, libre = rnd.Next(3), primero = rnd.Next(3);
        for (int k = 0; k < 3; k++)
        {
            int carril = (primero + k) % 3;
            if (n == 2 ? carril == libre : carril != primero) continue;
            bool rayos = Arte.Tiene("rayos_efectos");
            int tipo = 10 + rnd.Next(rayos ? 5 : 3);
            BitmapSource[] cs; int px = 16, fis = Fisicos * 2, dirObj = -1, giro = 0;
            if (tipo == 10) { cs = new[] { Arte.Recorte("carrera", 2 * 32, 32, 32, 32, 0), Arte.Recorte("carrera", 3 * 32, 32, 32, 32, 0) }; px = 32; fis = Fisicos; }
            else if (tipo == 11) { cs = new[] { Pelea.Prop("proyectiles", 16) }; giro = -3; }
            else if (tipo == 12) cs = new[] { Pelea.Prop("proyectiles", 0), Pelea.Prop("proyectiles", 1), Pelea.Prop("proyectiles", 2), Pelea.Prop("proyectiles", 3) };
            else if (tipo == 13) { cs = new[] { Pelea.Prop("rayos_efectos", 15) }; dirObj = 1; }
            else cs = new[] { Pelea.Prop("rayos_efectos", 0), Pelea.Prop("rayos_efectos", 1), Pelea.Prop("rayos_efectos", 2), Pelea.Prop("rayos_efectos", 3) };
            double alt = crucero + (carril - 1) * paso;
            var o = CrearObs(cs, px, fis, tipo, xi + rnd.Next(-10, 11), suelo - alt - lado / 2, dirObj);
            o.Carril = carril; o.W.GiroCada = giro;
        }
    }

    // Nubes de adorno que pasan más despacio (dan la sensación de ir volando alto).
    static BitmapSource nubeBmp;
    void NuevaNube(double cx, double crucero, double paso)
    {
        if (nubesMuelle.Count >= 4) return;
        if (nubeBmp == null)
        {
            // Nube de 24x24 (cabe en un cuadrado), dibujada con círculos: relleno blanco y borde azul claro.
            var px = new int[24 * 24];
            Func<int, int, bool> dentro = (i, j) =>
            {
                double[][] cs = { new double[] { 7, 14, 4.5 }, new double[] { 12, 11, 5.5 }, new double[] { 17, 13, 4.5 }, new double[] { 12, 15, 4 } };
                foreach (var q in cs) if ((i - q[0]) * (i - q[0]) + (j - q[1]) * (j - q[1]) <= q[2] * q[2]) return j <= 17;
                return false;
            };
            for (int j = 0; j < 24; j++) for (int i = 0; i < 24; i++)
            {
                if (!dentro(i, j)) continue;
                bool borde = !dentro(i - 1, j) || !dentro(i + 1, j) || !dentro(i, j - 1) || !dentro(i, j + 1);
                px[j * 24 + i] = borde ? unchecked((int)0xFFB8C8E8) : unchecked((int)0xFFF4F8FF);
            }
            nubeBmp = BitmapSource.Create(24, 24, 96, 96, PixelFormats.Bgra32, null, px, 24 * 4);
            nubeBmp.Freeze();
        }
        var wa = SystemParameters.WorkArea;
        var b = new Bala(new[] { nubeBmp }, 24, img.Width * 1.2, Fisicos);
        b.Libre = true; b.Opacity = 0.9 * Ajustes.Alfa;
        b.X = wa.Right + b.Lado / 2;
        b.Y = Math.Max(wa.Top + b.Lado / 2, wa.Bottom + 4 - (crucero + (rnd.NextDouble() * 2.8 - 1.5) * paso) - b.Lado / 2);
        b.Colocar();
        if (!sinVentanas) { b.Show(); Topmost = false; Topmost = true; }   // la mascota, por encima de las nubes
        nubesMuelle.Add(b);
    }

    // Mueve obstáculos y nubes hacia la izquierda; marca los que ya pasaron y quita los que se desvanecen.
    void MoverObs(double v, double cx, double lado)
    {
        var wa = SystemParameters.WorkArea;
        for (int i = obsMuelle.Count - 1; i >= 0; i--)
        {
            var o = obsMuelle[i];
            o.W.X -= v; o.W.Tic();
            if (!o.Paso && o.W.Opacity < Ajustes.Alfa) o.W.Opacity = Math.Min(Ajustes.Alfa, o.W.Opacity + 0.2);
            double der = DerObs(o);
            if (der < cx - lado * 0.3) o.Paso = true;
            if (o.Paso && der < cx - lado * 1.4) o.W.Opacity = Math.Max(0, o.W.Opacity - 0.15);
            if ((o.Paso && o.W.Opacity <= 0) || o.W.X + o.W.Lado / 2 < wa.Left - 20) { if (!sinVentanas) o.W.Close(); obsMuelle.RemoveAt(i); }
        }
        for (int i = nubesMuelle.Count - 1; i >= 0; i--)
        {
            var n = nubesMuelle[i];
            n.X -= v * 0.55; n.Tic();
            if (n.X + n.Lado / 2 < wa.Left - 20) { if (!sinVentanas) n.Close(); nubesMuelle.RemoveAt(i); }
        }
    }

    // ¿Se está encimando con alguno? (para la prueba; en tierra no cuenta cuando se tropieza a propósito)
    void ContarChoques(double cx, double lado)
    {
        double abajo = altura + 2, arriba = altura + lado * 0.8;
        foreach (var o in obsMuelle)
        {
            if (o.Alto || o.Tropieza || o.Paso) continue;
            if (!(DerObs(o) > cx - lado * 0.3 + 4 && IzqObs(o) < cx + lado * 0.3 - 4)) continue;
            if (!(abajo < TopeObs(o) - 3 && BaseObs(o) + 3 < arriba)) continue;
            ChoquesMuelle++;
            if (sinVentanas && !o.Choco)
            {
                o.Choco = true;
                DetalleChoques.Add(string.Format("   tipo {0} carril {1}: base {2:0} tope {3:0}, altura {4:0}, vy {5:0.0}, saltó {6}", o.Tipo, o.Carril, BaseObs(o), TopeObs(o), altura, corrVy, o.Salto));
            }
        }
    }

    // Lleva la mascota a su lugar de carrera (al 30 % del ancho de la pantalla) y a la altura pedida.
    // Devuelve true cuando ya llegó.
    bool IrALugar(double alturaMeta, double velX, double velY)
    {
        var wa = SystemParameters.WorkArea;
        double meta = wa.Left + wa.Width * 0.30 - Ancho / 2, dx = meta - x, dy = alturaMeta - altura;
        if (Math.Abs(dx) > 2) dir = dx > 0 ? 1 : -1;
        x += Math.Max(-velX, Math.Min(velX, dx));
        if (velY > 0) altura += Math.Max(-velY, Math.Min(velY, dy));
        return Math.Abs(meta - x) < 1 && (velY <= 0 || Math.Abs(alturaMeta - altura) < 1);
    }

    void PasoTierra(out string hoja, out int cuadro)
    {
        var e = D.Esp;
        string correr = HojaDe("correr"), vuelo = HojaDe("vuelo"), acciones = HojaDe("acciones");
        bool hc = Arte.Tiene(correr), hv = Arte.Tiene(vuelo);
        double cx = x + Ancho / 2, lado = img.Width;
        // Todo crece con el tamaño: velocidad, brinco y gravedad (en Normal al 125 % el sprite mide 76.8 DIP).
        double f = lado / 76.8, v = 9 * f;                    // DIP por tic
        if (faseAire == 0)
        {
            // Primero corre a su lugar, a la izquierda del muelle.
            hoja = hc ? correr : null; cuadro = hc ? (t / 2) % 4 : 2 + (t / 3) % 2;
            if (IrALugar(0, 12 * f, 0)) { faseAire = 1; dir = 1; }
            return;
        }
        // Separados para que aterrice antes del siguiente (su brinco más largo dura unos 48 tics).
        if (faltanObs > 0 && --proxObs <= 0) { NuevoObsTierra(cx); faltanObs--; proxObs = 52 + rnd.Next(40); }
        MoverObs(v, cx, lado);
        ObsMuelle cerca = null; double hueco = double.MaxValue;
        foreach (var o in obsMuelle)
        {
            if (o.Paso || o.Alto) continue;
            double g = IzqObs(o) - (cx + lado * 0.3);
            if (g < hueco) { hueco = g; cerca = o; }
        }
        if (cerca != null && altura <= 0 && t >= tropiezaHasta)
        {
            double tope = TopeObs(cerca), tramo = cerca.C.Width * EscObs(cerca) + lado * 0.6;
            bool grande = cerca.C.Height >= 22;
            if (cerca.Tropieza)
            {
                if (hueco < 0)
                {
                    tropiezaHasta = t + 18; cerca.Tropieza = false; cerca.Paso = true;
                    Brotar(Arte.OPolvo, -1, Ancho / 2, Alto - 26, -0.5, -0.3, 16);
                    Brotar(Arte.OSudor, -1, Ancho / 2 - 10, Alto - img.Height, 0.3, -0.6, 22);
                }
            }
            else
            {
                // Opciones {impulso, gravedad, vuela}: brinco, brinco alto o vuelo. Usa la primera que le alcance
                // para estar arriba del obstáculo desde que llega hasta que termina de pasar.
                double[][] ops = grande && hv ? new[] { new double[] { 12, 0.5, 1 }, new double[] { 16, 1.05, 0 }, new double[] { 19, 0.95, 0 } }
                                              : new[] { new double[] { 16, 1.05, 0 }, new double[] { 19, 0.95, 0 }, new double[] { 12, 0.5, hv ? 1 : 0 } };
                foreach (var op in ops)
                {
                    double vy0 = op[0] * f, g0 = op[1] * f, dA = vy0 * vy0 - 2 * g0 * (tope + 8), dB = vy0 * vy0 - 2 * g0 * (tope + 2);
                    if (dA < 0) continue;
                    double tSube = (vy0 - Math.Sqrt(dA)) / g0, tBaja = (vy0 + Math.Sqrt(dB)) / g0;
                    if (tBaja - tSube < tramo / v + 1) continue;          // no le alcanza el tiempo en el aire
                    if (hueco <= v * (tSube + 1.5)) { corrVy = vy0; corrG = g0; volando = op[2] > 0; altura = 0.1; SaltosMuelle++; cerca.Salto = true; }
                    break;
                }
            }
        }
        if (altura > 0)
        {
            altura += corrVy; corrVy -= corrG;
            if (altura <= 0) { altura = 0; corrVy = 0; volando = false; Brotar(Arte.OPolvo, -1, Ancho / 2 - 8, Alto - 26, -0.6, -0.3, 12); }
        }
        ContarChoques(cx, lado);
        hoja = null;
        if (t < tropiezaHasta) { hoja = hc ? correr : null; cuadro = hc ? 7 : 6; }
        else if (altura > 0)
        {
            if (volando) { hoja = vuelo; cuadro = (t / 2) % 4; }
            else if (hc) { hoja = correr; cuadro = corrVy > 0 ? 4 : 5; }
            else if (Arte.Tiene(acciones)) { hoja = acciones; cuadro = 3; }
            else cuadro = 5;
        }
        else if (hc) { hoja = correr; cuadro = (t / 2) % 4; }
        else cuadro = 2 + (t / 3) % 2;
        if (faltanObs == 0 && altura <= 0 && t >= tropiezaHasta && obsMuelle.Count == 0) TerminarMuelle(true);
    }

    void PasoAire(out string hoja, out int cuadro)
    {
        var wa = SystemParameters.WorkArea;
        double cx = x + Ancho / 2, lado = img.Width;
        double f = lado / 76.8, v = 9 * f;                    // todo crece con el tamaño
        double paso = lado * 1.05;                                            // separación entre carriles
        double crucero = Math.Max(paso * 1.5, wa.Height - 24 - lado - paso);  // carril de en medio: los 3 caben hasta arriba
        hoja = HojaDe("vuelo"); cuadro = (t / 2) % 4;
        if (faseAire == 0)
        {
            // Despega y vuela en diagonal a su lugar, arriba a la izquierda.
            cuadro = 6;
            if (--proxNube <= 0) { NuevaNube(cx, crucero, paso); proxNube = 14 + rnd.Next(20); }
            MoverObs(v, cx, lado);
            if (IrALugar(crucero, 12 * f, 12 * f)) { faseAire = 1; dir = 1; }
            return;
        }
        if (faseAire == 2)
        {
            // Baja al muelle.
            altura = Math.Max(0, altura - 10 * f); cuadro = 4;
            MoverObs(v, cx, lado);
            if (altura <= 0) { Brotar(Arte.OPolvo, -1, Ancho / 2 - 8, Alto - 26, -0.6, -0.3, 12); TerminarMuelle(true); }
            return;
        }
        // Olas separadas lo justo para cambiar dos carriles después de que pasa la anterior.
        double cambio = paso / 10;                                            // un carril cada 10 tics
        if (faltanObs > 0 && --proxObs <= 0) { NuevaOla(cx, crucero, paso); faltanObs--; proxObs = (int)(24 + (1.4 * lado + 60) / v) + rnd.Next(25); }
        if (--proxNube <= 0) { NuevaNube(cx, crucero, paso); proxNube = 18 + rnd.Next(28); }
        MoverObs(v, cx, lado);
        // ¿Qué carriles tapa la ola más cercana que todavía no pasa?
        double masCerca = double.MaxValue;
        foreach (var o in obsMuelle) if (!o.Paso) masCerca = Math.Min(masCerca, IzqObs(o) - (cx + lado * 0.3));
        var tapado = new bool[3];
        if (masCerca < v * 34)
            foreach (var o in obsMuelle) if (!o.Paso && IzqObs(o) - (cx + lado * 0.3) < masCerca + lado) tapado[o.Carril] = true;
        int actual = (int)Math.Round((altura - crucero) / paso) + 1;
        actual = Math.Max(0, Math.Min(2, actual));
        if (tapado[carrilObj])
        {
            int mejor = -1;
            for (int k = 0; k < 3; k++) if (!tapado[k] && (mejor < 0 || Math.Abs(k - actual) < Math.Abs(mejor - actual))) mejor = k;
            if (mejor >= 0) carrilObj = mejor;
        }
        double dif = crucero + (carrilObj - 1) * paso - altura;
        altura += Math.Max(-cambio, Math.Min(cambio, dif));
        if (dif > 3) cuadro = 6; else if (dif < -3) cuadro = 4;
        ContarChoques(cx, lado);
        if (faltanObs == 0 && obsMuelle.Count == 0) faseAire = 2;
    }

    void TerminarMuelle(bool completa)
    {
        Descansar(MinDescanso);
        foreach (var o in obsMuelle) if (!sinVentanas) o.W.Close();
        foreach (var n in nubesMuelle) if (!sinVentanas) n.Close();
        obsMuelle.Clear(); nubesMuelle.Clear();
        faltanObs = 0;
        if (estado == Estado.Corriendo) { estado = Estado.Quieto; altura = 0; }
        if (completa)
        {
            D.Animo = Datos.Lim(D.Animo + 5); D.Energia = Datos.Lim(D.Energia - 3);
            DecirIcono(Arte.IFeliz, 30);
            Brotar(Arte.OSudor, -1, Ancho / 2 + 10, Alto - img.Height, 0.3, -0.6, 22);
        }
        // Suelta las hojas de obstáculos y nubes, y devuelve a Windows la memoria que ya no usa.
        if (!sinVentanas) { Arte.Olvidar(D.Id); Despues(1500, Win.Adelgazar); }
    }

    // Las carreras solas sin ventanas: cuenta saltos y choques, y deja vista_muelle.png.
    // Corre en Grande y Gigante con la escala de Windows al 125 %, en tierra y en el aire.
    public static void ProbarMuelle(string especie)
    {
        Arte.Dpi = 1.25;
        var m = new Mascota { sinVentanas = true };
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        var r = new List<string>();
        var fotos = new List<BitmapSource>();
        var wa = SystemParameters.WorkArea;
        var ids = especie != null ? new[] { especie } : new[] { "brasa_3_dracoryx", "marea_3_coralix", "tormenta_3_truenox", "bosque_3_silvacorn", "marea_2_aletin", "brasa_1_pixi" };
        foreach (int tam in new[] { 4, 6 })
        {
            Fisicos = tam; m.AjustarMedidas();
            foreach (var id in ids)
                for (int modo = 0; modo < 2; modo++)
                {
                    m.D.Id = id; m.D.Energia = 100; m.D.Durmiendo = false; m.D.Enfermo = false;
                    m.estado = Estado.Quieto; m.altura = 0; m.ChoquesMuelle = 0; m.SaltosMuelle = 0;
                    if (modo == 1 && !m.PuedeVolar) continue;
                    var problema = m.CorrerEnMuelle(true, modo);
                    if (problema != null) { Fallas++; r.Add("FALLA " + id + ": " + problema); continue; }
                    m.faltanObs = 12;
                    int k = 0, fotosAntes = fotos.Count;
                    for (; k < 4000 && m.estado == Estado.Corriendo; k++)
                    {
                        foreach (var o in m.obsMuelle) o.Tropieza = false;   // en la prueba no se tropieza: se miden los saltos
                        int antes = m.ChoquesMuelle;
                        m.Animar();
                        bool hayAlgo = m.obsMuelle.Count > 0 && (modo == 1 || m.altura > 0);
                        if ((hayAlgo && k % 23 == 0 && fotos.Count - fotosAntes < 3 || m.ChoquesMuelle > antes) && fotos.Count < 32) fotos.Add(m.FotoMuelle(wa, modo == 1));
                    }
                    if (m.ChoquesMuelle > 0 || m.estado == Estado.Corriendo) { Fallas++; r.Add("FALLA (abajo: choques o no terminó)"); }
                    r.Add(string.Format("tamaño {0}, {1}, {2}: {3} saltos, {4} tics con choque, terminó {5} (tic {6})", tam, modo == 1 ? "aire" : "tierra", id, m.SaltosMuelle, m.ChoquesMuelle, m.estado != Estado.Corriendo, k));
                    r.AddRange(m.DetalleChoques); m.DetalleChoques.Clear();
                }
        }
        // Cambiar el tamaño en pleno vuelo: termina la carrera, se van los obstáculos y cae al muelle.
        {
            Fisicos = 4; m.AjustarMedidas();
            m.D.Id = "brasa_3_dracoryx"; m.D.Energia = 100; m.estado = Estado.Quieto; m.altura = 0;
            m.CorrerEnMuelle(true, 1); m.faltanObs = 12;
            for (int k = 0; k < 260; k++) m.Animar();
            double alt = m.altura; int obs = m.obsMuelle.Count;
            m.CambiarTamano(6);
            var trasCambio = m.estado;
            int k2 = 0;
            for (; k2 < 300 && m.estado != Estado.Quieto; k2++) m.Animar();
            r.Add(string.Format("cambio de tamaño volando: iba a {0:0} de altura con {1} obstáculos -> {2}, obstáculos {3}, aterrizó en {4} tics, img {5:0.#}",
                alt, obs, trasCambio, m.obsMuelle.Count, k2, m.img.Width));
        }
        var grid = new UniformGrid { Columns = 4, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos) grid.Children.Add(new Image { Source = f, Width = f.PixelWidth, Height = f.PixelHeight, Margin = new Thickness(3) });
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var rtb = new RenderTargetBitmap(Math.Max(1, (int)grid.ActualWidth), Math.Max(1, (int)grid.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_muelle.png"))) enc.Save(fs);
        File.WriteAllLines(Path.Combine(Dir, "prueba_muelle.txt"), r.ToArray());
    }

    BitmapSource FotoMuelle(Rect wa, bool aire)
    {
        // Toda la pantalla, para ver dónde queda cada carrera.
        double esc = 0.32, ancho = wa.Width, alto = wa.Height + 30, x0 = wa.Left, y0 = wa.Top;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(esc, esc));
            dc.DrawRectangle(new SolidColorBrush(Arte.Hex("2B3A55")), null, new Rect(0, 0, ancho, alto));
            dc.DrawRectangle(new SolidColorBrush(Arte.Hex("5A6A90")), null, new Rect(0, wa.Bottom + 4 - y0, ancho, 3));
            var lista = new List<Flotante>(nubesMuelle); foreach (var o in obsMuelle) lista.Add(o.W);
            foreach (var f in lista)
            {
                f.Lienzo.Measure(new Size(f.Width, f.Height)); f.Lienzo.Arrange(new Rect(0, 0, f.Width, f.Height)); f.Lienzo.UpdateLayout();
                var rb = new RenderTargetBitmap((int)f.Width, (int)f.Height, 96, 96, PixelFormats.Pbgra32); rb.Render(f.Lienzo);
                dc.PushOpacity(f.Opacity); dc.DrawImage(rb, new Rect(f.Left - x0, f.Top - y0, f.Width, f.Height)); dc.Pop();
            }
            lienzo.Measure(new Size(Ancho, Alto)); lienzo.Arrange(new Rect(0, 0, Ancho, Alto)); lienzo.UpdateLayout();
            var rm = new RenderTargetBitmap((int)Ancho, (int)Alto, 96, 96, PixelFormats.Pbgra32); rm.Render(lienzo);
            dc.DrawImage(rm, new Rect(Left - x0, Top - y0, Ancho, Alto));
            dc.Pop();
        }
        var r = new RenderTargetBitmap((int)(ancho * esc), (int)(alto * esc), 96, 96, PixelFormats.Pbgra32);
        r.Render(dv); r.Freeze();
        return r;
    }

    // ------------------------------------------------------------ carrera
    public string PuedeCorrer()
    {
        if (D.Esp.Etapa == 0) return "Todavía es un huevo.";
        if (D.Durmiendo) return "Está dormido...";
        if (D.Enfermo) return "Está enfermo: cúralo primero.";
        if (D.Energia < 10) return "Muy cansado para correr.";
        if (EnBatalla || PeleaEscritorio.Actual != null) return "Está peleando.";
        if (!Arte.Tiene("carrera")) return "Falta carrera.png en sprites\\.";
        return null;
    }

    public void AbrirCarrera()
    {
        var c = new Carrera(this);
        AbrirVentana(c);
        c.Iniciar();
    }

    // Al cerrar la carrera: le sube el ánimo y le gasta energía según cuánto corrió.
    public void TrasCarrera(int carreras, int mejor, int total)
    {
        if (carreras > 0 && total > 0)
        {
            D.Animo = Datos.Lim(D.Animo + Math.Min(25, 5 + total / 60.0));
            D.Energia = Datos.Lim(D.Energia - Math.Min(15, 2 + total / 80.0));
            D.Hambre = Datos.Lim(D.Hambre - Math.Min(8, 1 + total / 150.0));
            if (mejor >= Ajustes.Record && mejor > 0) { Decir("¡Récord: " + mejor + "!", 60); Festejar(Arte.OTrofeo); }
            else DecirIcono(Arte.IFeliz, 35);
            Guardar();
            Log(string.Format("carrera: {0} intentos, mejor {1}, récord {2}", carreras, mejor, Ajustes.Record));
        }
        Arte.Olvidar(D.Id);
    }

    // ------------------------------------------------------------ minijuegos: vuelo (ventana) y resortera (escritorio)
    public static bool Midiendo { get { return MedirSegundos > 0; } }
    // Qué tanto se ven las ventanitas de los juegos (en --medir casi nada, para no estorbar).
    public static double AlfaJuego { get { return MedirSegundos > 0 && !MedirTamanos ? 0.03 : Ajustes.Alfa; } }

    public string PuedeJugar()
    {
        if (D.Esp.Etapa == 0) return "Todavía es un huevo.";
        if (D.Durmiendo) return "Está dormido...";
        if (D.Enfermo) return "Está enfermo: cúralo primero.";
        if (D.Energia < 10) return "Muy cansado para jugar.";
        if (EnBatalla || peleando || PeleaEscritorio.Actual != null || Resortera.Actual != null) return "Está ocupado.";
        return null;
    }

    public void AbrirVuelo(bool auto)
    {
        var v = new Vuelo(this) { Auto = auto, Seguir = auto };
        AbrirVentana(v);
        v.Iniciar();
    }

    // Al cerrar el vuelo: como la carrera, le sube el ánimo y le gasta energía y hambre según cuánto voló.
    public void TrasVuelo(int vuelos, int mejor, int total)
    {
        if (vuelos > 0 && total > 0)
        {
            D.Animo = Datos.Lim(D.Animo + Math.Min(25, 5 + total * 0.8));
            D.Energia = Datos.Lim(D.Energia - Math.Min(15, 2 + total / 3.0));
            D.Hambre = Datos.Lim(D.Hambre - Math.Min(8, 1 + total / 6.0));
            if (mejor >= Ajustes.RecordVuelo && mejor > 0) { Decir("¡Récord: " + mejor + "!", 60); Festejar(Arte.OTrofeo); }
            else DecirIcono(Arte.IFeliz, 35);
            Guardar();
            Log(string.Format("vuelo: {0} intentos, mejor {1}, récord {2}", vuelos, mejor, Ajustes.RecordVuelo));
        }
        Arte.Olvidar(D.Id);
    }

    // Brinca a la resortera que sale sobre la barra; su ventana se esconde mientras juega (como en la pelea).
    public string EmpezarResortera(bool auto)
    {
        var r = PuedeJugar();
        if (r != null) return r;
        if (estado == Estado.Corriendo) TerminarMuelle(false);
        if (oculta || eligiendo || arrastrando || altura > 0 || estado == Estado.Evolucionando || estado == Estado.Eclosion) return "Ahora no puede.";
        EnBatalla = true; D.Durmiendo = false; peleando = true; estado = Estado.Quieto;
        burbuja.Visibility = Visibility.Collapsed;
        var wa = SystemParameters.WorkArea;
        new Resortera(this, Left + Ancho / 2, wa.Bottom - img.Height / 2, auto, false);
        Vigilar();
        return null;
    }

    public void TrasResortera(int tiros, int mejor, int total, bool record, double xPantalla)
    {
        var wa = SystemParameters.WorkArea;
        peleando = false; EnBatalla = false;
        x = Math.Max(wa.Left - 30, Math.Min(wa.Right - Ancho + 30, xPantalla - Ancho / 2));
        altura = 0; estado = Estado.Quieto;
        if (tiros > 0)
        {
            D.Animo = Datos.Lim(D.Animo + Math.Min(25, 5 + total / 400.0));
            D.Energia = Datos.Lim(D.Energia - Math.Min(15, 2 + tiros));
            D.Hambre = Datos.Lim(D.Hambre - Math.Min(8, 1 + tiros * 0.5));
            if (record) { Decir("¡Récord: " + mejor + "!", 60); Festejar(Arte.OTrofeo); }
            else DecirIcono(Arte.IFeliz, 35);
            Guardar();
        }
        Vigilar(); Colocar();
        Arte.Olvidar(D.Id); ArteJuegos.Olvidar();
        Despues(2500, Win.Adelgazar);
    }

    // Vuelo con piloto automático, sin ventanas: deja vista_vuelo.png y prueba_vuelo.txt.
    public static void ProbarVuelo(string especie)
    {
        var r = new List<string>();
        Action<bool, string> ok = (cond, que) => { if (!cond) Fallas++; r.Add((cond ? "OK    " : "FALLA ") + que); };
        var m = new Mascota();
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        m.D.Id = especie != null && Especie.Todas.ContainsKey(especie) ? especie : "brasa_3_dracoryx";
        r.Add("hoja vuelo.png: " + (Arte.Tiene("vuelo") ? "la de Codex" : "dibujada por el juego"));
        var fotos = new List<BitmapSource>();
        var v = new Vuelo(m) { Auto = true };
        var root = (FrameworkElement)v.Content; v.Content = null;
        v.Paso(); fotos.Add(FotoDe(root));
        v.Tocar();
        int i = 0, maxElementos = 0, ticsRayo = 0, ticsViento = 0;
        for (; i < 9000 && v.Muertes == 0 && v.Pasadas < 60; i++)
        {
            v.Paso(); maxElementos = Math.Max(maxElementos, v.Elementos);
            if (i % 500 == 200 && fotos.Count < 5) fotos.Add(FotoDe(root));
            // El rayo, ya sin el destello de cuando cae, y una ráfaga con su mascota adentro.
            if (ticsRayo < 3 && v.RayoVisible && ++ticsRayo == 3) fotos.Add(FotoDe(root));
            if (ticsViento < 8 && v.EnViento && ++ticsViento == 8) fotos.Add(FotoDe(root));
        }
        ok(v.Pasadas >= 50, string.Format("con piloto pasa {0} columnas en {1} tics sin caer ({2} galletas, {3} caídas{4})", v.Pasadas, i, v.Galletas, v.Muertes, v.Muertes > 0 ? ": " + v.UltimoChoque : ""));
        ok(v.Moviles > 0 && v.Vientos > 0 && v.Nubes > 0 && v.Rayos > 0, string.Format("desde la columna 8 hay columnas que suben y bajan ({0}), desde la 14 ráfagas de viento ({1}) y desde la 20 nubes ({2}) con rayos ({3})", v.Moviles, v.Vientos, v.Nubes, v.Rayos));
        ok(v.Bocanadas > 50 && v.Chispazos == v.Galletas && maxElementos < 75, string.Format("cada aleteo suelta bocanadas ({0}), cada galleta chispas y +5 ({1} de {2}), y las piezas no se acumulan (máx. {3})", v.Bocanadas, v.Chispazos, v.Galletas, maxElementos));
        // Sin aletear se cae al suelo.
        v.Auto = false; v.Empezar();
        int antes = v.Muertes, tic = 0;
        for (; tic < 400 && v.Muertes == antes; tic++) v.Paso();
        ok(v.Muertes > antes && tic < 60, "sin aletear se cae al suelo (tic " + tic + ")");
        for (int k = 0; k < 15; k++) v.Paso();
        ok(v.EstrellasVisibles && v.Polvos > 0, "al chocar le dan vueltas estrellitas y levanta polvo al llegar al suelo");
        fotos.Add(FotoDe(root));
        // Aleteando sin parar no se sale por arriba: choca con la primera columna.
        v.Empezar();
        antes = v.Muertes; int pasadas = v.Pasadas;
        for (tic = 0; tic < 600 && v.Muertes == antes; tic++) { if (tic % 5 == 0) v.Tocar(); v.Paso(); }
        ok(v.Muertes > antes && v.Pasadas == pasadas && tic > 60, "aleteando sin parar choca con la primera columna (tic " + tic + ")");
        fotos.Add(FotoDe(root));
        // Si cae el rayo mientras pasas por debajo de la nube, te tumba.
        v.Auto = false; v.Empezar(); v.NubeDePrueba(); v.RayoFijo = true;
        antes = v.Muertes;
        for (tic = 0; tic < 200 && v.Muertes == antes; tic++) { if (tic % 9 == 0) v.Tocar(); v.Paso(); }
        ok(v.Muertes > antes && v.UltimoChoque.StartsWith("rayo"), "si cae el rayo mientras pasas debajo de la nube, te tumba (" + v.UltimoChoque + ")");
        v.RayoFijo = false;
        // A media partida, al pasar tu récord sale el aviso, una sola vez.
        Ajustes.RecordVuelo = 4; v.Auto = true; v.Empezar(); v.Tocar();
        int avisos = v.AvisosRecord; bool visto = false;
        for (tic = 0; tic < 3000 && v.Puntos <= 9 && v.EnJuego; tic++) { v.Paso(); if (v.BannerVisible && !visto) { visto = true; fotos.Add(FotoDe(root)); } }
        ok(v.AvisosRecord == avisos + 1 && visto, string.Format("al pasar tu récord a media partida sale «¡NUEVO RÉCORD!» una vez ({0} puntos)", v.Puntos));
        v.Contar();
        // Salir a medio vuelo cuenta el intento y el récord.
        Ajustes.RecordVuelo = 0; v.Auto = true; v.Empezar(); v.Tocar();
        for (tic = 0; tic < 1200; tic++) v.Paso();
        int pts = v.Puntos;
        v.Contar();
        ok(pts > 0 && Ajustes.RecordVuelo == pts && !v.EnJuego, string.Format("salir a medio vuelo cuenta el intento (puntos {0}, récord {1})", pts, Ajustes.RecordVuelo));
        ok(File.ReadAllText(Path.Combine(Dir, "ajustes.txt")).Contains("recordVuelo=" + pts), "el récord del vuelo queda en ajustes.txt");
        m.D.Animo = 50; m.D.Energia = 80; m.D.Hambre = 80;
        m.TrasVuelo(3, pts, pts + 12);
        ok(m.D.Animo > 50 && m.D.Energia < 80 && m.D.Hambre < 80, string.Format("el vuelo sube el ánimo y gasta energía y hambre ({0:0}, {1:0}, {2:0})", m.D.Animo, m.D.Energia, m.D.Hambre));
        // Cada elemento con su paisaje, y una bebé sin hoja de vuelo.
        foreach (var e in new[] { "marea_4_abisaurio", "bosque_3_silvacorn", "tormenta_4_tempestad", "marea_1_gotin", "bosque_2_hojito" })
        {
            m.D.Id = e;
            var o = new Vuelo(m) { Auto = true };
            var ro = (FrameworkElement)o.Content; o.Content = null;
            o.Tocar();
            int k = 0;
            for (; k < 700 && o.Muertes == 0; k++) o.Paso();
            ok(o.Muertes == 0 || o.Pasadas >= 3, string.Format("{0}: vuela {1} tics y pasa {2} columnas", e, k, o.Pasadas));
            fotos.Add(FotoDe(ro));
        }
        var grid = new UniformGrid { Columns = 3, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos) grid.Children.Add(new Image { Source = f, Width = f.PixelWidth * 0.7, Height = f.PixelHeight * 0.7, Margin = new Thickness(3) });
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_vuelo.png"))) enc.Save(fs);
        r.Add(string.Format("RAM {0} MB", System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576));
        File.WriteAllLines(Path.Combine(Dir, "prueba_vuelo.txt"), r.ToArray());
    }

    // Resortera sin ventanas: niveles quietos y dentro de la pantalla, el apuntado automático gana los 12 niveles,
    // nada queda bajo el suelo ni encimado, la vista con ventanas avanza sola y el récord se guarda.
    public static void ProbarResortera(string especie)
    {
        var r = new List<string>();
        Action<bool, string> ok = (cond, que) => { if (!cond) Fallas++; r.Add((cond ? "OK    " : "FALLA ") + que); };
        var m = new Mascota();
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        m.D.Id = especie != null && Especie.Todas.ContainsKey(especie) ? especie : "brasa_3_dracoryx";
        r.Add("hoja resortera.png: " + (Arte.Tiene("resortera") ? "la de Codex" : "dibujada por el juego") + "; resortera2.png: " + (Arte.Tiene("resortera2") ? "la de Codex" : "dibujada por el juego"));
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        var fotos = new List<KeyValuePair<string, BitmapSource>>();

        // 1. Sin tirarles, ningún nivel se mueve, y todos caben entre la resortera y la orilla.
        int malos = 0;
        for (int n = 1; n <= 40; n++)
            foreach (double ancho in new[] { 640.0, 420.0 })
            {
                var w = MundoR.Nivel(n, ancho, 340);
                for (int k = 0; k < 200; k++) w.Tic();
                bool quieto = w.Puntos == 0, cabe = true, encima = false;
                foreach (var p in w.Piezas)
                {
                    // La diana con globo sí se mueve (sube y baja), pero no se cae ni baja hasta el suelo.
                    if (p.Suelta || p.Rota || p.Caida || Math.Abs(p.X - p.XInicial) > 0.01 || (!p.Vuela && Math.Abs(p.Y - p.YInicial) > 0.01)) quieto = false;
                    if (p.Vuela && (p.B > -8 || Math.Abs(p.Y - p.YInicial) > p.Amp + 0.01)) quieto = false;
                    if (p.L < w.HondaX + 60 || p.R > ancho - 4) cabe = false;
                    foreach (var q in w.Piezas) if (q != p && Math.Min(p.R, q.R) - Math.Max(p.L, q.L) > 0.5 && Math.Min(p.B, q.B) - Math.Max(p.T, q.T) > 0.5) encima = true;
                }
                if (!quieto || !cabe || encima) { malos++; r.Add(string.Format("       nivel {0} a {1}: quieto {2}, cabe {3}, encimadas {4}", n, ancho, quieto, cabe, encima)); }
            }
        ok(malos == 0, "los niveles 1 a 40 se quedan quietos sin tirarles, sin piezas encimadas, y caben a 640 y a 420 de ancho");

        // 2. El apuntado automático gana los niveles hechos a mano con 3 tiros o menos.
        int hechos = MundoR.NivelesHechos;
        var conFoto = new HashSet<int> { 1, 3, 5, 7, 10, 13, 16, hechos };
        int ganados = 0, totalTiros = 0, rarezas = 0;
        for (int n = 1; n <= hechos; n++)
        {
            var w = MundoR.Nivel(n, 640, 340);
            if (conFoto.Contains(n)) fotos.Add(new KeyValuePair<string, BitmapSource>("nivel " + n, Resortera.Foto(w, m.D.Id, w.HondaX, w.HondaY, 0, 1, 130, 0, 0)));
            int tiros = 0;
            while (w.DianasEnPie > 0 && tiros < 3)
            {
                double jx, jy;
                MundoR.MejorTiro(w, out jx, out jy);
                if (n == 3 && tiros == 0) fotos.Add(new KeyValuePair<string, BitmapSource>("apuntando", Resortera.Foto(w, m.D.Id, w.HondaX + jx, w.HondaY + jy, 4, 1, 130, jx, jy)));
                w.Disparar(jx, jy); tiros++;
                int k = 0;
                for (; k < 900 && !w.Quieto; k++)
                {
                    w.Tic();
                    if (n == 3 && tiros == 1 && (k == 14 || k == 30)) fotos.Add(new KeyValuePair<string, BitmapSource>("vuela, tic " + k, Resortera.Foto(w, m.D.Id, w.MX, w.MY, 5, 1, 130, 0, 0)));
                }
                string mal = Sanidad(w);
                if (k >= 900)
                {
                    mal = (mal != null ? mal + "; " : "") + "no se calmó en 900 tics (mascota " + (w.Volando ? "volando" : "quieta") + ")";
                    foreach (var p in w.Piezas) if (p.Suelta && !p.Rota && !p.Fuera) mal += string.Format("; suelta {0}{1} en ({2:0.0},{3:0.0}) v ({4:0.00},{5:0.00}) giro {6}", "MPCDBR"[p.Mat], "ctpdbr"[p.Forma], p.X, p.Y, p.Vx, p.Vy, p.Giro);
                }
                if (mal != null) { rarezas++; r.Add(string.Format("       nivel {0}, tiro {1}: {2}", n, tiros, mal)); }
                w.MX = w.HondaX; w.MY = w.HondaY; w.MVx = w.MVy = 0;
            }
            totalTiros += tiros;
            bool gano = w.DianasEnPie == 0;
            if (gano) ganados++;
            r.Add(string.Format("       nivel {0}: {1} con {2} tiro(s), {3} puntos{4}", n, gano ? "ganado" : "NO ganado", tiros, w.Puntos, w.Explosiones > 0 ? ", " + w.Explosiones + " explosión(es)" : ""));
            if (conFoto.Contains(n)) fotos.Add(new KeyValuePair<string, BitmapSource>("nivel " + n + (gano ? " ganado" : " sin ganar"), Resortera.Foto(w, m.D.Id, w.HondaX, w.HondaY, 0, 1, 130, 0, 0)));
        }
        ok(ganados == hechos, string.Format("el apuntado automático gana {0} de {1} niveles ({2} tiros en total)", ganados, hechos, totalTiros));
        // Fotos al tamaño Normal (3 píxeles de pantalla por píxel), para revisar el dibujo de cerca.
        foreach (var nf in new[] { new KeyValuePair<int, string>(13, "vista_resortera_grande.png"), new KeyValuePair<int, string>(16, "vista_resortera_grande2.png") })
        {
            var w = MundoR.Nivel(nf.Key, 640, 340);
            double jx, jy; MundoR.MejorTiro(w, out jx, out jy);
            var grande = Resortera.Foto(w, m.D.Id, w.HondaX + jx, w.HondaY + jy, 4, 3, 150, jx, jy);
            var enc0 = new PngBitmapEncoder(); enc0.Frames.Add(BitmapFrame.Create(grande));
            using (var fs = File.Create(Path.Combine(Dir, nf.Value))) enc0.Save(fs);
        }
        ok(rarezas == 0, "después de cada tiro nada queda bajo el suelo, encimado o con números raros, y todo se calma");

        // 2b. Tiros de todo tipo (como los de una persona, no los perfectos): después de cada uno todo sigue en orden.
        int probados = 0, malos2 = 0;
        for (int n = 1; n <= hechos; n++)
            for (double ang = 5; ang <= 75; ang += 10)
                foreach (double f in new[] { 0.45, 0.7, 1.0 })
                {
                    var w = MundoR.Nivel(n, 640, 340);
                    double a0 = ang * Math.PI / 180;
                    w.Disparar(-Math.Cos(a0) * f * MundoR.Radio, Math.Sin(a0) * f * MundoR.Radio);
                    int k = 0;
                    for (; k < 900 && !w.Quieto; k++) w.Tic();
                    probados++;
                    string mal = Sanidad(w);
                    if (k >= 900) mal = (mal ?? "") + " no se calmó";
                    if (mal != null) { malos2++; if (malos2 <= 6) r.Add(string.Format("       nivel {0}, {1}° al {2:0}%: {3}", n, ang, f * 100, mal)); }
                }
        ok(malos2 == 0, string.Format("{0} tiros variados en los {1} niveles: {2} dejaron algo fuera de orden", probados, hechos, malos2));

        // 2c. Las piezas nuevas, una por una.
        {
            var romper = typeof(MundoR).GetMethod("Romper", BindingFlags.NonPublic | BindingFlags.Instance);
            // Dos barriles juntos: uno revienta al otro y entre los dos tiran la diana.
            var w = MundoR.DeTexto("B0,0 B3,0 D6,0 Pc9,0", 640, 340);
            romper.Invoke(w, new object[] { w.Piezas[0] });
            bool explota = false, diana = false;
            foreach (var ev in w.Eventos) { if (ev.Tipo == MundoR.EExplota) explota = true; if (ev.Tipo == MundoR.EDiana && ev.Puntos == 500) diana = true; }
            int k = 0; for (; k < 900 && !w.Quieto; k++) w.Tic();
            string mal = Sanidad(w);
            ok(w.Explosiones == 2 && w.DianasEnPie == 0 && explota && diana && mal == null && k < 900, string.Format("el barril revienta en cadena y tira la diana ({0} explosiones, {1} dianas en pie, {2} tics{3})", w.Explosiones, w.DianasEnPie, k, mal != null ? ", " + mal : ""));
            fotos.Add(new KeyValuePair<string, BitmapSource>("barriles", Resortera.Foto(MundoR.DeTexto("B0,0 B3,0 D6,0 Pc9,0", 640, 340), m.D.Id, w.HondaX, w.HondaY, 0, 1, 130, 0, 0)));
            // La roca, empujada, rueda, gira y tumba la diana que está lejos.
            w = MundoR.DeTexto("R0,0 D10,0", 640, 340);
            var roca = w.Piezas[0]; double x0 = roca.X;
            roca.Suelta = true; roca.Vx = 3.5;
            bool giro = false;
            for (k = 0; k < 900 && (!w.Quieto || k < 5); k++) { w.Tic(); if (roca.Giro != 0) giro = true; }
            mal = Sanidad(w);
            ok(roca.X - x0 > 60 && giro && !roca.Rota && w.DianasEnPie == 0 && mal == null, string.Format("la roca rueda {0:0} px girando y tumba la diana{1}", roca.X - x0, mal != null ? " (" + mal + ")" : ""));
            // La diana con globo sube y baja; lo que le cae encima la tumba, revienta el globo y queda en el suelo.
            w = MundoR.DeTexto("G2,8", 640, 340);
            var globo = w.Piezas[0]; double yMin = globo.Y, yMax = globo.Y;
            for (k = 0; k < 170; k++) { w.Tic(); yMin = Math.Min(yMin, globo.Y); yMax = Math.Max(yMax, globo.Y); }
            bool vuela = !globo.Caida && yMax - yMin > 20 && yMax - yMin <= 2 * globo.Amp + 1;
            w = MundoR.DeTexto("G2,8 Mc2,15", 640, 340); globo = w.Piezas[0];
            for (k = 0; k < 900 && (!w.Quieto || k < 5); k++) w.Tic();
            bool reventado = false; foreach (var ev in w.Eventos) if (ev.Tipo == MundoR.EGlobo) reventado = true;
            ok(vuela && globo.Caida && !globo.Vuela && globo.B > -1 && reventado, string.Format("la diana con globo sube y baja {0:0} px, y lo que le cae encima la tumba", yMax - yMin));
            // Las copias del apuntado automático no anotan lo que pasa (no gastan memoria en eso).
            var c = MundoR.Nivel(3, 640, 340).Copia();
            romper.Invoke(c, new object[] { c.Piezas[3] });
            ok(c.Eventos.Count == 0 && c.Explosiones == 1, "las copias del apuntado automático no anotan efectos");
        }

        // 3. Niveles al azar (después de los hechos a mano): el apuntado automático tira al menos una diana en cada uno.
        int conDiana = 0, primero = hechos + 1, ultimo = hechos + 12;
        for (int n = primero; n <= ultimo; n++)
        {
            var w = MundoR.Nivel(n, 640, 340);
            int antes = w.DianasEnPie;
            for (int t = 0; t < 3 && w.DianasEnPie > 0; t++)
            {
                double jx, jy; MundoR.MejorTiro(w, out jx, out jy); w.Disparar(jx, jy);
                for (int k = 0; k < 900 && !w.Quieto; k++) w.Tic();
                w.MX = w.HondaX; w.MY = w.HondaY; w.MVx = w.MVy = 0;
            }
            if (w.DianasEnPie < antes) conDiana++;
            if (n == primero || n == primero + 7) fotos.Add(new KeyValuePair<string, BitmapSource>("nivel " + n + " (al azar)", Resortera.Foto(w, m.D.Id, w.HondaX, w.HondaY, 0, 1, 130, 0, 0)));
        }
        ok(conDiana == 12, string.Format("en los niveles al azar {0} a {1} tira dianas en {2} de 12", primero, ultimo, conDiana));

        // 4. La vista de verdad (ventanas sin mostrar) juega sola de los dos lados de la pantalla, hasta pasar
        //    los niveles del barril, la roca y el globo, con sus efectos.
        var wa = SystemParameters.WorkArea;
        Ajustes.RecordResortera = 0;
        foreach (double cx in new[] { wa.Left + 120, wa.Right - 120 })
        {
            var juego = new Resortera(m, cx, wa.Bottom - 40, true, true);
            int k = 0, pendientes = 0;
            for (; k < 30000 && !juego.Terminada && juego.NivelesGanados < 7; k++) { juego.Tic(); pendientes = Math.Max(pendientes, juego.W.Eventos.Count); }
            bool bien = !juego.Terminada && juego.NivelesGanados >= 7;
            int efectos = juego.EfectosVistos, temblores = juego.Temblores, ventanas = juego.VentanasEfecto;
            juego.Terminar(false);
            if (cx < wa.Left + wa.Width / 2)
            {
                // Foto de los efectos, a los 4 y a los 14 tics (una tira arriba de la otra).
                var tiras = new List<BitmapSource>();
                foreach (int t in new[] { 4, 14 }) { var j2 = new Resortera(m, cx, wa.Bottom - 40, true, true); tiras.Add(j2.FotoEfectos(t)); j2.Terminar(false); }
                var dv = new DrawingVisual();
                using (var dc = dv.RenderOpen()) for (int i = 0; i < tiras.Count; i++) dc.DrawImage(tiras[i], new Rect(0, i * tiras[0].PixelHeight, tiras[i].PixelWidth, tiras[i].PixelHeight));
                var rt = new RenderTargetBitmap(tiras[0].PixelWidth, tiras[0].PixelHeight * tiras.Count, 96, 96, PixelFormats.Pbgra32); rt.Render(dv);
                var encE = new PngBitmapEncoder(); encE.Frames.Add(BitmapFrame.Create(rt));
                using (var fs = File.Create(Path.Combine(Dir, "vista_resortera_efectos.png"))) encE.Save(fs);
            }
            ok(bien && Resortera.Actual == null, string.Format("la vista juega sola desde la {0}: {1} niveles en {2} tics, {3} tiros, mejor {4}", cx < wa.Left + wa.Width / 2 ? "izquierda" : "derecha", juego.NivelesGanados, k, juego.TirosSesion, juego.Mejor));
            ok(efectos > 10 && temblores > 0 && ventanas <= 5 && pendientes == 0, string.Format("con efectos: {0} (astillas, puntos, explosiones), {1} temblores, {2} ventanitas de efectos, nada se queda sin mostrar", efectos, temblores, ventanas));
            if (juego.Mejor > 0)
            {
                ok(Ajustes.RecordResortera >= juego.Mejor, "el récord de la resortera se actualiza al terminar (" + Ajustes.RecordResortera + ")");
                ok(File.ReadAllText(Path.Combine(Dir, "ajustes.txt")).Contains("recordResortera=" + Ajustes.RecordResortera), "el récord de la resortera queda en ajustes.txt");
            }
        }
        // 5. El premio, como en la carrera.
        m.D.Animo = 50; m.D.Energia = 80; m.D.Hambre = 80;
        m.TrasResortera(6, 3200, 4100, true, wa.Left + 300);
        ok(m.D.Animo > 50 && m.D.Energia < 80 && m.D.Hambre < 80 && !m.EnBatalla, string.Format("la resortera sube el ánimo y gasta energía y hambre ({0:0}, {1:0}, {2:0})", m.D.Animo, m.D.Energia, m.D.Hambre));

        // Vista: las fotos y el marcador.
        TextBlock a, b, c3, d; Border e; var tiros3 = new List<Image>();
        var marco = Resortera.Marco(m.D.Nombre, out a, out b, out c3, out d, tiros3, out e, null, null);
        a.Text = "NIVEL 3"; b.Text = "01650"; d.Text = "¡NIVEL 3 LISTO!  +1000 por tiros de sobra"; d.Visibility = Visibility.Visible; tiros3[2].Opacity = 0.25;
        var grid = new UniformGrid { Columns = 2, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos)
        {
            var sp = new StackPanel { Margin = new Thickness(3) };
            sp.Children.Add(new Image { Source = f.Value, Width = f.Value.PixelWidth * 0.75, Height = f.Value.PixelHeight * 0.75 });
            sp.Children.Add(Arte.Texto(f.Key, 10, Colors.White));
            grid.Children.Add(sp);
        }
        grid.Children.Add(new Border { Margin = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Child = marco });
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_resortera.png"))) enc.Save(fs);
        r.Add(string.Format("{0:0.0} s, RAM {1} MB", reloj.Elapsed.TotalSeconds, System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576));
        File.WriteAllLines(Path.Combine(Dir, "prueba_resortera.txt"), r.ToArray());
    }

    // null si todo está en orden; si no, qué está mal.
    static string Sanidad(MundoR w)
    {
        if (double.IsNaN(w.MX) || double.IsNaN(w.MY)) return "la mascota tiene NaN";
        foreach (var p in w.Piezas)
        {
            if (double.IsNaN(p.X) || double.IsNaN(p.Y) || double.IsInfinity(p.X) || double.IsInfinity(p.Y)) return "una pieza tiene NaN";
            if (!p.Rota && !p.Fuera && p.B > 0.5) return string.Format("una pieza quedó bajo el suelo (B = {0:0.0})", p.B);
            if (!p.Activa || p.Suelta) continue;
            foreach (var q in w.Piezas)
                if (q != p && q.Activa && !q.Suelta && Math.Min(p.R, q.R) - Math.Max(p.L, q.L) > 2 && Math.Min(p.B, q.B) - Math.Max(p.T, q.T) > 2)
                    return string.Format("piezas encimadas en ({0:0},{1:0}) y ({2:0},{3:0})", p.X, p.Y, q.X, q.Y);
        }
        return null;
    }

    // Carrera con jugador automático, sin ventanas: deja vista_carrera.png y prueba_carrera.txt.
    public static void ProbarCarrera(string especie)
    {
        var m = new Mascota();
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        m.D.Id = especie != null && Especie.Todas.ContainsKey(especie) ? especie : "brasa_3_dracoryx";
        var c = new Carrera(m) { Auto = true };
        var root = (FrameworkElement)c.Content; c.Content = null;
        var fotos = new List<BitmapSource>();
        var tiempos = new List<string>();
        c.Paso();
        c.GetType().GetMethod("Saltar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null);
        for (int i = 0; i < 2400; i++)
        {
            c.Paso();
            if (c.Muertes > 0 && c.Muertes < 4 && tiempos.Count < c.Muertes) { tiempos.Add("muere en tic " + i); fotos.Add(FotoDe(root)); c.GetType().GetMethod("Empezar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null); }
            if (i % 100 == 50 && fotos.Count < 24) fotos.Add(FotoDe(root));
        }
        // Sin piloto tiene que chocar con lo primero que salga: así se comprueban los choques.
        int antes = c.Muertes;
        c.Auto = false;
        c.GetType().GetMethod("Empezar", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, null);
        int tic = 0;
        for (; tic < 600 && c.Muertes == antes; tic++) c.Paso();
        tiempos.Add(c.Muertes > antes ? "sin piloto choca en el tic " + tic + " (bien)" : "FALLA: sin piloto no choca");
        if (c.Muertes <= antes) Fallas++;
        if (c.Muertes > antes) fotos.Add(FotoDe(root));
        var grid = new UniformGrid { Columns = 3, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos) grid.Children.Add(new Image { Source = f, Width = f.PixelWidth * 0.6, Height = f.PixelHeight * 0.6, Margin = new Thickness(3) });
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_carrera.png"))) enc.Save(fs);
        tiempos.Add(string.Format("muertes {0}, récord {1}, RAM {2} MB", c.Muertes, Ajustes.Record, System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576));
        File.WriteAllLines(Path.Combine(Dir, "prueba_carrera.txt"), tiempos.ToArray());
    }

    static BitmapSource FotoDe(FrameworkElement el)
    {
        el.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); el.Arrange(new Rect(el.DesiredSize)); el.UpdateLayout();
        var r = new RenderTargetBitmap((int)Math.Ceiling(el.ActualWidth), (int)Math.Ceiling(el.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        r.Render(el); r.Freeze();
        return r;
    }

    // Una pelea de dos salvajes en tu escritorio, sin tu mascota ni tu partida: "Pixbeast.exe --pelea-sola [especie] [especie]".
    // Al terminar anota en pelea_sola.txt el resultado y el pico de memoria.
    public static void PeleaSola(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var lista = Pelea.Luchadores();
        if (lista.Count < 2) return;
        var r = new Random();
        Especie a = args.Length > 1 && Especie.Todas.ContainsKey(args[1]) ? Especie.Todas[args[1]] : lista[r.Next(lista.Count)];
        lista.RemoveAll(e => e.Id == a.Id);
        Especie b = args.Length > 2 && Especie.Todas.ContainsKey(args[2]) ? Especie.Todas[args[2]] : lista[r.Next(lista.Count)];
        long pico = 0, picoWs = 0;
        PeleaEscritorio p = null;
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        tm.Tick += (s, e) =>
        {
            var pr = System.Diagnostics.Process.GetCurrentProcess();
            pico = Math.Max(pico, pr.PrivateMemorySize64); picoWs = Math.Max(picoWs, pr.WorkingSet64);
            if (p == null || !p.Terminada) return;
            tm.Stop();
            p.Bitacora.Add(string.Format("pico: {0} MB privados, {1} MB working set; {2} tics ({3:0} s)", pico / 1048576, picoWs / 1048576, p.Tics, p.Tics * 0.06));
            File.WriteAllLines(Path.Combine(Dir, "pelea_sola.txt"), p.Bitacora.ToArray());
            app.Shutdown();
        };
        app.Startup += (s, e) => { p = new PeleaEscritorio(null, r, a, b, false, false); tm.Start(); };
        app.Run();
    }

    // Pelea completa sin ventanas: deja vista_pelea.png (fotos de la coreografía) y prueba_pelea.txt.
    public static void ProbarPelea(string rival)
    {
        var m = new Mascota();
        m.anim.Stop(); m.vida.Stop(); m.vigia.Stop();
        m.D.Id = "brasa_3_dracoryx"; m.D.Nivel = 8;
        var lista = Pelea.Luchadores();
        var r = new Random();
        Especie b = rival != null && Especie.Todas.ContainsKey(rival) ? Especie.Todas[rival] : null;
        if (b == null) { lista.RemoveAll(e => e.Id == m.D.Id); b = lista[r.Next(lista.Count)]; }
        var p = new PeleaEscritorio(m, r, m.D.Esp, b, true, true);
        var fotos = new List<KeyValuePair<string, BitmapSource>>();
        long pico = 0;
        for (int i = 0; i < 4000 && !p.Terminada; i++)
        {
            p.Tic();
            // Cambia el tamaño a media pelea (Gigante y luego Chica) para comprobar que se ajusta al momento.
            if (i == 300) { p.CambiarEscala(2.0); p.Bitacora.Add(string.Format("tic {0}: tamaño Gigante -> ventana luchador {1}x{2}", p.Tics, p.A.Width, p.A.Height)); }
            if (i == 600) { p.CambiarEscala(2 / 3.0); p.Bitacora.Add(string.Format("tic {0}: tamaño Chica -> ventana luchador {1:0}x{2:0}", p.Tics, p.A.Width, p.A.Height)); }
            // Suelta las imágenes guardadas a media pelea (lo que hace sola cada ~6 s en una pelea larga): debe seguir igual.
            if (i == 450) { int sueltas = Arte.Soltar(0); p.Bitacora.Add(string.Format("tic {0}: soltó {1} imágenes guardadas y sigue", p.Tics, sueltas)); if (sueltas == 0) Fallas++; }
            if (i % 12 == 6 && fotos.Count < 60) fotos.Add(new KeyValuePair<string, BitmapSource>("tic " + p.Tics, p.Foto(0.5, 640, 400)));
            if (i % 200 == 0) pico = Math.Max(pico, System.Diagnostics.Process.GetCurrentProcess().WorkingSet64);
        }
        var grid = new UniformGrid { Columns = 6, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var f in fotos)
        {
            var sp = new StackPanel { Margin = new Thickness(3) };
            sp.Children.Add(new Image { Source = f.Value, Width = 320, Height = 200 });
            sp.Children.Add(Arte.Texto(f.Key, 10, Colors.White));
            grid.Children.Add(sp);
        }
        grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); grid.Arrange(new Rect(grid.DesiredSize)); grid.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)grid.ActualWidth, (int)grid.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(grid);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_pelea.png"))) enc.Save(fs);
        if (!p.Terminada || p.Bitacora.Contains("se interrumpió")) Fallas++;   // un error a media pelea la interrumpe
        p.Bitacora.Add(string.Format("terminada {0} en {1} tics ({2:0} s), pico de RAM {3} MB", p.Terminada, p.Tics, p.Tics * 0.06, pico / 1048576));
        // Vista previa del menú del ícono junto al reloj.
        var mb = new MenuBandeja(m);
        var cont = (FrameworkElement)mb.Content; mb.Content = null;
        var marco = new Border { Padding = new Thickness(10), Background = new SolidColorBrush(Arte.Hex("101010")), Child = cont };
        marco.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); marco.Arrange(new Rect(marco.DesiredSize)); marco.UpdateLayout();
        var rb = new RenderTargetBitmap((int)Math.Ceiling(marco.ActualWidth), (int)Math.Ceiling(marco.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        rb.Render(marco);
        var enc2 = new PngBitmapEncoder(); enc2.Frames.Add(BitmapFrame.Create(rb));
        using (var fs = File.Create(Path.Combine(Dir, "vista_bandeja.png"))) enc2.Save(fs);
        // Ícono junto al reloj: el de la especie actual y el del rival, a 16 y 32 px (ampliados x4 para verlos).
        var iconos = new StackPanel { Orientation = Orientation.Horizontal, Background = new SolidColorBrush(Arte.Hex("101010")) };
        foreach (var id in new[] { m.D.Id, b.Id, "brasa_0_huevo" })
            foreach (int t in new[] { 16, 32 })
            {
                bool bien = Bandeja.Probar(id);
                if (!bien) Fallas++;
                p.Bitacora.Add(string.Format("ícono de la bandeja {0} a {1} px: {2}", id, t, bien ? "OK" : "FALLA"));
                var px = Bandeja.Pixeles(id, t);
                if (px == null) continue;
                var bs = BitmapSource.Create(t, t, 96, 96, PixelFormats.Bgra32, null, px, t * 4);
                var im = new Image { Source = bs, Width = t * 4, Height = t * 4, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Bottom };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.NearestNeighbor);
                iconos.Children.Add(im);
            }
        iconos.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); iconos.Arrange(new Rect(iconos.DesiredSize)); iconos.UpdateLayout();
        var ri = new RenderTargetBitmap((int)Math.Ceiling(iconos.ActualWidth), (int)Math.Ceiling(iconos.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        ri.Render(iconos);
        var enc3 = new PngBitmapEncoder(); enc3.Frames.Add(BitmapFrame.Create(ri));
        using (var fs = File.Create(Path.Combine(Dir, "vista_icono_bandeja.png"))) enc3.Save(fs);
        File.WriteAllLines(Path.Combine(Dir, "prueba_pelea.txt"), p.Bitacora.ToArray());
    }
}

// ======================================================================= MENÚ
class MenuMascota : Window
{
    readonly Mascota m;
    readonly TextBlock aviso;

    public MenuMascota(Mascota mascota)
    {
        m = mascota;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        aviso = Arte.Texto("", 12, Arte.Hex("FFE45C"));
        Content = Construir(m.D, this);
        Deactivated += (s, e) => { if (IsVisible) Close(); };
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };
    }

    static UIElement Fila(int icono, string texto, Color col)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 1) };
        var i = Arte.Imagen(Arte.Icono(icono), 1); i.Margin = new Thickness(0, 0, 6, 0); i.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(i);
        var tb = Arte.Texto(texto, 12, col); tb.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(tb);
        return sp;
    }

    // También lo usa la vista previa (menu == null: sin acciones).
    public static UIElement Construir(Datos d, MenuMascota menu)
    {
        var sp = new StackPanel { MinWidth = 270 };
        var e = d.Esp;
        var claro = Arte.Hex("BFC8FF");

        var cab = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var insignia = Arte.Imagen(Arte.Icono(Arte.Insignia(e.Linea)), 2); insignia.Margin = new Thickness(0, 0, 8, 0);
        DockPanel.SetDock(insignia, Dock.Left); cab.Children.Add(insignia);
        if (e.Etapa > 0)
        {
            var lv = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            lv.Children.Add(Arte.Imagen(Arte.Icono(Arte.IEstrella), 1));
            lv.Children.Add(Arte.Texto(" Lv " + d.Nivel, 15, Arte.Hex("FFE45C")));
            DockPanel.SetDock(lv, Dock.Right); cab.Children.Add(lv);
        }
        var nom = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nombre = Arte.Texto(d.Nombre.ToUpper() + (menu != null ? " ✎" : ""), 15, Colors.White);
        if (menu != null)
        {
            // Clic en su nombre = ponerle nombre.
            nombre.Cursor = Cursors.Hand; nombre.ToolTip = "Clic para ponerle nombre";
            nombre.MouseEnter += (s, ev) => nombre.Foreground = new SolidColorBrush(Arte.Hex("FFE45C"));
            nombre.MouseLeave += (s, ev) => nombre.Foreground = Brushes.White;
            nombre.MouseLeftButtonUp += (s, ev) => { menu.Close(); menu.m.AbrirNombre(); };
        }
        nom.Children.Add(nombre);
        nom.Children.Add(Arte.Texto((string.IsNullOrEmpty(d.Apodo) ? "" : e.Nombre + " · ") + Especie.Etapas[e.Etapa] + (e.Rama == "malo" ? " · rama oscura" : "") + " · Gen " + d.Generacion, 11, claro));
        cab.Children.Add(nom);
        sp.Children.Add(cab);

        sp.Children.Add(Fila(Arte.IReloj, string.Format("{0} · {1}", d.Edad, d.Falta()), claro));
        if (e.Etapa > 0)
        {
            sp.Children.Add(Fila(Arte.ITrofeo, string.Format("{0} victorias · XP {1}/{2}", d.Victorias, d.Xp, d.XpParaSubir), claro));
            sp.Children.Add(Fila(Arte.IBascula, d.Peso + " kg" + (d.Peso > d.PesoBase + 10 ? " (pasado de peso)" : ""), claro));
        }
        sp.Children.Add(Fila(Arte.IBrillo, string.Format("Colección {0}/{1}", d.Album.Count, Especie.Todas.Count), claro));
        if (d.Enfermo) sp.Children.Add(Fila(Arte.IEnfermo, "ENFERMO", Arte.Hex("7CFF7C")));
        else if (d.Durmiendo) sp.Children.Add(Fila(Arte.IZz, "Durmiendo", Arte.Hex("9FB2FF")));

        if (e.Etapa > 0)
        {
            var g = new Grid { Margin = new Thickness(0, 8, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            string[] nombres = { "HAMBRE", "ÁNIMO", "ENERGÍA" };
            double[] vals = { d.Hambre, d.Animo, d.Energia };
            for (int i = 0; i < 3; i++)
            {
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var n = Arte.Texto(nombres[i], 12, Colors.White); n.Margin = new Thickness(0, 2, 10, 2); n.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(n, i); g.Children.Add(n);
                FrameworkElement v;
                if (i < 2) v = (FrameworkElement)Arte.Corazones(vals[i]);
                else
                {
                    var b = new StackPanel { Orientation = Orientation.Horizontal };
                    b.Children.Add(Arte.Imagen(Arte.Icono(Arte.IRayo), 1));
                    var barra = Arte.Barra(vals[i] / 100, 80, Arte.Hex("FFD23F")); barra.Margin = new Thickness(4, 0, 0, 0); barra.VerticalAlignment = VerticalAlignment.Center;
                    b.Children.Add(barra); v = b;
                }
                v.VerticalAlignment = VerticalAlignment.Center; v.Margin = new Thickness(0, 2, 0, 2);
                Grid.SetRow(v, i); Grid.SetColumn(v, 1); g.Children.Add(v);
            }
            sp.Children.Add(g);
        }

        sp.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Arte.Hex("6E82FF")), Margin = new Thickness(0, 4, 0, 6) });

        Mascota m = menu != null ? menu.m : null;
        bool vivo = e.Etapa > 0;
        // Dos grupos: cuidarla y jugar. Limpiar y Curar solo salen cuando hacen falta.
        var cuidar = new UniformGrid { Columns = 2 };
        var jugar = new UniformGrid { Columns = 2 };
        Action<UniformGrid, int, string, bool, Action> op = (g, icono, texto, activo, accion) => g.Children.Add(Opcion(icono, texto, activo, accion, menu));
        op(cuidar, Arte.ICarne, "Comer", vivo, () => menu.Hecho(m.Comer()));
        op(cuidar, Arte.IGolosina, "Golosina", vivo, () => menu.Hecho(m.Golosina()));
        op(cuidar, Arte.IPelota, "Jugar", vivo, () => menu.Hecho(m.Jugar()));
        op(cuidar, d.Durmiendo ? Arte.ISol : Arte.ILuna, d.Durmiendo ? "Despertar" : "Dormir", vivo, () => { m.Luz(); menu.Close(); });
        if (d.Cacas.Count > 0) op(cuidar, Arte.IEscoba, "Limpiar (" + d.Cacas.Count + ")", true, () => { m.LimpiarTodo(); menu.Close(); });
        if (d.Enfermo) op(cuidar, Arte.IMedicina, "Curar", true, () => { m.Curar(); menu.Close(); });
        op(jugar, Arte.IEspada, "Batalla", vivo, () =>
        {
            if (d.Energia < 20) { menu.Hecho("Muy cansado para pelear."); return; }
            if (d.Enfermo) { menu.Hecho("Está enfermo: cúralo primero."); return; }
            menu.Close(); m.AbrirBatalla();
        });
        op(jugar, Arte.IRayo, "Duelo aéreo", vivo && PeleaEscritorio.Actual == null, () => menu.Hecho(m.EmpezarPelea(true)));
        op(jugar, Arte.IEstrella, "Carrera", vivo, () => { var r = m.PuedeCorrer(); if (r != null) { menu.Hecho(r); return; } menu.Close(); m.AbrirCarrera(); });
        op(jugar, Arte.IBrillo, "Vuelo", vivo, () => { var r = m.PuedeJugar(); if (r != null) { menu.Hecho(r); return; } menu.Close(); m.AbrirVuelo(false); });
        op(jugar, Arte.IPelota, "Resortera", vivo && PeleaEscritorio.Actual == null, () => menu.Hecho(m.EmpezarResortera(false)));
        op(jugar, Arte.ITrofeo, "Colección", true, () => { menu.Close(); m.AbrirColeccion(); });
        sp.Children.Add(cuidar);
        sp.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Arte.Hex("6E82FF")), Margin = new Thickness(0, 4, 0, 4) });
        sp.Children.Add(jugar);
        if (menu != null) { menu.aviso.Margin = new Thickness(0, 6, 0, 0); menu.aviso.Visibility = Visibility.Collapsed; sp.Children.Add(menu.aviso); }
        return Arte.Caja(sp);
    }

    void Hecho(string problema)
    {
        if (problema == null) { Close(); return; }
        aviso.Text = problema; aviso.Visibility = Visibility.Visible;
    }

    public static UIElement Opcion(int icono, string texto, bool activo, Action accion, Window ventana)
    {
        var cursor = Arte.Texto("►", 13, Arte.Hex("FFE45C"));
        cursor.Visibility = Visibility.Hidden; cursor.Margin = new Thickness(0, 0, 3, 0); cursor.VerticalAlignment = VerticalAlignment.Center;
        var lbl = Arte.Texto(texto, 13, activo ? Colors.White : Arte.Hex("6A72A8")); lbl.VerticalAlignment = VerticalAlignment.Center;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(0, 2, 10, 2) };
        sp.Children.Add(cursor);
        if (icono >= 0)
        {
            var i = Arte.Imagen(Arte.Icono(icono), 1); i.Margin = new Thickness(0, 0, 5, 0); i.VerticalAlignment = VerticalAlignment.Center;
            if (!activo) i.Opacity = 0.35;
            sp.Children.Add(i);
        }
        sp.Children.Add(lbl);
        if (activo && ventana != null)
        {
            sp.Cursor = Cursors.Hand;
            sp.MouseEnter += (s, e) => { cursor.Visibility = Visibility.Visible; lbl.Foreground = new SolidColorBrush(Arte.Hex("FFE45C")); };
            sp.MouseLeave += (s, e) => { cursor.Visibility = Visibility.Hidden; lbl.Foreground = Brushes.White; };
            sp.MouseLeftButtonUp += (s, e) => accion();
        }
        return sp;
    }
}

// ======================================================================= BATALLA
class Batalla : Window
{
    class Peleador
    {
        public Especie E; public string Nombre; public int Nivel; public double Hp, HpMax, Atk;
        public Image Img; public Border Barra; public TextBlock HpTxt;
        public TranslateTransform Mov = new TranslateTransform();
        public int Pose = -1;              // -1 = reposo animado
        public double Cx, Cy;              // centro del sprite en la arena
        public bool Volteado;
    }

    const int F = 4;                       // píxeles físicos por píxel de arte en la batalla
    readonly Mascota m; readonly Datos d; readonly Random rnd;
    readonly Peleador yo, rival;
    readonly TextBlock msg = Arte.Texto("", 14, Colors.White);
    readonly UniformGrid botones = new UniformGrid { Columns = 3, Margin = new Thickness(0, 8, 0, 0) };
    readonly Image efecto = new Image { Stretch = Stretch.Fill, Visibility = Visibility.Collapsed };
    readonly ScaleTransform efectoVoltear = new ScaleTransform(1, 1);
    readonly DispatcherTimer reposo = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
    readonly List<Movimiento> set;
    bool ocupado, terminado, gano, huyo;
    int xpGanada, paso;
    const double AnchoBarra = 110;
    double k;                              // DIP por píxel de arte

    public Batalla(Mascota mascota, Datos datos, Random r)
    {
        m = mascota; d = datos; rnd = r;
        k = Arte.Px(F);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = true; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        Title = "Batalla";
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var me = d.Esp;
        set = d.SetActivo();
        yo = new Peleador { E = me, Nombre = d.Nombre, Nivel = d.Nivel };
        var re = Especie.Rival(me, rnd);
        rival = new Peleador { E = re, Nombre = re.Nombre, Nivel = Math.Max(1, d.Nivel + rnd.Next(-1, 2)), Volteado = true };
        Stats(yo, me.Etapa, 0.8 + d.Animo / 250.0);
        Stats(rival, re.Etapa, 0.95);

        Content = Construir();
        Mensaje("¡Un " + rival.Nombre + " salvaje apareció!");
        PonerBotones(true);
        KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };   // Esc siempre sale (cuenta como huir)
        reposo.Tick += (s, e) => { paso++; Pose(yo); Pose(rival); if (paso % 8 == 0) Win.Adelgazar(); };   // ~4 s
        reposo.Start();
        ContentRendered += (s, e) => Mascota.Despues(300, Win.Adelgazar);
    }

    static void Stats(Peleador p, int etapa, double animo)
    {
        p.HpMax = p.Hp = 18 + p.Nivel * 4 + etapa * 8;
        p.Atk = (3 + p.Nivel * 1.2 + etapa * 2.5) * animo;
    }

    UIElement Construir()
    {
        double lado = 128 * k;
        var arena = new Canvas { Width = lado, Height = lado, ClipToBounds = true };
        var fondo = Arte.Imagen(Arte.Recorte("arena_" + d.Esp.Linea, 0, 0, 128, 128, 0), F);
        arena.Children.Add(fondo);

        // Plataformas del fondo: la nuestra abajo a la izquierda, la del rival arriba a la derecha.
        Colocar(arena, rival, 97, 54);
        Colocar(arena, yo, 40, 103);
        Info(arena, rival, 6, 6);
        Info(arena, yo, lado - 186, 68 * k);

        efecto.Width = efecto.Height = 32 * k;
        Arte.Escalar(efecto);
        efecto.RenderTransformOrigin = new Point(0.5, 0.5);
        efecto.RenderTransform = efectoVoltear;
        arena.Children.Add(efecto);

        msg.TextWrapping = TextWrapping.Wrap; msg.Width = lado - 40; msg.MinHeight = 36;
        var abajo = new StackPanel(); abajo.Children.Add(msg); abajo.Children.Add(botones);
        var todo = new StackPanel();
        todo.Children.Add(new Border { BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(3), Child = arena, Margin = new Thickness(0, 0, 0, 4) });
        todo.Children.Add(Arte.Caja(abajo));
        return new Border { Background = new SolidColorBrush(Arte.K), Padding = new Thickness(4), CornerRadius = new CornerRadius(6), Child = todo };
    }

    void Colocar(Canvas c, Peleador p, double pieX, double pieY)
    {
        p.Img = new Image { Stretch = Stretch.Fill, Width = 32 * k, Height = 32 * k };
        Arte.Escalar(p.Img);
        var tg = new TransformGroup();
        tg.Children.Add(new ScaleTransform(p.Volteado ? -1 : 1, 1, 16 * k, 16 * k));
        tg.Children.Add(p.Mov);
        p.Img.RenderTransform = tg;
        Canvas.SetLeft(p.Img, (pieX - 16) * k); Canvas.SetTop(p.Img, (pieY - 32) * k);
        p.Cx = pieX * k; p.Cy = (pieY - 14) * k;
        c.Children.Add(p.Img);
        Pose(p);
    }

    void Pose(Peleador p)
    {
        int cuadro = p.Pose >= 0 ? p.Pose : (p.Hp <= 0 ? 6 : paso % 2);
        p.Img.Source = Arte.Cuadro(p.E.Id, cuadro, 0);
    }

    void Info(Canvas c, Peleador p, double x, double y)
    {
        var sp = new StackPanel();
        var fila = new DockPanel();
        var lv = Arte.Texto("Lv" + p.Nivel, 13, Arte.K); DockPanel.SetDock(lv, Dock.Right); lv.Margin = new Thickness(8, 0, 0, 0);
        fila.Children.Add(lv);
        var ins = Arte.Imagen(Arte.Icono(Arte.Insignia(p.E.Linea)), 1); ins.Margin = new Thickness(0, 0, 4, 0);
        DockPanel.SetDock(ins, Dock.Left); fila.Children.Add(ins);
        fila.Children.Add(Arte.Texto(p.Nombre.ToUpper(), 13, Arte.K));
        sp.Children.Add(fila);
        var hp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
        hp.Children.Add(Arte.Texto("HP ", 11, Arte.Hex("C8571E")));
        p.Barra = Arte.Barra(1, AnchoBarra, Arte.Hex("4CD964"));
        hp.Children.Add(p.Barra); sp.Children.Add(hp);
        p.HpTxt = Arte.Texto("", 11, Arte.K); p.HpTxt.HorizontalAlignment = HorizontalAlignment.Right;
        sp.Children.Add(p.HpTxt);
        var b = new Border { Width = 180, Background = new SolidColorBrush(Arte.Hex("F8F4E0")), BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 5, 8, 5), Child = sp };
        Canvas.SetLeft(b, x); Canvas.SetTop(b, y); c.Children.Add(b);
        ActualizarHp(p);
    }

    void ActualizarHp(Peleador p)
    {
        double frac = Math.Max(0, p.Hp / p.HpMax);
        var lleno = (Border)p.Barra.Child;
        lleno.Background = new SolidColorBrush(Arte.Hex(frac > 0.5 ? "4CD964" : (frac > 0.2 ? "FFD23F" : "FF3B30")));
        lleno.BeginAnimation(WidthProperty, new DoubleAnimation(Math.Max(0, (AnchoBarra - 4) * frac), TimeSpan.FromMilliseconds(350)));
        p.HpTxt.Text = string.Format("{0}/{1}", (int)Math.Ceiling(Math.Max(0, p.Hp)), (int)p.HpMax);
    }

    void Mensaje(string t) { msg.Text = t; }

    void PonerBotones(bool turno)
    {
        botones.Children.Clear();
        if (terminado) { botones.Columns = 1; botones.Children.Add(MenuMascota.Opcion(-1, "Continuar", true, Close, this)); return; }
        botones.Columns = 2;
        for (int i = 0; i < set.Count; i++)
        {
            var mv = set[i]; int idx = i;
            var txt = mv.Nombre + (mv.Costo > 0 ? " · " + mv.Costo + " EN" : "");
            botones.Children.Add(MenuMascota.Opcion(Arte.Insignia(mv.Linea), txt, turno && d.Energia >= mv.Costo, () => Turno(idx), this));
        }
        botones.Children.Add(MenuMascota.Opcion(-1, "Huir", turno, () => Turno(-1), this));
    }

    // Ataque completo: prepara, golpea, el efecto vuela hacia el otro, el otro parpadea herido.
    void Atacar(Peleador a, Peleador b, string linea, int fila, Action alLlegar)
    {
        a.Pose = 4; Pose(a);
        Luego(220, () =>
        {
            a.Pose = 5; Pose(a);
            a.Mov.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, a.Volteado ? -14 : 14, TimeSpan.FromMilliseconds(110)) { AutoReverse = true });
            efectoVoltear.ScaleX = a.Volteado ? -1 : 1;
            efecto.Visibility = Visibility.Visible;
            int n = 0;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
            tm.Tick += (s, e) =>
            {
                if (cerrada) { tm.Stop(); return; }
                double f = n / 9.0;
                efecto.Source = Arte.Efecto(linea, fila, Math.Min(3, n / 2));
                Canvas.SetLeft(efecto, a.Cx + (b.Cx - a.Cx) * f - efecto.Width / 2);
                Canvas.SetTop(efecto, a.Cy + (b.Cy - a.Cy) * f - efecto.Height / 2);
                if (++n > 9)
                {
                    tm.Stop(); efecto.Visibility = Visibility.Collapsed;
                    a.Pose = -1; Pose(a);
                    alLlegar();
                }
            };
            tm.Start();
        });
    }

    void Herir(Peleador p, double dmg)
    {
        p.Hp -= dmg;
        p.Pose = 6; Pose(p);
        p.Img.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.15, TimeSpan.FromMilliseconds(70)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3) });
        ActualizarHp(p);
        Luego(450, () => { p.Pose = p.Hp <= 0 ? 6 : -1; Pose(p); });
    }

    // La ventaja se mide con el elemento del ATAQUE; si es de su propio elemento, pega 1.2×.
    double Dano(Peleador a, Peleador b, double base_, string lineaAtaque, out string extra)
    {
        extra = "";
        double dmg = a.Atk * base_;
        if (lineaAtaque == a.E.Linea) dmg *= 1.2;
        if (Especie.Ventaja(lineaAtaque, b.E.Linea)) { dmg *= 1.4; extra = " ¡Ventaja elemental!"; }
        else if (Especie.Ventaja(b.E.Linea, lineaAtaque)) { dmg *= 0.75; extra = " No le hizo mucho..."; }
        if (rnd.NextDouble() < 0.1) { dmg *= 1.8; extra += " ¡Golpe crítico!"; }
        return Math.Max(1, Math.Round(dmg));
    }

    void Turno(int accion)
    {
        if (ocupado || terminado) return;
        ocupado = true; PonerBotones(false);
        if (accion < 0 || accion >= set.Count)
        {
            if (rnd.NextDouble() < 0.7) { Mensaje("¡Escapaste sin problemas!"); huyo = true; Fin(); return; }
            Mensaje("¡No pudiste escapar!");
            Luego(900, AtacaRival); return;
        }
        var mv = set[accion];
        d.Energia = Datos.Lim(d.Energia - mv.Costo);
        Mensaje(yo.Nombre + " usó " + mv.Nombre.ToUpper() + "!");
        Atacar(yo, rival, mv.Linea, mv.Fila, () =>
        {
            if (rnd.NextDouble() > mv.Precision) Mensaje(yo.Nombre + " usó " + mv.Nombre.ToUpper() + "... ¡pero falló!");
            else
            {
                string extra;
                double dmg = Dano(yo, rival, (0.8 + rnd.NextDouble() * 0.4) * mv.Poder, mv.Linea, out extra);
                Herir(rival, dmg);
                Mensaje(string.Format("{0} usó {1}! (-{2}){3}", yo.Nombre, mv.Nombre.ToUpper(), dmg, extra));
            }
            if (rival.Hp <= 0)
            {
                Luego(900, () =>
                {
                    rival.Img.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(400)));
                    xpGanada = 8 + rival.Nivel * 4 + rival.E.Etapa * 3;
                    gano = true;
                    yo.Pose = 5; Pose(yo);
                    Mensaje(string.Format("¡{0} se debilitó! Ganaste {1} XP.", rival.Nombre, xpGanada));
                    Fin();
                });
                return;
            }
            Luego(1000, AtacaRival);
        });
    }

    void AtacaRival()
    {
        int fila = rnd.NextDouble() < 0.3 ? rival.E.FilaEspecial : 0;
        Mensaje(rival.Nombre + " usó " + rival.E.Ataque(fila).ToUpper() + "!");
        Atacar(rival, yo, rival.E.Linea, fila, () =>
        {
            if (rnd.NextDouble() < 0.1) Mensaje(rival.Nombre + " atacó... ¡pero falló!");
            else
            {
                string extra;
                double dmg = Dano(rival, yo, (0.7 + rnd.NextDouble() * 0.4) * (fila > 0 ? 1.4 : 1), rival.E.Linea, out extra);
                Herir(yo, dmg);
                Mensaje(string.Format("{0} usó {1}! (-{2}){3}", rival.Nombre, rival.E.Ataque(fila).ToUpper(), dmg, extra));
            }
            if (yo.Hp <= 0)
            {
                Luego(900, () => { Mensaje(yo.Nombre + " se debilitó... Perdiste."); Fin(); });
                return;
            }
            Luego(800, () => { ocupado = false; Mensaje("¿Qué hará " + yo.Nombre + "?"); PonerBotones(true); });
        });
    }

    void Fin() { terminado = true; ocupado = false; PonerBotones(false); }

    // Acción diferida de la batalla: si la ventana ya se cerró, no pasa nada (antes los ataques seguían solos).
    bool cerrada;
    void Luego(int ms, Action a) { Mascota.Despues(ms, () => { if (!cerrada) a(); }); }

    protected override void OnClosed(EventArgs e)
    {
        cerrada = true;
        base.OnClosed(e);
        reposo.Stop();
        if (m != null) m.TrasBatalla(gano, huyo || !terminado, xpGanada);
    }

    public static Batalla Muestra(Datos d) { return new Batalla(null, d, new Random(5)); }
    public bool Terminado { get { return terminado; } }
    public double RivalHp { get { return rival.Hp; } }
    public void ProbarTurno(int accion) { Turno(accion); }
}

// ======================================================================= VENTANAS (huevos, colección, ataques)
static class Ventanas
{
    public static readonly Color Claro = Arte.Hex("BFC8FF"), Amarillo = Arte.Hex("FFE45C"), Azul = Arte.Hex("6E82FF");

    // Ventana de diálogo 16-bit centrada; Esc cierra.
    public static void Estilo(Window w, string titulo)
    {
        w.Title = titulo;
        w.WindowStyle = WindowStyle.None; w.AllowsTransparency = true; w.Background = Brushes.Transparent;
        w.ShowInTaskbar = false; w.Topmost = true; w.ResizeMode = ResizeMode.NoResize; w.SizeToContent = SizeToContent.WidthAndHeight;
        w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        w.KeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); };
    }

    public static UIElement Titulo(string texto, string sub)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        sp.Children.Add(Arte.Texto(texto, 16, Colors.White));
        if (sub != null) { var s = Arte.Texto(sub, 11, Claro); s.TextWrapping = TextWrapping.Wrap; s.MaxWidth = 480; s.HorizontalAlignment = HorizontalAlignment.Left; sp.Children.Add(s); }
        return sp;
    }

    public static UIElement Seccion(string texto)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 10, 0, 6) };
        sp.Children.Add(Arte.Texto(texto, 13, Amarillo));
        sp.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Azul), Margin = new Thickness(0, 3, 0, 0) });
        return sp;
    }

    public static TextBlock Centro(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; t.TextAlignment = TextAlignment.Center; return t; }

    // Tarjeta clicable con borde que se ilumina al pasar el mouse.
    public static Border Tarjeta(UIElement contenido, bool resaltada, Action clic)
    {
        var normal = new SolidColorBrush(resaltada ? Amarillo : Color.FromArgb(160, 0x6E, 0x82, 0xFF));
        var b = new Border
        {
            Child = contenido, Margin = new Thickness(4), Padding = new Thickness(8, 6, 8, 6), CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(2), BorderBrush = normal, Background = new SolidColorBrush(Color.FromArgb(90, 0x08, 0x0C, 0x30))
        };
        if (clic != null)
        {
            b.Cursor = Cursors.Hand;
            b.MouseEnter += (s, e) => { b.BorderBrush = new SolidColorBrush(Amarillo); b.Background = new SolidColorBrush(Color.FromArgb(150, 0x2E, 0x44, 0xB8)); };
            b.MouseLeave += (s, e) => { b.BorderBrush = normal; b.Background = new SolidColorBrush(Color.FromArgb(90, 0x08, 0x0C, 0x30)); };
            b.MouseLeftButtonUp += (s, e) => clic();
        }
        return b;
    }
}

// Ponerle nombre: un cuadro de texto de 16 bits. Enter guarda, Esc cancela. Vacío = el nombre de su especie.
class PonerNombre : Window
{
    public PonerNombre(Datos d, Action<string> guardar)
    {
        Ventanas.Estilo(this, "Ponerle nombre");
        var sp = new StackPanel { MinWidth = 320 };
        sp.Children.Add(Ventanas.Titulo("PONLE NOMBRE",
            "Hasta " + Datos.MaxApodo + " letras. Si lo dejas vacío, se llama como su especie (" + d.Esp.Nombre + "). El nombre se queda aunque evolucione."));
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 8) };
        var img = Arte.Imagen(Arte.Cuadro(d.Id, 0, 0), 2); img.Margin = new Thickness(0, 0, 10, 0); img.VerticalAlignment = VerticalAlignment.Center;
        fila.Children.Add(img);
        var caja = new TextBox
        {
            Text = d.Apodo ?? "", MaxLength = Datos.MaxApodo, Width = 220, FontFamily = Arte.Fuente, FontSize = 16, FontWeight = FontWeights.Bold,
            Foreground = Brushes.White, Background = new SolidColorBrush(Arte.Hex("101436")), CaretBrush = new SolidColorBrush(Ventanas.Amarillo),
            BorderBrush = new SolidColorBrush(Ventanas.Amarillo), BorderThickness = new Thickness(2), Padding = new Thickness(6, 4, 6, 4),
            VerticalAlignment = VerticalAlignment.Center, AcceptsReturn = false
        };
        fila.Children.Add(caja);
        sp.Children.Add(fila);
        var botones = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        Action ok = () => { guardar(caja.Text); Close(); };
        botones.Children.Add(MenuMascota.Opcion(Arte.IFeliz, "Guardar", true, ok, this));
        botones.Children.Add(MenuMascota.Opcion(-1, "Cancelar", true, Close, this));
        sp.Children.Add(botones);
        Content = Arte.Caja(sp);
        caja.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; ok(); } };
        Loaded += (s, e) => { caja.Focus(); caja.SelectAll(); };
    }
}

// Elegir entre 3 huevos (la primera vez, y cada vez que pides uno nuevo).
class ElegirHuevo : Window
{
    readonly DispatcherTimer anim = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
    readonly List<Action> animar = new List<Action>();
    int paso;

    public ElegirHuevo(string[] lineas, bool desdeColeccion, Action<string> alElegir)
    {
        Ventanas.Estilo(this, "Elige tu huevo");
        var sp = new StackPanel();
        sp.Children.Add(Ventanas.Titulo("ELIGE TU HUEVO", desdeColeccion
            ? "Tu mascota actual se va a descansar a la reserva. Cada huevo trae una criatura de otro elemento."
            : "Cada huevo trae una criatura de otro elemento. Lo que salga después depende de cómo la cuides."));
        var fila = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var l in lineas)
        {
            var linea = l;
            var esp = Especie.Buscar(linea, 0, null);
            var img = Arte.Imagen(Arte.Cuadro(esp.Id, 0, 0), 4);
            bool encima = false;
            var c = new StackPanel { Width = 130 };
            c.Children.Add(img);
            c.Children.Add(Ventanas.Centro(Arte.Texto(esp.Nombre, 13, Colors.White)));
            var el = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) };
            el.Children.Add(Arte.Imagen(Arte.Icono(Arte.Insignia(linea)), 1));
            el.Children.Add(Arte.Texto(" " + Especie.Elemento[linea], 12, Ventanas.Claro));
            c.Children.Add(el);
            var t = Ventanas.Tarjeta(c, false, () => { anim.Stop(); alElegir(linea); Close(); });
            t.MouseEnter += (s, e) => encima = true;
            t.MouseLeave += (s, e) => encima = false;
            animar.Add(() => img.Source = Arte.Cuadro(esp.Id, encima ? 2 + paso % 2 : paso % 2, 0));
            fila.Children.Add(t);
        }
        sp.Children.Add(fila);
        if (!desdeColeccion) sp.Children.Add(Ventanas.Centro(Arte.Texto("Haz clic en uno", 11, Ventanas.Claro)));
        else sp.Children.Add(MenuMascota.Opcion(-1, "Cancelar", true, Close, this));
        Content = Arte.Caja(sp);
        anim.Tick += (s, e) => { paso++; foreach (var a in animar) a(); };
        anim.Start();
        Closed += (s, e) => anim.Stop();
    }
}

// Equipo (activa + reserva) y álbum de las 32 formas.
class Coleccion : Window
{
    readonly Mascota m; readonly Datos d; readonly List<KeyValuePair<string, Datos>> reserva;
    string porLiberar, aviso;

    public Coleccion(Mascota mascota, Datos datos, List<KeyValuePair<string, Datos>> enReserva)
    {
        m = mascota; d = datos; reserva = enReserva;
        Ventanas.Estilo(this, "Colección");
        Construir();
    }

    void Construir()
    {
        var sp = new StackPanel { Width = 488 };
        sp.Children.Add(Ventanas.Titulo("COLECCIÓN", "Sacar una de la reserva guarda la que tienes ahora. En la reserva no les da hambre ni envejecen."));
        if (aviso != null) { var a = Arte.Texto(aviso, 12, Arte.Hex("FF8080")); a.Margin = new Thickness(0, 0, 0, 6); sp.Children.Add(a); }

        sp.Children.Add(Ventanas.Seccion(string.Format("EQUIPO · {0}/{1} en reserva", reserva.Count, Mascota.MaxReserva)));
        var equipo = new WrapPanel();
        equipo.Children.Add(Ficha(d, null));
        foreach (var r in reserva) equipo.Children.Add(Ficha(r.Value, r.Key));
        if (reserva.Count < Mascota.MaxReserva)
        {
            var c = new StackPanel { Width = 92 };
            var huevo = Arte.Imagen(Arte.Cuadro("brasa_0_huevo", 0, 4), 2); huevo.HorizontalAlignment = HorizontalAlignment.Center;
            c.Children.Add(huevo);
            c.Children.Add(Ventanas.Centro(Arte.Texto("Huevo nuevo", 12, Colors.White)));
            c.Children.Add(Ventanas.Centro(Arte.Texto("eliges entre 3", 11, Ventanas.Claro)));
            equipo.Children.Add(Ventanas.Tarjeta(c, false, () => { Close(); if (m != null) m.PedirHuevo(true); }));
        }
        sp.Children.Add(equipo);

        sp.Children.Add(Ventanas.Seccion(string.Format("ÁLBUM · {0}/{1}", d.Album.Count, Especie.Todas.Count)));
        var album = new UniformGrid { Columns = 8 };
        foreach (var e in Especie.Orden)
        {
            bool tiene = d.Album.Contains(e.Id);
            var img = Arte.Imagen(Arte.Cuadro(e.Id, 0, tiene ? 0 : 4), 2);
            img.Margin = new Thickness(2);
            img.ToolTip = tiene ? e.Nombre + " · " + Especie.Etapas[e.Etapa] + (e.Rama == "malo" ? " (rama oscura)" : "") : "???  (" + Especie.Elemento[e.Linea] + ", " + Especie.Etapas[e.Etapa] + ")";
            ToolTipService.SetInitialShowDelay(img, 100);
            album.Children.Add(img);
        }
        sp.Children.Add(album);
        var abajo = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        if (m != null) abajo.Children.Add(MenuMascota.Opcion(Arte.IEspada, "Ataques de " + d.Nombre, true, () => { Close(); m.AbrirAtaques(); }, this));
        abajo.Children.Add(MenuMascota.Opcion(-1, "Cerrar", true, Close, this));
        sp.Children.Add(abajo);
        Content = Arte.Caja(sp);
    }

    UIElement Ficha(Datos x, string ruta)
    {
        bool activa = ruta == null;
        var e = x.Esp;
        var c = new StackPanel { Width = 92 };
        var img = Arte.Imagen(Arte.Cuadro(e.Id, 0, 0), 2); img.HorizontalAlignment = HorizontalAlignment.Center;
        c.Children.Add(img);
        c.Children.Add(Ventanas.Centro(Arte.Texto(x.Nombre, 12, Colors.White)));
        if (!string.IsNullOrEmpty(x.Apodo)) c.Children.Add(Ventanas.Centro(Arte.Texto(e.Nombre, 11, Ventanas.Claro)));
        c.Children.Add(Ventanas.Centro(Arte.Texto((e.Etapa > 0 ? "Lv " + x.Nivel + " · " : "") + Especie.Etapas[e.Etapa], 11, Ventanas.Claro)));
        if (activa) { c.Children.Add(Ventanas.Centro(Arte.Texto("EN USO", 11, Ventanas.Amarillo))); return Ventanas.Tarjeta(c, true, null); }

        var acciones = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        acciones.Children.Add(MenuMascota.Opcion(-1, "Sacar", true, () =>
        {
            Close();
            if (m == null) return;
            var r = m.Intercambiar(ruta);
            if (r != null) m.Decir(r, 90);   // si no se pudo, lo dice y nada cambió
        }, this));
        acciones.Children.Add(MenuMascota.Opcion(-1, porLiberar == ruta ? "¿Seguro?" : "Liberar", true, () =>
        {
            if (porLiberar != ruta) { porLiberar = ruta; Construir(); return; }
            porLiberar = null;
            var r = m != null ? m.Liberar(ruta) : null;
            if (r == null) reserva.RemoveAll(k => k.Key == ruta);
            else aviso = r;
            Construir();
        }, this));
        c.Children.Add(acciones);
        return Ventanas.Tarjeta(c, false, null);
    }
}

// Armar el set de 4 ataques con los desbloqueados.
class AtaquesVentana : Window
{
    readonly Mascota m; readonly Datos d;
    readonly List<string> set = new List<string>();
    readonly HashSet<string> desbloqueados;

    public AtaquesVentana(Mascota mascota, Datos datos)
    {
        m = mascota; d = datos;
        desbloqueados = d.Desbloqueados();
        foreach (var mv in d.SetActivo()) set.Add(mv.Clave);
        Ventanas.Estilo(this, "Ataques");
        Construir();
    }

    static UIElement Celda(Movimiento mv, bool abierto, string pista)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        var img = Arte.Imagen(Arte.Efecto(mv.Linea, mv.Fila, 2), 1);
        if (!abierto) img.Opacity = 0.25;
        img.Margin = new Thickness(0, 0, 4, 0); img.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(img);
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(Arte.Texto(abierto ? mv.Nombre : "???", 11, abierto ? Colors.White : Arte.Hex("6A72A8")));
        t.Children.Add(Arte.Texto(abierto ? string.Format(CultureInfo.InvariantCulture, "{0}× {1}EN {2}%", mv.Poder, mv.Costo, (int)(mv.Precision * 100)) : pista, 10, Ventanas.Claro));
        sp.ToolTip = abierto ? string.Format("{0} ({1}): poder {2}×, cuesta {3} de energía, acierta {4}%", mv.Nombre, Especie.Elemento[mv.Linea], mv.Poder, mv.Costo, (int)(mv.Precision * 100)) : pista;
        sp.Children.Add(t);
        return sp;
    }

    void Construir()
    {
        var e = d.Esp;
        var sp = new StackPanel { Width = 640 };
        sp.Children.Add(Ventanas.Titulo("ATAQUES DE " + e.Nombre.ToUpper(),
            "Elige hasta 4. Cada forma que consigues desbloquea ataques. Los de su elemento (" + Especie.Elemento[e.Linea] + ") pegan 1.2×; la ventaja elemental es del ataque."));

        sp.Children.Add(Ventanas.Seccion(string.Format("TU SET · {0}/4  (clic para quitar)", set.Count)));
        var slots = new UniformGrid { Columns = 2 };
        for (int i = 0; i < 4; i++)
        {
            if (i < set.Count)
            {
                var clave = set[i];
                slots.Children.Add(Ventanas.Tarjeta(Celda(Movimiento.De(clave), true, null), true, () => { set.Remove(clave); Construir(); }));
            }
            else slots.Children.Add(Ventanas.Tarjeta(Arte.Texto("— vacío —", 12, Arte.Hex("6A72A8")), false, null));
        }
        sp.Children.Add(slots);

        sp.Children.Add(Ventanas.Seccion(string.Format("DESBLOQUEADOS · {0}/16  (clic para agregar)", desbloqueados.Count)));
        foreach (var linea in Especie.Lineas)
        {
            var fila = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var ins = Arte.Imagen(Arte.Icono(Arte.Insignia(linea)), 2); ins.VerticalAlignment = VerticalAlignment.Center; ins.Margin = new Thickness(0, 0, 6, 0);
            ins.ToolTip = Especie.Elemento[linea];
            DockPanel.SetDock(ins, Dock.Left); fila.Children.Add(ins);
            var celdas = new UniformGrid { Columns = 4 };
            for (int f = 0; f < 4; f++)
            {
                var mv = new Movimiento { Linea = linea, Fila = f };
                bool abierto = desbloqueados.Contains(mv.Clave), usado = set.Contains(mv.Clave);
                var quien = Especie.QuienDesbloquea(linea, f);
                var celda = Celda(mv, abierto, quien != null ? "Consigue a " + (d.Album.Contains(quien.Id) ? quien.Nombre : "???") : "");
                Action clic = null;
                if (abierto && !usado && set.Count < 4) { var clave = mv.Clave; clic = () => { set.Add(clave); Construir(); }; }
                var t = Ventanas.Tarjeta(celda, usado, clic);
                t.Padding = new Thickness(4, 4, 4, 4); t.Margin = new Thickness(2);
                celdas.Children.Add(t);
            }
            fila.Children.Add(celdas);
            sp.Children.Add(fila);
        }

        var botones = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        botones.Children.Add(MenuMascota.Opcion(-1, "Guardar", set.Count > 0, () => { if (m != null) m.CambiarSet(new List<string>(set)); Close(); }, this));
        botones.Children.Add(MenuMascota.Opcion(-1, "Por defecto", true, () => { if (m != null) m.CambiarSet(new List<string>()); Close(); }, this));
        botones.Children.Add(MenuMascota.Opcion(-1, "Cancelar", true, Close, this));
        sp.Children.Add(botones);
        Content = Arte.Caja(sp);
    }
}

// ======================================================================= WIN32
static class Win
{
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    // Posición y tamaño reales de la ventana según Windows (píxeles físicos), para las pruebas.
    public static string Rectangulo(IntPtr h) { RECT r; if (!GetWindowRect(h, out r)) return "?"; return string.Format("({0},{1}) {2}x{3} px", r.L, r.T, r.R - r.L, r.B - r.T); }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr proceso);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO p);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    // Cursor en DIP (las unidades de WPF).
    public static Point Cursor()
    {
        POINT p; if (!GetCursorPos(out p)) return new Point(-9999, -9999);
        return new Point(p.X / Arte.Dpi, p.Y / Arte.Dpi);
    }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cb; public RECT mon, work; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

    // Milisegundos desde la última vez que tocaste teclado o mouse.
    public static long InactivoMs()
    {
        var l = new LASTINPUTINFO { cbSize = 8 };
        if (!GetLastInputInfo(ref l)) return 0;
        return unchecked((uint)Environment.TickCount - l.dwTime);
    }

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr despues, int x, int y, int cx, int cy, uint flags);
    // Mueve la ventana en un solo paso: cambiar Left y luego Top son dos movimientos (y dos redibujos).
    // WPF se entera solo de la nueva posición (actualiza Left y Top al recibir WM_MOVE).
    // Compara con la última posición pedida (WPF guarda la redondeada a píxeles: 377.6 en vez de 378 al 125 %).
    public static void Mover(Window w, IntPtr h, double l, double t, ref double ultL, ref double ultT)
    {
        if (h == IntPtr.Zero) { if (w.Left != l) w.Left = l; if (w.Top != t) w.Top = t; ultL = double.NaN; return; }
        if (l == ultL && t == ultT) return;
        ultL = l; ultT = t;
        SetWindowPos(h, IntPtr.Zero, (int)Math.Round(l * Arte.Dpi), (int)Math.Round(t * Arte.Dpi), 0, 0, 0x1 | 0x4 | 0x10 | 0x200);   // sin tamaño, orden ni foco
    }

    // Sin robar el foco y fuera de Alt+Tab.
    public static void SinFoco(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000 | 0x00000080);
    }

    // Que los clics la atraviesen (en --medir: las ventanas de los juegos no deben estorbar en tu pantalla).
    public static void Atravesable(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x08000000 | 0x00000080 | 0x00000020);
    }

    // Recoge seguido la basura reciente (generación 0), que en esta app es poquita y se recoge en microsegundos.
    // Si se deja, .NET la acumula hasta llenar 6 MB y en ese recorrido toca 6 MB de páginas nuevas: eso era lo que
    // hacía subir la memoria del Administrador de tareas de 4 a 12 MB entre limpieza y limpieza.
    public static bool SinRecoger;          // solo para medir la diferencia (--medir ... sin-recoger)
    public static void RecogerBasura() { if (!SinRecoger) GC.Collect(0, GCCollectionMode.Forced, false); }

    // Libera lo que WPF ya no usa y devuelve a Windows las páginas inactivas.
    public static void Adelgazar()
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        try { EmptyWorkingSet(GetCurrentProcess()); } catch { }
    }

    public static bool HayPantallaCompleta(IntPtr propia)
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == propia) return false;
        var cls = new System.Text.StringBuilder(64);
        GetClassName(fg, cls, 64);
        var c = cls.ToString();
        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return false;
        if ((GetWindowLong(fg, -16) & 0x00C00000) == 0x00C00000) return false;
        RECT r;
        if (!GetWindowRect(fg, out r)) return false;
        var mi = new MONITORINFO { cb = Marshal.SizeOf(typeof(MONITORINFO)) };
        if (!GetMonitorInfo(MonitorFromWindow(fg, 2), ref mi) || (mi.flags & 1) == 0) return false;
        return r.L <= mi.mon.L && r.T <= mi.mon.T && r.R >= mi.mon.R && r.B >= mi.mon.B;
    }
}

// ======================================================================= VISTA PREVIA (--vista)
static class Vista
{
    public static void Generar()
    {
        Arte.Dpi = 1;
        var d = new Datos { Id = "marea_3_coralix", Nivel = 6, Xp = 40, Victorias = 4, Hambre = 55, Animo = 85, Energia = 60, Peso = 14, Nacio = DateTime.Now.AddHours(-30), UltimaEvo = DateTime.Now.AddHours(-20) };
        d.Cacas.Add(1);
        Png(new Border { Padding = new Thickness(10), Background = new SolidColorBrush(Arte.Hex("101010")), Child = MenuMascota.Construir(d, null) }, "vista_menu.png");

        var b = Batalla.Muestra(d);
        var cont = (UIElement)b.Content; b.Content = null;
        Png(new Border { Padding = new Thickness(10), Background = new SolidColorBrush(Arte.Hex("101010")), Child = cont }, "vista_batalla.png");

        var dd = new Datos { Id = "brasa_2_brasito", Nivel = 3 };
        foreach (var a in new[] { "brasa_0_huevo", "brasa_1_pixi", "brasa_2_brasito", "marea_0_huevo", "marea_1_gotin", "marea_2_aletin", "marea_3_coralix" }) dd.Anotar(a);
        dd.Set.Add("brasa:1"); dd.Set.Add("marea:0");
        var res = new List<KeyValuePair<string, Datos>> { new KeyValuePair<string, Datos>("a", new Datos { Id = "marea_3_coralix", Nivel = 6 }), new KeyValuePair<string, Datos>("b", new Datos { Id = "bosque_0_huevo" }) };
        PngDe(new ElegirHuevo(new[] { "brasa", "marea", "tormenta" }, false, l => { }), "vista_huevos.png");
        PngDe(new Coleccion(null, dd, res), "vista_coleccion.png");
        PngDe(new AtaquesVentana(null, dd), "vista_ataques.png");
        PngDe(new AjustesVentana(null), "vista_ajustes.png");
        var aj = new AjustesVentana(null);
        var rc = new Respaldo.Contenido { Mascota = new Datos { Id = "brasa_4_aurodrake", Nivel = 14, Apodo = "Chispa", Guardado = new DateTime(2026, 12, 8, 18, 30, 0) }, Reserva = 2 };
        aj.MostrarRecuperar(rc);
        PngDe(aj, "vista_ajustes_recuperar.png");
    }

    static void PngDe(Window w, string nombre)
    {
        var c = (UIElement)w.Content; w.Content = null;
        Png(new Border { Padding = new Thickness(10), Background = new SolidColorBrush(Arte.Hex("101010")), Child = c }, nombre);
    }

    // Pelea sola hasta terminar y anota en log.txt la memoria y el resultado.
    public static void ProbarBatalla()
    {
        var app = new Application();
        var d = new Datos { Id = "tormenta_4_tempestad", Nivel = 8, Energia = 100, Animo = 90 };
        var b = Batalla.Muestra(d);
        int turnos = 0; long pico = 0;
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3200) };
        tm.Tick += (s, e) =>
        {
            pico = Math.Max(pico, System.Diagnostics.Process.GetCurrentProcess().WorkingSet64);
            if (b.Terminado || ++turnos > 25)
            {
                tm.Stop();
                File.AppendAllText(Path.Combine(Mascota.Dir, "log.txt"), string.Format("{0:s} prueba batalla: {1} turnos, terminada {2}, pico {3} MB\r\n", DateTime.Now, turnos, b.Terminado, pico / 1048576));
                b.Close(); app.Shutdown();
                return;
            }
            b.ProbarTurno(turnos % 3 == 0 ? 1 : 0);
        };
        b.Loaded += (s, e) => tm.Start();
        app.Run(b);
    }

    static void Png(FrameworkElement el, string nombre)
    {
        el.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        el.Arrange(new Rect(el.DesiredSize));
        el.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(el.ActualWidth), (int)Math.Ceiling(el.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(el);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var f = File.Create(Path.Combine(Mascota.Dir, nombre))) enc.Save(f);
    }
}

// ======================================================================= PELEA EN EL ESCRITORIO
// Dos Pixbeasts adultas se agarran a golpes volando por todo el escritorio. Cada luchador es una ventanita
// transparente que se mueve por la pantalla; los proyectiles y los objetos pesados son ventanitas aparte.
// La coreografía la arma un "guion" (un iterador de C#: cada yield return = cuántos tics esperar) que elige
// al azar entre disparos, combos, pelea aérea, agarres, choques, objetos pesados, especiales y rebotes en la pared.
// Hojas por especie (8 cuadros de 32x32 cada una):
//   vuelo     0-3 aletear, 4 planear, 5 en picada, 6 subir, 7 flotar
//   combate   0 guardia, 1 esquiva, 2 embestida, 3 cabezazo, 4 preparar lanzamiento, 5 lanzar, 6 sale volando, 7 mareado
//   combate2  0-1 cargar poder, 2 aliento, 3 coletazo giratorio, 4 provocar, 5-6 victoria, 7 derrotado
//   punos     0 guardia, 1 jab, 2 recto, 3-4 gancho, 5-6 uppercut, 7 ráfaga
//   patadas   0 frontal, 1 alta, 2 voladora, 3 giratoria, 4 pisotón, 5 coletazo, 6 barrida, 7 colazo de arriba
//   agarre    0 lanzarse a agarrar, 1 sujetar, 2 alzar, 3 girar, 4 aventar, 5 azotar, 6 forcejeo, 7 empujón
//   recibir   0 golpe en la cara, 1 en la panza, 2 sale disparado arriba, 3 da vueltas, 4 aplastado, 5 rebota, 6 colgando, 7 se levanta
//   danio     0-1 leve, 2-3 medio, 4-5 grave, 6 volando con daño medio, 7 volando con daño grave
//   defensa   0 bloqueo, 1 bloqueo empujado, 2 desvío, 3 agacharse, 4 a un lado, 5 contragolpe, 6 atrapar, 7 batear
//   remate    0 clavado, 1 golpe al suelo, 2 puñetazo misil, 3 uppercut giratorio, 4 levantar, 5 cargar, 6 aventar, 7 noqueado
//   aereo     0 embestida, 1 mortal, 2 hachazo, 3 ráfaga de alas, 4 meteoro, 5 tirabuzón, 6 recuperarse, 7 cae en picada
//   elemento  0-1 puño elemental, 2 patada, 3 tajo, 4 cola, 5 pose de poder, 6 embestida elemental, 7 pisotón elemental
//   bordes    0 pegado a la pared izquierda, 1 patada desde la pared, 2 colgando de una orilla, 3 subir, 4 resbalar,
//             5 estampado contra la pared derecha, 6 se despega y cae, 7 se asoma
//   llaves    0 llave al cuello, 1 abrazo de oso, 2 tirar por encima del hombro, 3 piledriver, 4-5 recibirlas, 6 zafarse, 7 rendirse
//   esquivas  0 rodar, 1 mortal atrás, 2 borrón, 3 finta, 4 retroceder, 5 saltar encima, 6 barrerse, 7 aterrizar
//   emociones 0 provocar, 1 furia, 2 sonrisa, 3 sorpresa, 4 segundo aire, 5 jadeando, 6 llorando, 7 dar la mano
static class Pelea
{
    public const int Fis = 3;
    public static BitmapSource Prop(string hoja, int i) { return Arte.Recorte(hoja, (i % 8) * 16, (i / 8) * 16, 16, 16, 0); }
    public static BitmapSource Grande(string hoja, int i) { return Arte.Recorte(hoja, (i % 4) * 32, (i / 4) * 32, 32, 32, 0); }
    static readonly string[] basicas = { "vuelo", "punos", "recibir", "combate", "danio" };
    // Una especie entra a la rotación cuando tiene sus hojas de pelea.
    public static bool Puede(string id)
    {
        foreach (var h in basicas) if (!Arte.Tiene(id + "_" + h)) return false;
        return Arte.Tiene("golpes_efectos") && Arte.Tiene("proyectiles");
    }
    public static List<Especie> Luchadores()
    {
        var l = new List<Especie>();
        foreach (var e in Especie.Orden) if (e.Etapa >= 3 && Puede(e.Id)) l.Add(e);
        return l;
    }
}

// Lo que cada elemento lanza y suelta: bola giratoria, chispa, explosión, tajo, trozos (escamas, cuernos...) y aura.
class Elem
{
    public BitmapSource[] Bola, Aura; public BitmapSource Chispa, Explosion, Corte, Trozo1, Trozo2;
    static BitmapSource[] Serie(string h, int desde, int n) { var r = new BitmapSource[n]; for (int i = 0; i < n; i++) r[i] = Pelea.Prop(h, desde + i); return r; }
    public static Elem De(string linea)
    {
        var e = new Elem();
        string p = "proyectiles", g = "golpes_efectos", c = "combate_efectos2", r = "rayos_efectos", h = "hojas_efectos";
        e.Aura = Arte.Tiene(c) ? Serie(c, 24, 4) : Serie(p, 24, 1);
        if (linea == "brasa") { e.Bola = Serie(p, 0, 4); e.Chispa = Pelea.Prop(p, 6); e.Explosion = Pelea.Prop(p, 7); e.Corte = Pelea.Prop(c, 0); e.Trozo1 = Pelea.Prop(g, 8); e.Trozo2 = Pelea.Prop(g, 10); }
        else if (linea == "marea") { e.Bola = Serie(p, 8, 4); e.Chispa = Pelea.Prop(p, 12); e.Explosion = Pelea.Prop(p, 13); e.Corte = Pelea.Prop(c, 4); e.Trozo1 = Pelea.Prop(g, 9); e.Trozo2 = Pelea.Prop(g, 11); }
        else if (linea == "tormenta" && Arte.Tiene(r)) { e.Bola = Serie(r, 0, 4); e.Chispa = Pelea.Prop(r, 4); e.Explosion = Pelea.Prop(r, 7); e.Corte = Pelea.Prop(r, 5); e.Trozo1 = Pelea.Prop(r, 16); e.Trozo2 = Pelea.Prop(r, 18); e.Aura = Serie(r, 24, 4); }
        else if (linea == "bosque" && Arte.Tiene(h)) { e.Bola = Serie(h, 0, 4); e.Chispa = Pelea.Prop(h, 12); e.Explosion = Pelea.Prop(h, 14); e.Corte = Pelea.Prop(h, 12); e.Trozo1 = Pelea.Prop(h, 16); e.Trozo2 = Pelea.Prop(h, 17); e.Aura = Serie(h, 24, 4); }
        else { e.Bola = new[] { Pelea.Prop(p, 23) }; e.Chispa = Pelea.Prop(g, 1); e.Explosion = Pelea.Prop(g, 2); e.Corte = Pelea.Prop(g, 3); e.Trozo1 = Pelea.Prop(g, 31); e.Trozo2 = Pelea.Prop(g, 30); }
        return e;
    }

    // Si la especie tiene su propia hoja de efectos (<especie>_efectos.png, 16x16 en 8x4, mismo orden que
    // rayos_efectos: 0-3 bola, 4 chispa, 5 tajo, 7 explosión, 16 y 18 trozos, 24-27 aura), usa esa.
    // Así Aurodrake lanza fuego solar dorado y no el fuego azul de Dracoryx.
    public static Elem De(Especie esp)
    {
        string h = esp.Id + "_efectos";
        if (!Arte.Tiene(h)) return De(esp.Linea);
        return new Elem
        {
            Bola = Serie(h, 0, 4), Chispa = Pelea.Prop(h, 4), Corte = Pelea.Prop(h, 5), Explosion = Pelea.Prop(h, 7),
            Trozo1 = Pelea.Prop(h, 16), Trozo2 = Pelea.Prop(h, 18), Aura = Serie(h, 24, 4)
        };
    }
}

// Ventanita transparente con un sprite que se mueve por la pantalla. X, Y = centro del sprite (DIP).
class Flotante : Window
{
    public readonly Canvas Lienzo = new Canvas();
    public readonly Image Img = new Image { Stretch = Stretch.Fill };
    readonly ScaleTransform escala = new ScaleTransform(1, 1);
    readonly RotateTransform rota = new RotateTransform(0);
    public double X, Y, Vx, Vy, Giro, Arco, AltoArco, Bob, Grav = 1.1;
    public int Dir = 1, Mover, MoverTotal, Temblor;
    public bool Balistico, Libre;
    public readonly double Lado;                // lado del sprite, en unidades del juego (sin la escala)
    // Escala de la pelea: se juega en una "pantalla virtual" del tamaño de la real dividida entre Escala,
    // y todo se dibuja multiplicado por Escala. Así luchadores, distancias y efectos crecen juntos.
    public double Escala { get; private set; }
    public readonly double AnchoBase, AltoBase;
    public static readonly Random Azar = new Random();

    // Cambia de tamaño a media pelea: la misma posición en la pantalla, en la pantalla virtual de la escala nueva.
    public void CambiarEscala(double nueva)
    {
        if (nueva == Escala) return;
        var wa = SystemParameters.WorkArea;
        double f = Escala / nueva;
        X = wa.Left + (X - wa.Left) * f; Y = wa.Top + (Y - wa.Top) * f;
        Vx *= f; Vy *= f; AltoArco *= f;   // un movimiento a medias sigue llegando al mismo punto de la pantalla
        Escala = nueva;
        Width = AnchoBase * nueva; Height = AltoBase * nueva;
        Lienzo.RenderTransform = nueva == 1 ? null : new ScaleTransform(nueva, nueva);
        Colocar();
    }

    public Flotante(double ancho, double alto, int pixeles, int fis) : this(ancho, alto, pixeles, fis, 1) { }
    public Flotante(double ancho, double alto, int pixeles, int fis, double escala)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; ShowActivated = false;
        Opacity = Ajustes.Alfa;
        Escala = escala; AnchoBase = ancho; AltoBase = alto;
        Width = ancho * escala; Height = alto * escala;
        if (escala != 1) Lienzo.RenderTransform = new ScaleTransform(escala, escala);
        Lado = Arte.Px(pixeles * fis);
        Img.Width = Img.Height = Lado;
        Arte.Escalar(Img);
        Img.RenderTransformOrigin = new Point(0.5, 0.5);
        var tg = new TransformGroup(); tg.Children.Add(this.escala); tg.Children.Add(rota); Img.RenderTransform = tg;
        Canvas.SetLeft(Img, (ancho - Lado) / 2); Canvas.SetTop(Img, (alto - Lado) / 2);
        Lienzo.Children.Add(Img);
        Content = Lienzo;
        SourceInitialized += (s, e) => { Win.SinFoco(this); hwnd = new WindowInteropHelper(this).Handle; };
    }
    IntPtr hwnd;

    public void Ver(BitmapSource b) { if (!ReferenceEquals(Img.Source, b)) Img.Source = b; }
    // Ir a (tx, ty) en n tics, con un arco hacia arriba de 'arco' DIP.
    public void IrA(double tx, double ty, int n, double arco) { n = Math.Max(1, n); Vx = (tx - X) / n; Vy = (ty - Y) / n; Mover = MoverTotal = n; AltoArco = arco; Balistico = false; }
    // Sale disparado con gravedad.
    public void Lanzar(double vx, double vy, double grav) { Vx = vx; Vy = vy; Grav = grav; Mover = 0; Arco = 0; Balistico = true; }
    public void Fijar(double x, double y) { X = x; Y = y; Mover = 0; Balistico = false; Arco = 0; Vx = Vy = 0; }

    public void Paso()
    {
        if (Mover > 0)
        {
            X += Vx; Y += Vy; Mover--;
            Arco = AltoArco * Math.Sin(Math.PI * (MoverTotal - Mover) / MoverTotal);
            if (Mover == 0) { Vx = Vy = 0; Arco = 0; }
        }
        else if (Balistico) { Vy += Grav; X += Vx; Y += Vy; }
    }

    public void Colocar()
    {
        double sx = Dir < 0 ? -1 : 1;
        if (escala.ScaleX != sx) escala.ScaleX = sx;
        if (rota.Angle != Giro) rota.Angle = Giro;
        double dx = 0, dy = 0;
        if (Temblor > 0) { Temblor--; dx = Azar.Next(-3, 4); dy = Azar.Next(-3, 4); }
        var wa = SystemParameters.WorkArea;
        double sx2 = wa.Left + (X - wa.Left) * Escala, sy2 = wa.Top + (Y - Arco - Bob - wa.Top) * Escala;
        double l = Math.Round(sx2 - Width / 2 + dx), tp = Math.Round(sy2 - Height / 2 + dy);
        Win.Mover(this, hwnd, l, tp, ref ultL, ref ultT);
    }
    double ultL = double.NaN, ultT = double.NaN;

    // La pantalla virtual donde se mueve (igual a la real cuando Escala = 1).
    public Rect Zona { get { var wa = SystemParameters.WorkArea; return new Rect(wa.Left, wa.Top, wa.Width / Escala, wa.Height / Escala); } }
    public double APantalla(double vx) { var wa = SystemParameters.WorkArea; return wa.Left + (vx - wa.Left) * Escala; }
    public double DePantalla(double px) { var wa = SystemParameters.WorkArea; return wa.Left + (px - wa.Left) / Escala; }
}

// Un proyectil o un objeto pesado que vuela (gira de 90 en 90 para que el pixel art se vea nítido).
class Bala : Flotante
{
    public BitmapSource[] C; public int T, GiroCada; public bool AutoQuitar;
    public Bala(BitmapSource[] c, int pixeles, double tam) : this(c, pixeles, tam, Pelea.Fis) { }
    public Bala(BitmapSource[] c, int pixeles, double tam, int fis) : this(c, pixeles, tam, fis, 1) { }
    public Bala(BitmapSource[] c, int pixeles, double tam, int fis, double escala) : base(tam, tam, pixeles, fis, escala) { C = c; Ver(c[0]); IsHitTestVisible = false; }
    public void Tic()
    {
        T++; Paso();
        if (C.Length > 1) Ver(C[(T / 2) % C.Length]);
        if (GiroCada != 0 && T % Math.Abs(GiroCada) == 0) Giro = (Giro + (GiroCada > 0 ? 90 : 270)) % 360;
        Colocar();
    }
}

class Luchador : Flotante
{
    public readonly Especie E; public readonly string Id; public readonly Elem El;
    public double Hp = 100, Fuerza = 1;
    public bool Vuela = true, Mia, Segundo;
    public int Pared; public double Piso = -1;     // avisos de choque (los consume el guion)
    public string Hoja { get { return hoja; } }
    string hoja = ""; int cuadro, t, desde, cada = 2; int[] ciclo;
    readonly Border relleno, globo;
    string colorBarra = "";
    int globoHasta;
    class Chispa { public FrameworkElement I; public double X, Y, Vx, Vy, G; public int Vida, Max; public BitmapSource[] C; }
    readonly List<Chispa> chispas = new List<Chispa>();
    static readonly int[] Aleteo = { 0, 1, 2, 3 };

    public Luchador(Especie e, bool mia, double escala) : base(210, 200, 32, Pelea.Fis, escala)
    {
        E = e; Id = e.Id; Mia = mia; El = Elem.De(e);
        Img.Cursor = Cursors.Hand;
        relleno = new Border { Height = 4, Width = 52, HorizontalAlignment = HorizontalAlignment.Left };
        var barra = new Border { Width = 56, Height = 8, Background = new SolidColorBrush(Arte.Hex("2A2238")), BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(2), Child = relleno };
        barra.IsHitTestVisible = false;
        Canvas.SetLeft(barra, (AnchoBase - 56) / 2); Canvas.SetTop(barra, (AltoBase - Lado) / 2 - 14);
        Lienzo.Children.Add(barra);
        globo = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4), Padding = new Thickness(4, 2, 4, 2), Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        Lienzo.Children.Add(globo);
        Reposo();
    }

    public double Suelo { get { return Zona.Bottom + 4 / Escala - Lado / 2; } }
    public bool EnSuelo { get { return Y >= Suelo - 2; } }

    public void Pose(string h, int c) { ciclo = null; Poner(h, c); }
    public void Ciclo(string h, int[] cs, int cadaTics) { ciclo = cs; cada = cadaTics; desde = t; Poner(h, cs[0]); }
    void Poner(string h, int c)
    {
        hoja = h; cuadro = c;
        string n = h == "" ? Id : Id + "_" + h;
        // Si falta una hoja, usa la normal: 6 dolor, 4 preparar, 5 golpe, 0-1 quieto.
        if (h != "" && !Arte.Tiene(n)) { n = Id; c = (h == "recibir" || h == "danio") ? 6 : (h == "vuelo" || h == "emociones" || h == "esquivas" || h == "bordes") ? c % 2 : (c == 0 || (h == "combate" && c == 4)) ? 4 : 5; }
        Ver(Arte.Recorte(n, c * 32, 0, 32, 32, 0));
    }

    // Quieto según cuánto daño lleva: cada vez más golpeado.
    public void Reposo()
    {
        Giro = 0;
        if (Vuela && !EnSuelo) { if (Hp < 25) Pose("danio", 7); else if (Hp < 50) Pose("danio", 6); else Ciclo("vuelo", Aleteo, 2); }
        else if (Hp < 25) Ciclo("danio", new[] { 4, 5 }, 5);
        else if (Hp < 50) Ciclo("danio", new[] { 2, 3 }, 6);
        else if (Hp < 75) Ciclo("danio", new[] { 0, 1 }, 6);
        else Pose("punos", 0);
    }

    public void Tic()
    {
        t++;
        Paso();
        var wa = Zona;
        if (!Libre)
        {
            double minX = wa.Left + Lado / 2, maxX = wa.Right - Lado / 2;
            if (X < minX) { X = minX; if (Balistico && Vx < -4) { Pared = -1; Vx = 0; } }
            if (X > maxX) { X = maxX; if (Balistico && Vx > 4) { Pared = 1; Vx = 0; } }
            if (Y < wa.Top + Lado / 2 + 20) { Y = wa.Top + Lado / 2 + 20; if (Vy < 0) Vy = 0; }
            if (Y > Suelo) { Y = Suelo; if (Balistico) { Piso = Vy; Balistico = false; Vx = Vy = 0; } }
        }
        if (ciclo != null) { int k = ((t - desde) / cada) % ciclo.Length; if (ciclo[k] != cuadro) Poner(hoja, ciclo[k]); }
        // Flota suave en el aire; en guardia, rebota.
        Bob = (Vuela && !EnSuelo && Mover == 0 && !Balistico) ? Math.Sin(t / 5.0) * 4 : (hoja == "punos" && cuadro == 0) ? ((t / 4) % 2) * Arte.Px(3) : 0;
        // Los golpes se notan: humo y sudor cuando ya va muy dañado.
        if (Hp < 50 && Hp > 0 && t % 45 == 0) Brotar(Pelea.Prop("golpes_efectos", 20), 2, -Dir * 10, -Lado / 2, -Dir * 0.3, -0.8, 26, 0);
        if (Hp < 25 && Hp > 0 && t % 35 == 17) Brotar(Pelea.Prop("golpes_efectos", 12), 2, Dir * 16, -Lado / 2 + 6, Dir * 0.6, -0.5, 20, 0.1);
        MoverChispas();
        if (globo.Visibility == Visibility.Visible && t > globoHasta) globo.Visibility = Visibility.Collapsed;
        double frac = Math.Max(0, Hp) / 100;
        relleno.Width = 52 * frac;
        var col = frac > 0.5 ? "5CE65C" : frac > 0.25 ? "FFD23F" : "FF4B4B";
        if (col != colorBarra) { colorBarra = col; relleno.Background = new SolidColorBrush(Arte.Hex(col)); }
        Colocar();
    }

    // Efecto pegado al luchador: (dx, dy) desde el centro del sprite, en la pantalla.
    public void Brotar(BitmapSource b, int fis, double dx, double dy, double vx, double vy, int vida, double g) { Brotar(new[] { b }, fis, dx, dy, vx, vy, vida, g); }
    public void Brotar(BitmapSource[] c, int fis, double dx, double dy, double vx, double vy, int vida, double g)
    {
        if (chispas.Count >= 10) { Lienzo.Children.Remove(chispas[0].I); chispas.RemoveAt(0); }
        var im = Arte.Imagen(c[0], fis); im.IsHitTestVisible = false;
        var ch = new Chispa { I = im, X = AnchoBase / 2 + dx - im.Width / 2, Y = AltoBase / 2 + dy - im.Height / 2, Vx = vx, Vy = vy, G = g, Max = vida, C = c };
        Canvas.SetLeft(im, ch.X); Canvas.SetTop(im, ch.Y);
        Lienzo.Children.Add(im);
        chispas.Add(ch);
    }

    // El número de daño sube y se desvanece.
    public void Numero(int n)
    {
        if (n <= 0) return;
        var tb = Arte.Texto("-" + n, n >= 10 ? 15 : 12, n >= 10 ? Arte.Hex("FF6A4B") : Arte.Hex("FFE45C"));
        var b = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 0x1B, 0x14, 0x26)), Padding = new Thickness(3, 0, 3, 0), CornerRadius = new CornerRadius(3), Child = tb, IsHitTestVisible = false };
        b.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        if (chispas.Count >= 10) { Lienzo.Children.Remove(chispas[0].I); chispas.RemoveAt(0); }
        var ch = new Chispa { I = b, X = AnchoBase / 2 - b.DesiredSize.Width / 2 + Azar.Next(-14, 15), Y = AltoBase / 2 - Lado / 2 - 4, Vy = -1.4, Max = 22 };
        Canvas.SetLeft(b, ch.X); Canvas.SetTop(b, ch.Y);
        Lienzo.Children.Add(b); chispas.Add(ch);
    }

    void MoverChispas()
    {
        for (int i = chispas.Count - 1; i >= 0; i--)
        {
            var p = chispas[i];
            if (++p.Vida >= p.Max) { Lienzo.Children.Remove(p.I); chispas.RemoveAt(i); continue; }
            p.Vy += p.G; p.X += p.Vx; p.Y += p.Vy;
            if (p.C != null && p.C.Length > 1) { var im = (Image)p.I; var b = p.C[(p.Vida / 2) % p.C.Length]; if (!ReferenceEquals(im.Source, b)) im.Source = b; }
            double op = Math.Min(1, (p.Max - p.Vida) / 6.0);
            if (p.I.Opacity != op) p.I.Opacity = op;
            Canvas.SetLeft(p.I, p.X); Canvas.SetTop(p.I, p.Y);
        }
    }

    public void Decir(string texto, int tics)
    {
        var tb = Arte.Texto(texto, 12, Arte.K);
        globo.Child = tb; globo.Visibility = Visibility.Visible; globoHasta = t + tics;
        globo.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(globo, Math.Max(0, (AnchoBase - globo.DesiredSize.Width) / 2)); Canvas.SetTop(globo, Math.Max(0, (AltoBase - Lado) / 2 - 20 - globo.DesiredSize.Height));
    }
}

class PeleaEscritorio
{
    public static PeleaEscritorio Actual;
    readonly Mascota m; readonly Random rnd;
    public readonly Luchador A, B;          // A = la tuya (si pelea), B = la salvaje
    public readonly bool ConMascota, SinVentanas;
    readonly DispatcherTimer reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
    readonly List<Bala> balas = new List<Bala>();
    readonly IEnumerator<int> guion;
    int espera, clicHasta;
    public int Tics; public bool Terminada;
    public readonly List<string> Bitacora = new List<string>();
    Rect wa;

    public PeleaEscritorio(Mascota mascota, Random r, Especie a, Especie b, bool conMascota, bool sinVentanas)
    {
        m = mascota; rnd = r; ConMascota = conMascota; SinVentanas = sinVentanas;
        // Respeta el tamaño elegido: Normal (3) = escala 1, Grande (4) = 1.33, Gigante (6) = 2, Chica (2) = 0.67.
        double escala = Ajustes.Tamano / 3.0;
        A = new Luchador(a, conMascota, escala); B = new Luchador(b, false, escala);
        wa = A.Zona;
        if (conMascota) A.Fuerza = 1.1 + Math.Min(0.15, Math.Max(0, m.D.Nivel - 5) * 0.015);
        foreach (var f in new[] { A, B })
        {
            var yo = f;
            // Clic sobre un luchador = le das un zape (a la salvaje; o a cualquiera si solo miras).
            f.MouseLeftButtonDown += (s, e) => Zape(yo);
            // Clic derecho = basta: termina la pelea sin ganador ni perdedor.
            f.MouseRightButtonUp += (s, e) => { e.Handled = true; Cortar("clic derecho"); };
            f.ToolTip = "Clic derecho: terminar la pelea";
        }
        guion = Guion().GetEnumerator();
        Actual = this;
        Bitacora.Add(string.Format("{0} vs {1}", a.Nombre, b.Nombre));
        if (!sinVentanas)
        {
            reloj.Tick += (s, e) => Tic();
            reloj.Start();
        }
    }

    Luchador Otro(Luchador f) { return f == A ? B : A; }

    // Cambiaste el tamaño a media pelea: luchadores, proyectiles y la pantalla virtual cambian al momento.
    public void CambiarEscala(double nueva)
    {
        A.CambiarEscala(nueva); B.CambiarEscala(nueva);
        foreach (var b in balas) b.CambiarEscala(nueva);
        wa = A.Zona;
    }

    public void CambiarOpacidad(double alfa)
    {
        A.Opacity = B.Opacity = alfa;
        foreach (var b in balas) b.Opacity = alfa;
    }
    double Suelo { get { return A.Suelo; } }
    static BitmapSource P(int i) { return Pelea.Prop("proyectiles", i); }
    static BitmapSource G(int i) { return Pelea.Prop("golpes_efectos", i); }
    static BitmapSource C2(int i) { return Pelea.Prop(Arte.Tiene("combate_efectos2") ? "combate_efectos2" : "golpes_efectos", i); }
    static BitmapSource EP(int i) { return Arte.Tiene("efectos_pelea") ? Pelea.Grande("efectos_pelea", i) : G(2); }
    static readonly int[] Aleteo = { 0, 1, 2, 3 };

    public void Tic()
    {
        if (Terminada) return;
        try
        {
            Tics++;
            if (Tics % 35 == 0) Win.RecogerBasura();   // cada ~2 s
            // Cada ~6 s suelta los cuadros y hojas que llevan 8 s sin usarse; ya viejos, solo una recolección
            // completa devuelve su memoria. Sin esto, una pelea larga juntaba unos 20 MB de imágenes.
            if (Tics % 100 == 50 && Arte.Soltar(8) > 0) GC.Collect();
            if (--espera <= 0)
            {
                if (!guion.MoveNext()) { Terminar(false); return; }
                espera = Math.Max(1, guion.Current);
            }
            A.Tic(); B.Tic();
            for (int i = balas.Count - 1; i >= 0; i--)
            {
                var b = balas[i]; b.Tic();
                if (b.AutoQuitar && b.Mover == 0) Quitar(b);
            }
            if (!SinVentanas) { if (!A.IsVisible) A.Show(); if (!B.IsVisible) B.Show(); }
        }
        catch (Exception ex) { Mascota.Log("error pelea: " + ex.Message + " @ " + ex.StackTrace); Terminar(true); }
    }

    // La cortaste tú (clic derecho, o apagaste las peleas en Ajustes): nadie gana ni pierde.
    public void Cortar(string por)
    {
        if (Terminada) return;
        Mascota.Log("pelea en el escritorio: cortada por " + por);
        Terminar(true);
        if (m != null && por == "clic derecho") m.Descansar(Mascota.MinPausa);
    }

    public void Terminar(bool abortada)
    {
        if (Terminada) return;
        Terminada = true; reloj.Stop();
        foreach (var b in balas.ToArray()) Quitar(b);
        bool gano = A.Hp >= B.Hp;
        double x = A.APantalla(A.X);
        if (!SinVentanas) { A.Close(); B.Close(); }
        Actual = null;
        Bitacora.Add(abortada ? "se interrumpió" : string.Format("ganó {0} ({1:0} vs {2:0} HP) en {3} tics", gano ? A.E.Nombre : B.E.Nombre, A.Hp, B.Hp, Tics));
        if (m != null && !SinVentanas) m.TrasPelea(ConMascota, gano, abortada, x);
    }

    void Zape(Luchador f)
    {
        if (Tics < clicHasta || Terminada || f.Hp <= 1 || (ConMascota && f == A)) return;
        clicHasta = Tics + 8;
        f.Hp = Math.Max(1, f.Hp - 2); f.Numero(2); f.Temblor = 4;
        f.Brotar(G(0), 2, rnd.Next(-16, 17), rnd.Next(-20, 10), 0, -0.3, 10, 0);
    }

    // ---------------------------------------------------------------- piezas
    Bala NuevaBala(BitmapSource[] c, int pixeles, double x, double y)
    {
        var b = new Bala(c, pixeles, pixeles == 32 ? 110 : 60, Pelea.Fis, A.Escala);
        b.Libre = true; b.X = x; b.Y = y; b.Colocar();
        if (!SinVentanas) b.Show();
        balas.Add(b);
        return b;
    }
    void Quitar(Bala b) { if (balas.Remove(b) && !SinVentanas) b.Close(); }

    void Encarar() { A.Dir = B.X >= A.X ? 1 : -1; B.Dir = -A.Dir; }

    static double Mult(Luchador a, Luchador b)
    {
        if (Especie.Ventaja(a.E.Linea, b.E.Linea)) return 1.25;
        if (Especie.Ventaja(b.E.Linea, a.E.Linea)) return 0.85;
        return 1;
    }

    // Del lado de b que da hacia a (para poner el impacto donde pega).
    static int Hacia(Luchador b, Luchador a) { return a.X <= b.X ? -1 : 1; }

    // b recibe un golpe de a: daño (con fuerza, elemento y algo de azar), impacto, número, pose de dolor y retroceso.
    void Golpe(Luchador a, Luchador b, double dano, BitmapSource fx, string hojaDolor, int cuadroDolor, double empuje)
    {
        double d = 1.15 * dano * a.Fuerza * Mult(a, b) * (0.85 + rnd.NextDouble() * 0.3);
        Herir(b, d);
        int lado = Hacia(b, a);
        if (fx != null) b.Brotar(fx, 3, lado * 16, rnd.Next(-16, 6), 0, -0.2, 9, 0);
        if (hojaDolor != null) b.Pose(hojaDolor, cuadroDolor);
        if (empuje != 0) b.IrA(b.X - lado * empuje, b.Y, 4, 0);
        if (d >= 6 && rnd.Next(3) == 0) b.Brotar(rnd.Next(2) == 0 ? b.El.Trozo1 : b.El.Trozo2, 2, lado * 10, -8, -lado * (1 + rnd.NextDouble() * 2), -2.5, 22, 0.25);
        if (d >= 9) { b.Temblor = 5; a.Temblor = 3; }
    }

    void Herir(Luchador b, double d)
    {
        b.Hp = Math.Max(0, b.Hp - d);
        b.Numero((int)Math.Round(d));
    }

    void Bloqueo(Luchador a, Luchador b)
    {
        int lado = Hacia(b, a);
        b.Pose("defensa", rnd.Next(2));
        b.Brotar(G(24), 3, lado * 18, -6, 0, 0, 8, 0);
        Herir(b, 1);
        b.IrA(b.X - lado * 12, b.Y, 3, 0);
    }

    // ---------------------------------------------------------------- guion
    IEnumerable<int> Guion()
    {
        foreach (var w in Entrada()) yield return w;
        int vueltas = 0;
        while (A.Hp > 0 && B.Hp > 0 && vueltas++ < 60)
        {
            // A quién le toca: casi siempre se turnan.
            Luchador a = ((vueltas % 2 == 0) == (rnd.Next(5) > 0)) ? A : B, b = Otro(a);
            if (rnd.Next(100) < 60) foreach (var w in Reubicar(rnd.Next(100) < 60)) yield return w;
            int r = rnd.Next(100);
            string que;
            IEnumerable<int> ex;
            if (r < 16) { que = "disparo"; ex = Disparo(a, b); }
            else if (r < 36) { que = "combo"; ex = Combo(a, b); }
            else if (r < 50) { que = "aéreo"; ex = Aereo(a, b); }
            else if (r < 64) { que = "agarre"; ex = Agarre(a, b); }
            else if (r < 72) { que = "choque"; ex = Choque(); }
            else if (r < 81) { que = "objeto pesado"; ex = Pesado(a, b); }
            else if (r < 92) { que = "especial"; ex = Especial(a, b); }
            else { que = "rebote en la pared"; ex = Rebote(a, b); }
            foreach (var w in ex) yield return w;
            Bitacora.Add(string.Format("{0,5} {1} hace {2}: {3} {4:0} / {5} {6:0}", Tics, a.E.Nombre, que, A.E.Nombre, A.Hp, B.E.Nombre, B.Hp));
            foreach (var f in new[] { A, B })
                if (f.Hp > 0 && f.Hp < 25 && !f.Segundo && A.Hp > 0 && B.Hp > 0) foreach (var w in SegundoAire(f)) yield return w;
            if (A.Hp > 0 && B.Hp > 0 && rnd.Next(100) < 22) foreach (var w in Gestos()) yield return w;
            if (A.Hp > 0 && B.Hp > 0) { A.Reposo(); B.Reposo(); }
            yield return 3 + rnd.Next(6);
        }
        if (A.Hp > 0 && B.Hp > 0) { if (A.Hp < B.Hp) A.Hp = 0; else B.Hp = 0; }
        foreach (var w in Final()) yield return w;
    }

    IEnumerable<int> Entrada()
    {
        double centro = (wa.Left + wa.Right) / 2;
        A.Libre = B.Libre = true;
        if (ConMascota)
        {
            A.Fijar(A.DePantalla(m.CentroX), Suelo); A.Vuela = false; A.Pose("emociones", 3);
            bool derecha = A.X < centro;
            B.Fijar(derecha ? wa.Right + 120 : wa.Left - 120, wa.Top + 160); B.Dir = derecha ? -1 : 1;
            B.Ciclo("vuelo", Aleteo, 2);
            B.IrA(A.X + (derecha ? 260 : -260), wa.Bottom - 260, 24, 0);
            A.Dir = derecha ? 1 : -1;
            A.Decir("!", 20);
        }
        else
        {
            A.Fijar(wa.Left - 120, wa.Top + 200); A.Dir = 1; A.Ciclo("vuelo", Aleteo, 2);
            B.Fijar(wa.Right + 120, wa.Top + 240); B.Dir = -1; B.Ciclo("vuelo", Aleteo, 2);
            A.IrA(centro - 150, wa.Top + wa.Height * 0.45, 24, 0);
            B.IrA(centro + 150, wa.Top + wa.Height * 0.45, 24, 0);
        }
        yield return 24;
        A.Libre = B.Libre = false;
        B.Decir("¡" + B.E.Nombre + " salvaje!", 30);
        B.Pose("combate2", 4);
        yield return 14;
        if (ConMascota) { A.Pose("vuelo", 6); A.Vuela = true; A.IrA(A.X, A.Y - 140, 8, 0); yield return 8; }
        Encarar();
        A.Pose("emociones", 0); A.Decir("¡Ven!", 16);
        yield return 16;
        A.Reposo(); B.Reposo();
    }

    // Se acomodan en otro lugar del escritorio, en el aire o en el suelo.
    IEnumerable<int> Reubicar(bool aire)
    {
        double cx = wa.Left + 220 + rnd.NextDouble() * Math.Max(10, wa.Width - 440);
        double dist = 170 + rnd.Next(150);
        double cy = aire ? wa.Top + 150 + rnd.NextDouble() * Math.Max(10, wa.Height - 360) : Suelo;
        bool aIzq = rnd.Next(4) > 0 ? A.X <= B.X : A.X > B.X;
        double ax = cx + (aIzq ? -dist / 2 : dist / 2), bx = cx + (aIzq ? dist / 2 : -dist / 2);
        double ay = aire ? cy + rnd.Next(-40, 41) : Suelo, by = aire ? cy + rnd.Next(-40, 41) : Suelo;
        double lejos = Math.Max(Math.Abs(ax - A.X) + Math.Abs(ay - A.Y), Math.Abs(bx - B.X) + Math.Abs(by - B.Y));
        int n = (int)Math.Max(8, Math.Min(26, lejos / 26));
        foreach (var f in new[] { A, B })
        {
            double tx = f == A ? ax : bx, ty = f == A ? ay : by;
            f.Giro = 0;
            if (Math.Abs(tx - f.X) > 40) f.Dir = tx > f.X ? 1 : -1;
            f.Vuela = true;
            f.Ciclo("vuelo", Aleteo, 2);
            f.IrA(tx, ty, n, (!aire && f.EnSuelo) ? 50 : 0);
        }
        yield return n;
        A.Vuela = B.Vuela = aire;
        Encarar(); A.Reposo(); B.Reposo();
        yield return 4 + rnd.Next(6);
    }

    // Uno sale volando por un golpe: puede estamparse contra el borde de la pantalla, azotar en el suelo y levantarse.
    IEnumerable<int> Volando(Luchador b)
    {
        b.Piso = -1; b.Pared = 0; b.Vuela = false;
        for (int k = 0; k < 70; k++)
        {
            if (b.Hoja == "recibir" && b.Balistico) b.Giro = ((k / 2) % 4) * 90;
            if (b.Pared != 0)
            {
                int lado = b.Pared; b.Pared = 0; b.Giro = 0;
                b.Fijar(b.X, b.Y); b.Dir = lado;
                b.Pose("bordes", 5); b.Temblor = 7;
                b.Brotar(C2(9), 3, lado * b.Lado / 2, 0, 0, 0, 30, 0);
                b.Brotar(G(28), 2, lado * b.Lado / 2, -10, -lado * 1.5, -2, 18, 0.3);
                Herir(b, 6);
                yield return 12;
                b.Pose("bordes", 6); b.Lanzar(-lado * 2, 0, 1.1);
                yield return 1;
                continue;
            }
            if (b.Piso >= 0)
            {
                double v = b.Piso; b.Piso = -1; b.Giro = 0;
                if (v > 12)
                {
                    b.Pose("recibir", 4); b.Temblor = 6;
                    b.Brotar(G(22), 3, -24, b.Lado / 2 - 10, -1, -0.3, 16, 0);
                    b.Brotar(G(22), 3, 24, b.Lado / 2 - 10, 1, -0.3, 16, 0);
                    b.Brotar(P(30), 3, 0, b.Lado / 2 - 6, 0, 0, 30, 0);
                    Herir(b, 4);
                    yield return 9;
                    b.Pose("recibir", 5); b.IrA(b.X, b.Y - 26, 3, 0); yield return 3;
                    b.IrA(b.X, Suelo, 3, 0); yield return 4;
                    b.Pose("recibir", 4); yield return 8;
                }
                else { b.Pose("esquivas", 7); b.Brotar(G(22), 2, 0, b.Lado / 2 - 8, 0, -0.3, 12, 0); yield return 5; }
                if (b.Hp > 0) { b.Pose("recibir", 7); yield return 10; b.Reposo(); }
                yield break;
            }
            if (!b.Balistico && b.Mover == 0)
            {
                if (b.EnSuelo) { b.Piso = 0; continue; }
                b.Lanzar(0, 2, 1.1);
            }
            yield return 1;
        }
        b.Fijar(b.X, Math.Min(b.Y, Suelo)); b.Giro = 0;
    }

    // ---------------------------------------------------------------- intercambios
    IEnumerable<int> Disparo(Luchador a, Luchador b)
    {
        Encarar();
        if (Math.Abs(a.X - b.X) < 170) { a.Pose("esquivas", 4); a.IrA(a.X - a.Dir * 90, a.Y, 6, 0); yield return 7; }
        // Casi siempre su elemento; a veces una roca, un tronco, un coco o una bomba.
        int tipo = rnd.Next(10);
        BitmapSource[] cs = tipo <= 5 ? a.El.Bola : new[] { P(tipo == 6 ? 16 : tipo == 7 ? 18 : tipo == 8 ? 20 : 21) };
        a.Pose("combate", 4);
        if (tipo <= 5) a.Brotar(a.El.Chispa, 2, -a.Dir * 6, -a.Lado / 2, 0, -0.4, 10, 0);
        yield return 6;
        a.Pose("combate", 5);
        var bala = NuevaBala(cs, 16, a.X + a.Dir * 30, a.Y - 10);
        bala.Dir = a.Dir;
        bool arco = tipo > 5;
        if (arco) bala.GiroCada = a.Dir * 3;
        int n = (int)Math.Max(6, Math.Abs(b.X - a.X) / 16);
        bala.IrA(b.X - a.Dir * 10, b.Y - 6, n, arco ? 50 : 0);
        int r = rnd.Next(100);
        yield return Math.Max(1, n - 3);
        a.Reposo();
        if (r < 18)
        {
            // La esquiva y sigue de largo.
            if (b.Vuela && !b.EnSuelo) { b.Pose("defensa", 4); b.IrA(b.X, b.Y + (rnd.Next(2) == 0 ? -70 : 70), 4, 0); }
            else if (rnd.Next(2) == 0) { b.Pose("esquivas", 1); b.IrA(b.X - b.Dir * 30, b.Y, 6, 60); }
            else { b.Pose("esquivas", 6); b.IrA(b.X - b.Dir * 20, b.Y, 4, 0); }
            yield return 3;
            bala.IrA(bala.X + a.Dir * 700, bala.Y + 30, 30, 0); bala.AutoQuitar = true;
            yield return 5;
            b.Pose("emociones", 2); yield return 10;
        }
        else if (r < 36)
        {
            b.Pose("defensa", 0); yield return 3;
            Quitar(bala);
            b.Brotar(tipo == 9 ? EP(0) : a.El.Chispa, tipo == 9 ? 2 : 3, Hacia(b, a) * 18, -4, 0, -0.3, 10, 0);
            Bloqueo(a, b); yield return 9;
        }
        else if (r < 48 && tipo != 9)
        {
            // La atrapa... y se la regresa.
            b.Pose("defensa", 6); yield return 3;
            bala.Fijar(b.X + b.Dir * 22, b.Y - 4); bala.GiroCada = 0; bala.Giro = 0;
            yield return 6;
            b.Pose("combate", 4); bala.Fijar(b.X - b.Dir * 6, b.Y - 42); yield return 6;
            b.Pose("combate", 5);
            int n2 = (int)Math.Max(6, Math.Abs(b.X - a.X) / 18);
            bala.IrA(a.X, a.Y - 6, n2, arco ? 40 : 0); bala.Dir = b.Dir; if (arco) bala.GiroCada = b.Dir * 3;
            yield return Math.Max(1, n2 - 1);
            Quitar(bala);
            if (rnd.Next(3) == 0) Bloqueo(b, a);
            else { Golpe(b, a, 8, tipo <= 5 ? a.El.Explosion : G(1), "recibir", 0, 26); }
            yield return 10;
            if (a.Hp > 0) { a.Pose("emociones", 3); yield return 8; }
        }
        else if (r < 58)
        {
            // La batea con la cola de regreso.
            b.Pose("defensa", 7); b.Brotar(G(4), 3, Hacia(b, a) * 20, 0, 0, 0, 8, 0); yield return 2;
            bala.IrA(a.X, a.Y - 20, n, 30); bala.Dir = b.Dir;
            yield return Math.Max(1, n - 1);
            Quitar(bala);
            Golpe(b, a, 7, tipo <= 5 ? a.El.Explosion : G(1), "recibir", 0, 26);
            yield return 10;
        }
        else
        {
            yield return 3;
            Quitar(bala);
            if (tipo == 9)
            {
                b.Brotar(EP(1), 2, 0, -6, 0, 0, 14, 0);
                Golpe(a, b, 13, null, "recibir", 2, 0); b.Lanzar(a.Dir * 6, -12, 1.1);
                foreach (var w in Volando(b)) yield return w;
            }
            else
            {
                Golpe(a, b, tipo <= 5 ? 8 : 7, tipo <= 5 ? a.El.Explosion : G(1), "recibir", rnd.Next(2), 30);
                if (tipo > 5) b.Brotar(P(tipo == 7 ? 18 : tipo == 8 ? 20 : 16), 2, 0, -10, -Hacia(b, a) * 2, -3, 18, 0.35);
                yield return 10;
            }
        }
    }

    static readonly string[] hojaGolpe = { "punos", "punos", "punos", "patadas", "patadas", "patadas", "patadas", "elemento", "elemento", "elemento", "combate", "punos" };
    static readonly int[] prepGolpe = { -1, -1, 3, -1, -1, -1, -1, 0, -1, -1, -1, -1 };
    static readonly int[] cuadroGolpe = { 1, 2, 4, 0, 1, 3, 5, 1, 2, 3, 3, 7 };
    static readonly double[] danoGolpe = { 3, 4, 5, 4, 5, 6, 5, 7, 6, 7, 5, 7 };

    IEnumerable<int> Combo(Luchador a, Luchador b)
    {
        Encarar();
        a.Pose("combate", 2);
        int n = (int)Math.Max(4, Math.Abs(b.X - a.X) / 30);
        a.IrA(b.X - a.Dir * 52, b.Y, n, 0);
        a.Brotar(P(29), 3, -a.Dir * 40, 0, -a.Dir, 0, 8, 0);
        yield return n;
        int golpes = 2 + rnd.Next(3);
        for (int i = 0; i < golpes && b.Hp > 0; i++)
        {
            int g = rnd.Next(hojaGolpe.Length);
            if (prepGolpe[g] >= 0) { a.Pose(hojaGolpe[g], prepGolpe[g]); yield return 3; }
            a.Pose(hojaGolpe[g], cuadroGolpe[g]);
            int r = rnd.Next(100);
            if (r < 12) { Bloqueo(a, b); yield return 5; continue; }
            if (r < 19) { b.Pose("defensa", 3); yield return 5; continue; }
            if (r < 26 && i > 0)
            {
                // Lo desvía y contraataca: se acaba el combo.
                b.Pose("defensa", 2); b.Brotar(G(25), 3, Hacia(b, a) * 16, -6, 0, 0, 8, 0); yield return 4;
                b.Pose("defensa", 5); Golpe(b, a, 6, G(1), "recibir", 0, 30); yield return 8;
                yield break;
            }
            bool rafaga = cuadroGolpe[g] == 7 && hojaGolpe[g] == "punos";
            BitmapSource fx = hojaGolpe[g] == "elemento" ? (cuadroGolpe[g] == 3 ? a.El.Corte : a.El.Chispa) : hojaGolpe[g] == "patadas" ? G(cuadroGolpe[g] >= 5 ? 4 : 3) : hojaGolpe[g] == "combate" ? G(7) : G(rnd.Next(2));
            if (rafaga)
                for (int k = 0; k < 4; k++) { Golpe(a, b, danoGolpe[g] / 4, G(0), "recibir", k % 2, 4); yield return 2; }
            else Golpe(a, b, danoGolpe[g], fx, "recibir", hojaGolpe[g] == "patadas" && cuadroGolpe[g] == 0 ? 1 : 0, 14);
            a.IrA(b.X - a.Dir * 52, b.Y, 2, 0);
            yield return 4;
        }
        if (b.Hp <= 0) yield break;
        int f = rnd.Next(4);
        if (f == 0)
        {
            // Uppercut: lo manda al cielo.
            a.Pose("punos", 5); yield return 3;
            a.Pose("punos", 6); a.Brotar(G(5), 3, a.Dir * 10, -30, 0, -1, 8, 0);
            Golpe(a, b, 9, G(2), "recibir", 2, 0); b.Lanzar(a.Dir * 3, -16, 1.1);
            yield return 5;
            b.Pose("recibir", 3);
            foreach (var w in Volando(b)) yield return w;
        }
        else if (f == 1)
        {
            // Patada giratoria: sale volando de lado (quizá contra la pared).
            a.Pose("patadas", 3); yield return 2;
            Golpe(a, b, 9, G(3), "combate", 6, 0); b.Lanzar(a.Dir * 15, -5, 0.6);
            yield return 2; b.Pose("recibir", 3);
            foreach (var w in Volando(b)) yield return w;
        }
        else if (f == 2 && b.EnSuelo)
        {
            // Barrida y pisotón.
            a.Pose("patadas", 6); Golpe(a, b, 5, G(4), "recibir", 4, 0); yield return 6;
            a.Pose("patadas", 4); a.Brotar(G(22), 3, a.Dir * 20, a.Lado / 2 - 8, 0, -0.3, 12, 0); Golpe(a, b, 6, G(2), "recibir", 4, 0); b.Temblor = 5;
            yield return 10;
            if (b.Hp > 0) { b.Pose("recibir", 7); yield return 8; }
        }
        else yield return 6;
    }

    IEnumerable<int> Aereo(Luchador a, Luchador b)
    {
        if (a.EnSuelo || b.EnSuelo) foreach (var w in Reubicar(true)) yield return w;
        Encarar();
        int r = rnd.Next(3);
        if (r == 0)
        {
            // Sube por encima y lo clava contra el suelo.
            a.Pose("vuelo", 6); a.IrA(b.X - a.Dir * 30, b.Y - 120, 9, 0); yield return 9;
            a.Pose("aereo", rnd.Next(2) == 0 ? 4 : 2);
            a.IrA(b.X - a.Dir * 20, b.Y - 30, 3, 0); yield return 3;
            if (rnd.Next(100) < 20) { b.Pose("defensa", 4); b.IrA(b.X - b.Dir * 60, b.Y + 30, 4, 0); yield return 8; yield break; }
            Golpe(a, b, 10, G(2), "recibir", 3, 0);
            b.Lanzar(a.Dir * 2, 16, 1.1);
            foreach (var w in Volando(b)) yield return w;
            a.Pose("aereo", 6); yield return 6;
        }
        else if (r == 1)
        {
            // Persecución con patadas en el aire.
            a.Pose("aereo", 0); a.IrA(b.X - a.Dir * 48, b.Y, 5, 0); a.Brotar(C2(31), 3, -a.Dir * 40, 0, 0, 0, 6, 0); yield return 5;
            a.Pose("aereo", 1); Golpe(a, b, 6, G(3), "recibir", 0, 30); yield return 6;
            a.Pose("aereo", 5); a.IrA(b.X - a.Dir * 40, b.Y, 3, 0); yield return 2;
            Golpe(a, b, 7, G(1), "recibir", 1, 34); yield return 6;
            a.Pose("aereo", 6); a.IrA(a.X - a.Dir * 40, a.Y - 30, 6, 0); yield return 6;
        }
        else
        {
            // Ráfaga de alas: lo empuja lejos (si hay pared cerca, se estampa).
            a.Pose("aereo", 3);
            var rafaga = NuevaBala(new[] { C2(12), C2(13) }, 16, a.X + a.Dir * 30, a.Y);
            int n = (int)Math.Max(5, Math.Abs(b.X - a.X) / 20);
            rafaga.Dir = a.Dir; rafaga.IrA(b.X, b.Y, n, 0);
            yield return n;
            Quitar(rafaga);
            if (rnd.Next(100) < 25) { b.Pose("defensa", 1); b.IrA(b.X + a.Dir * 60, b.Y, 8, 0); Herir(b, 2); yield return 9; }
            else
            {
                Herir(b, 4); b.Pose("combate", 6); b.Lanzar(a.Dir * 17, -3, 0.25);
                foreach (var w in Volando(b)) yield return w;
            }
        }
    }

    IEnumerable<int> Agarre(Luchador a, Luchador b)
    {
        Encarar();
        int d0 = a.Dir;
        a.Pose("agarre", 0);
        int n = (int)Math.Max(4, Math.Abs(b.X - a.X) / 30);
        a.IrA(b.X - a.Dir * 44, b.Y, n, 0);
        yield return n;
        a.Brotar(G(26), 3, a.Dir * 30, 0, 0, 0, 8, 0);
        if (rnd.Next(100) < 20)
        {
            b.Pose("llaves", 6); b.Brotar(C2(18), 3, 0, -6, 0, 0, 10, 0);
            b.IrA(b.X + a.Dir * 70, b.Y - (b.EnSuelo ? 0 : 20), 5, 0); yield return 6;
            b.Pose("emociones", 2); yield return 8; yield break;
        }
        int tipo = rnd.Next(4);
        a.Pose("agarre", 1); b.Pose("recibir", 6); b.Fijar(a.X + a.Dir * 40, a.Y - 4); b.Brotar(C2(16), 3, 0, 0, 0, 0, 10, 0);
        yield return 8;
        if (tipo == 0)
        {
            // Lo gira como hélice y lo avienta.
            a.Pose("agarre", 3);
            for (int k = 0; k < 20; k++)
            {
                double ang = k * 0.7;
                b.Fijar(a.X + Math.Cos(ang) * 58 * d0, a.Y + Math.Sin(ang) * 18);
                b.Giro = ((k / 2) % 4) * 90; a.Dir = ((k / 3) % 2 == 0) ? d0 : -d0;
                yield return 1;
            }
            a.Dir = d0; b.Giro = 0; b.Fijar(a.X + d0 * 44, a.Y);
            a.Pose("agarre", 4); Herir(b, 7); b.Pose("recibir", 3);
            b.Lanzar(d0 * 20, -8, 0.5);
            foreach (var w in Volando(b)) yield return w;
        }
        else if (tipo == 1)
        {
            // Lo levanta y lo azota.
            a.Pose("agarre", 2); b.Fijar(a.X, a.Y - 64); b.Giro = 180; yield return 10;
            a.Pose("agarre", 5); b.Giro = 0; b.Fijar(a.X + d0 * 46, a.Y + 10);
            Golpe(a, b, 11, G(2), "recibir", 4, 0); b.Lanzar(0, 20, 1.1);
            a.Brotar(G(22), 3, d0 * 40, a.Lado / 2, 0, -0.3, 12, 0);
            foreach (var w in Volando(b)) yield return w;
        }
        else if (tipo == 2)
        {
            // Llave al cuello y, si no se zafa, lo tira por encima del hombro.
            a.Pose("llaves", 0); b.Pose("llaves", 4); b.Fijar(a.X + d0 * 30, a.Y);
            for (int k = 0; k < 4; k++) { Herir(b, 2); b.Brotar(C2(17), 2, 0, -24, 0, -0.5, 12, 0); b.Temblor = 3; yield return 5; }
            if (rnd.Next(3) == 0) { b.Pose("llaves", 6); b.Brotar(C2(18), 3, 0, -6, 0, 0, 10, 0); b.IrA(b.X + d0 * 70, b.Y, 5, 0); yield return 7; }
            else
            {
                a.Pose("llaves", 2); b.Pose("recibir", 3); b.IrA(a.X - d0 * 60, a.Y, 8, 70);
                for (int k = 0; k < 8; k++) { b.Giro = ((k / 2) % 4) * 90; yield return 1; }
                b.Giro = 0; Golpe(a, b, 9, G(2), "recibir", 4, 0);
                b.Lanzar(0, 6, 1.1);
                foreach (var w in Volando(b)) yield return w;
            }
        }
        else
        {
            // Abrazo de oso (o constricción) y empujón.
            a.Pose("llaves", 1); b.Pose("llaves", 5); b.Fijar(a.X + d0 * 28, a.Y);
            for (int k = 0; k < 5; k++) { Herir(b, 2); b.Brotar(C2(16), 3, 0, 0, 0, 0, 6, 0); b.Temblor = 3; yield return 5; }
            a.Pose("agarre", 7); b.Pose("combate", 6); b.Lanzar(d0 * 12, -6, 0.8);
            foreach (var w in Volando(b)) yield return w;
        }
    }

    // Se embisten a la vez, chocan y forcejean: el que gana empuja al otro lejos.
    IEnumerable<int> Choque()
    {
        Encarar();
        double mx = (A.X + B.X) / 2, my = (A.Y + B.Y) / 2;
        A.Pose("combate", 2); B.Pose("combate", 2);
        A.IrA(mx - A.Dir * 26, my, 6, 0); B.IrA(mx - B.Dir * 26, my, 6, 0);
        yield return 6;
        A.Brotar(EP(3), 2, A.Dir * 26, -4, 0, 0, 10, 0);
        A.Temblor = B.Temblor = 7;
        A.Pose("agarre", 6); B.Pose("agarre", 6);
        for (int k = 0; k < 18; k++)
        {
            double s = Math.Sin(k * 0.7) * 6;
            A.Fijar(mx - A.Dir * 26 + s, my); B.Fijar(mx - B.Dir * 26 + s, my);
            if (k % 5 == 0) A.Brotar(G(27), 3, A.Dir * 26, rnd.Next(-14, 8), 0, -0.4, 8, 0);
            yield return 1;
        }
        Luchador g = rnd.NextDouble() < 0.5 + (A.Hp - B.Hp) / 300 ? A : B, p = Otro(g);
        g.Pose("agarre", 7); Golpe(g, p, 6, G(1), "combate", 6, 0); p.Lanzar(g.Dir * 13, -5, 0.6);
        foreach (var w in Volando(p)) yield return w;
        g.Pose("emociones", 2); yield return 10;
    }

    // Levanta una roca, un tronco, un árbol, un pilar o un cristal y se lo avienta.
    IEnumerable<int> Pesado(Luchador a, Luchador b)
    {
        if (!Arte.Tiene("objetos_pesados")) { foreach (var w in Disparo(a, b)) yield return w; yield break; }
        if (!a.EnSuelo || !b.EnSuelo) foreach (var w in Reubicar(false)) yield return w;
        Encarar();
        int[] tipos = { 0, 3, 5, 6, 7 };
        int ti = tipos[rnd.Next(tipos.Length)];
        int roto = ti == 0 ? 2 : ti == 3 ? 4 : -1;
        a.Pose("remate", 4);
        var o = NuevaBala(new[] { Pelea.Grande("objetos_pesados", ti) }, 32, a.X + a.Dir * 40, a.Y);
        a.Brotar(G(22), 3, a.Dir * 40, a.Lado / 2 - 8, 0, -0.3, 12, 0);
        yield return 8;
        a.Pose("remate", 5); o.IrA(a.X, a.Y - 64, 6, 0); yield return 6;
        for (int k = 0; k < 8; k++) { o.Fijar(a.X + Math.Sin(k) * 3, a.Y - 64); yield return 1; }
        a.Pose("remate", 6);
        int n = (int)Math.Max(8, Math.Abs(b.X - a.X) / 18);
        o.IrA(b.X, b.Y - 10, n, 60); o.GiroCada = a.Dir * 3;
        yield return Math.Max(1, n - 3);
        int r = rnd.Next(100);
        BitmapSource pedazos = roto >= 0 ? Pelea.Grande("objetos_pesados", roto) : EP(2);
        if (r < 30)
        {
            // Lo salta o se barre por debajo.
            if (rnd.Next(2) == 0) { b.Pose("esquivas", 5); b.IrA(b.X - b.Dir * 20, b.Y, 6, 70); } else { b.Pose("esquivas", 6); b.IrA(b.X - b.Dir * 30, b.Y, 4, 0); }
            yield return 3;
            o.IrA(o.X + a.Dir * 220, Suelo - 10, 10, 0); yield return 10;
            o.GiroCada = 0; o.Giro = 0; o.C = new[] { pedazos }; o.Ver(pedazos); o.Temblor = 6; yield return 8;
            Quitar(o);
            b.Pose("emociones", 2); yield return 8;
        }
        else if (r < 55)
        {
            // Lo rompe de un golpe en el aire.
            b.Pose(rnd.Next(2) == 0 ? "punos" : "elemento", rnd.Next(2) == 0 ? 6 : 1); yield return 2;
            o.Fijar(o.X, o.Y); o.GiroCada = 0; o.Giro = 0; o.C = new[] { pedazos }; o.Ver(pedazos); o.Temblor = 6;
            b.Brotar(G(2), 3, Hacia(b, a) * 24, -10, 0, 0, 10, 0);
            b.Brotar(G(ti == 3 || ti == 5 ? 30 : 28), 2, Hacia(b, a) * 20, -16, Hacia(b, a) * 2, -3, 20, 0.3);
            yield return 8; Quitar(o);
            b.Pose("emociones", 2); yield return 10;
        }
        else
        {
            yield return 3;
            o.GiroCada = 0; o.Giro = 0; o.C = new[] { pedazos }; o.Ver(pedazos); o.Fijar(o.X, o.Y);
            Golpe(a, b, 13, G(2), "recibir", 1, 0); b.Lanzar(a.Dir * 8, -9, 1.1);
            yield return 4; Quitar(o);
            foreach (var w in Volando(b)) yield return w;
        }
    }

    IEnumerable<int> Especial(Luchador a, Luchador b)
    {
        Encarar();
        for (int k = 0; k < 16; k++)
        {
            a.Pose("combate2", k < 8 ? 0 : 1);
            if (k % 3 == 0) a.Brotar(a.El.Aura, 3, rnd.Next(-20, 21), rnd.Next(-20, 10), 0, -1.2, 10, 0);
            a.Temblor = 1;
            yield return 1;
        }
        int r = rnd.Next(3);
        if (r == 0)
        {
            // Aliento: una ráfaga de bolas de su elemento.
            a.Pose("combate2", 2);
            int n = (int)Math.Max(6, Math.Abs(b.X - a.X) / 22);
            bool bloquea = rnd.Next(100) < 30;
            for (int i = 0; i < 4; i++)
            {
                var bl = NuevaBala(a.El.Bola, 16, a.X + a.Dir * 30, a.Y - 8);
                bl.Dir = a.Dir; bl.IrA(b.X, b.Y + rnd.Next(-12, 13), n, 0); bl.AutoQuitar = true;
                yield return 2;
            }
            yield return Math.Max(1, n - 6);
            if (bloquea) { b.Pose("defensa", 1); b.IrA(b.X + a.Dir * 50, b.Y, 8, 0); b.Brotar(G(24), 3, Hacia(b, a) * 18, -6, 0, 0, 12, 0); Herir(b, 3); yield return 10; }
            else
            {
                Golpe(a, b, 14, a.El.Explosion, "combate", 6, 50);
                b.Brotar(EP(1), 2, 0, -6, 0, 0, 12, 0);
                yield return 12;
            }
        }
        else if (r == 1)
        {
            // Embestida elemental: lo atraviesa y lo manda arriba.
            a.Pose("elemento", 6);
            a.IrA(b.X + a.Dir * 140, b.Y, 7, 0);
            for (int k = 0; k < 4; k++) { a.Brotar(a.El.Chispa, 2, -a.Dir * 30, rnd.Next(-10, 10), 0, -0.3, 10, 0); yield return 1; }
            Golpe(a, b, 12, a.El.Explosion, "recibir", 2, 0); b.Lanzar(a.Dir * 3, -14, 1.1);
            yield return 3;
            a.Dir = -a.Dir; a.Pose("emociones", 2);
            b.Pose("recibir", 3);
            foreach (var w in Volando(b)) yield return w;
        }
        else
        {
            // Pose de poder y tres tajos.
            a.Pose("elemento", 5); yield return 10;
            a.Pose("combate", 2); a.IrA(b.X - a.Dir * 46, b.Y, 5, 0); yield return 5;
            for (int i = 0; i < 3 && b.Hp > 0; i++)
            {
                a.Pose("elemento", i == 2 ? 1 : 3);
                Golpe(a, b, 5, a.El.Corte, "recibir", i % 2, 10);
                yield return 4;
            }
        }
    }

    // Se pega a la pared más cercana y sale disparado con una patada.
    IEnumerable<int> Rebote(Luchador a, Luchador b)
    {
        bool izq = a.X - wa.Left < wa.Right - a.X;
        double px = izq ? wa.Left + a.Lado / 2 : wa.Right - a.Lado / 2;
        a.Vuela = true; a.Pose("vuelo", 4); a.Dir = izq ? -1 : 1;
        a.IrA(px, Math.Min(a.Y, Suelo - 80), 10, 0); yield return 10;
        a.Dir = izq ? 1 : -1;
        a.Pose("bordes", 0); a.Brotar(C2(10), 2, -a.Dir * a.Lado / 2, 10, 0, 0.5, 12, 0); yield return 8;
        a.Pose("bordes", 1);
        int n = (int)Math.Max(4, Math.Abs(b.X - a.X) / 34);
        a.IrA(b.X - a.Dir * 40, b.Y, n, 0); yield return n;
        a.Pose("patadas", 2);
        Golpe(a, b, 9, G(2), "recibir", 0, 0); b.Lanzar(a.Dir * 12, -6, 0.8);
        foreach (var w in Volando(b)) yield return w;
    }

    IEnumerable<int> SegundoAire(Luchador f)
    {
        f.Segundo = true;
        f.Pose("emociones", 4); f.Decir("¡Aún no!", 24);
        for (int k = 0; k < 18; k++) { if (k % 3 == 0) f.Brotar(f.El.Aura, 3, rnd.Next(-20, 21), rnd.Next(-16, 16), 0, -1.4, 10, 0); f.Temblor = 1; yield return 1; }
        f.Hp = Math.Min(100, f.Hp + 12);
        f.Brotar(C2(28), 2, f.Dir * 8, -f.Lado / 3, 0, 0, 10, 0);
        f.Reposo();
        yield return 4;
    }

    IEnumerable<int> Gestos()
    {
        Luchador g = A.Hp >= B.Hp ? A : B, p = Otro(g);
        Encarar();
        int r = rnd.Next(4);
        if (r == 0) { g.Pose("emociones", 0); g.Decir(rnd.Next(2) == 0 ? "¡Ven!" : "¿Es todo?", 16); yield return 16; }
        else if (r == 1) { g.Pose("combate2", 4); p.Pose("emociones", 1); p.Brotar(C2(20), 2, p.Dir * 6, -p.Lado / 2, 0, -0.8, 18, 0); yield return 16; }
        else if (r == 2 && p.EnSuelo && p.Hp < 50) { p.Pose("emociones", 5); p.Brotar(C2(21), 2, p.Dir * 14, -p.Lado / 3, 0, 0.3, 18, 0); yield return 16; }
        else { g.Pose("emociones", 2); yield return 12; }
    }

    IEnumerable<int> Final()
    {
        Luchador g = A.Hp > 0 ? A : B, p = Otro(g);
        // El perdedor cae noqueado.
        if (!p.EnSuelo || p.Balistico)
        {
            p.Pose("recibir", 3); p.Lanzar(0, 3, 1.1); p.Libre = false;
            for (int k = 0; k < 60 && !p.EnSuelo; k++) { p.Giro = ((k / 2) % 4) * 90; yield return 1; }
            p.Piso = -1; p.Giro = 0; p.Temblor = 6;
            p.Brotar(G(22), 3, -24, p.Lado / 2 - 10, -1, -0.3, 16, 0); p.Brotar(G(22), 3, 24, p.Lado / 2 - 10, 1, -0.3, 16, 0);
        }
        p.Fijar(p.X, Suelo); p.Vuela = false; p.Giro = 0;
        p.Pose("remate", 7);
        p.Brotar(new[] { G(16), G(17), G(18), G(19) }, 2, 0, -p.Lado / 2 + 4, 0, 0, 70, 0);
        yield return 12;
        g.Giro = 0; g.Pose("vuelo", 4); g.IrA(g.X, Suelo, 10, 0); yield return 10;
        g.Vuela = false;
        g.Pose("combate2", 5); g.Decir(g.Mia ? "¡Gané!" : "¡Ja!", 26);
        if (Arte.Tiene("objetos2")) { g.Brotar(Arte.Objeto(Arte.OConfeti), 2, -30, -40, -0.4, -0.8, 30, 0); g.Brotar(Arte.Objeto(Arte.OConfeti + 1), 2, 30, -44, 0.4, -0.9, 30, 0); }
        yield return 18;
        g.Pose("combate2", 6); g.Brotar(G(25), 2, 18, -30, 0, -0.3, 12, 0); yield return 16;
        p.Pose("recibir", 7); yield return 12;
        p.Pose("emociones", 6); p.Brotar(C2(23), 2, p.Dir * 8, -p.Lado / 4, 0, 0.6, 20, 0); yield return 18;
        // Al final se dan la mano.
        Encarar();
        g.Ciclo("vuelo", Aleteo, 2); g.IrA(p.X - g.Dir * 62, Suelo, 8, 20); yield return 8;
        Encarar();
        g.Pose("emociones", 7); p.Pose("emociones", 7);
        g.Brotar(C2(19), 3, g.Dir * 31, -6, 0, -0.4, 20, 0);
        yield return 24;
        // La salvaje se va volando; la tuya se queda.
        foreach (var f in new[] { A, B })
        {
            if (f.Mia) { f.Pose("punos", 0); continue; }
            f.Libre = true; f.Vuela = true;
            f.Dir = f.X > (wa.Left + wa.Right) / 2 ? 1 : -1;
            f.Ciclo("vuelo", Aleteo, 2);
            f.IrA(f.Dir > 0 ? wa.Right + 160 : wa.Left - 160, wa.Top + 100, 30, 0);
        }
        yield return 30;
    }

    // ---------------------------------------------------------------- fotos para la prueba (--prueba-pelea)
    public BitmapSource Foto(double escala, double ancho, double alto)
    {
        // En pantalla real (la pelea se juega en la virtual).
        var wa = SystemParameters.WorkArea;
        double cx = (A.Left + B.Left + A.Width) / 2, cy = (A.Top + B.Top + A.Height) / 2;
        double x0 = Math.Max(wa.Left, Math.Min(wa.Right - ancho, cx - ancho / 2)), y0 = Math.Max(wa.Top, Math.Min(wa.Bottom + 10 - alto, cy - alto / 2));
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Arte.Hex("2B3A55")), null, new Rect(0, 0, ancho * escala, alto * escala));
            dc.DrawRectangle(new SolidColorBrush(Arte.Hex("5A6A90")), null, new Rect(0, (wa.Bottom + 4 - y0) * escala, ancho * escala, 3));
            var lista = new List<Flotante> { A, B }; foreach (var b in balas) lista.Add(b);
            foreach (var f in lista)
            {
                f.Lienzo.Measure(new Size(f.Width, f.Height)); f.Lienzo.Arrange(new Rect(0, 0, f.Width, f.Height)); f.Lienzo.UpdateLayout();
                var r = new RenderTargetBitmap((int)f.Width, (int)f.Height, 96, 96, PixelFormats.Pbgra32);
                r.Render(f.Lienzo);
                dc.DrawImage(r, new Rect((f.Left - x0) * escala, (f.Top - y0) * escala, f.Width * escala, f.Height * escala));
            }
        }
        var rtb = new RenderTargetBitmap((int)(ancho * escala), (int)(alto * escala), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        return rtb;
    }
}

// ======================================================================= AJUSTES (ajustes.txt)
// ======================================================================= ACTUALIZACIÓN AUTOMÁTICA (opcional)
// Apagada de inicio. Si la activas en Ajustes, una vez al día le pregunta a GitHub por la versión más reciente
// de Pixbeast (solo a github.com/amper217/Pixbeast). Únicamente instala un zip FIRMADO con la llave privada
// del autor: la firma se revisa con la llave pública de abajo ANTES de abrir el zip. Un zip sin firma, con otra
// firma, de otra dirección o con la llave pública vacía se ignora y se anota en log.txt.
static class Actualizador
{
    public const string Repo = "amper217/Pixbeast";
    // Llave pública del autor (la privada nunca sale de su PC). Vacía = no se instala nada.
    public const string LlavePublica = "<RSAKeyValue><Modulus>4Yux7nVFYANTC2rWa0dzznLNqD7/TNbCjBbbCg9DcPC/zUDAsXBZaHY3KpmwGQllxN2ob9LlSV456s+rk+sRxtgXpSQaGt+CuvCqlTemZRMCyjkDaG6mWJi0zIKyUIpTV0dQJP2UssRt5/Dz9PUf3ggaEjDdXPD/+0IV4clu4XgZfC3PEiMLBLk/MGatt5yco5OO1WQnZ5LWFtrJ+9K+Hp9ps4fSsB2W/Hp8ZEpNTo297M/SE+WK5semY1kr5dpdcIhYasHioQM052i5TTkUw+WQ9aWb3QqekCJ6VT/28X8kBdgZnxew7rxIj3eNAkzSpFrzpaKcHcEnYjU8C+APBffLNFTchyoj37cZISiEttpBV3LTw3Cl6Fgwtu1MuracNBdB06LFm69pk/wDd0VXQXP1ogzCqa5YztmuPk/dgkhMQPvly2jfKO4Ya0jYmiG3bCEwJUePRK60cTaM/x9UaY8By0Oh+zttVAKj5xEhZheRU3r27dCpaA2/lY4Onop9</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
    public static volatile string Pendiente;            // carpeta con la versión nueva ya verificada
    public static volatile string VersionPendiente;
    public static bool Reiniciar;                       // al cerrar, abre la versión nueva
    static volatile bool buscando;

    public static Version Actual { get { return Assembly.GetExecutingAssembly().GetName().Version; } }
    static string ExeActual { get { return Assembly.GetExecutingAssembly().Location; } }

    public static Version LeerVersion(string tag)
    {
        tag = (tag ?? "").Trim().TrimStart('v', 'V');
        Version v;
        return Version.TryParse(tag, out v) ? v : null;
    }

    // RSA de 3072 bits con SHA-256 (proveedor 24 = el que sabe SHA-256; llave temporal, no se guarda en Windows).
    public static RSACryptoServiceProvider NuevoRsa()
    {
        var cp = new CspParameters(24) { Flags = CspProviderFlags.CreateEphemeralKey };
        return new RSACryptoServiceProvider(cp);
    }

    public static bool FirmaValida(byte[] datos, byte[] firma, string llaveXml)
    {
        if (string.IsNullOrEmpty(llaveXml) || datos == null || firma == null) return false;
        try
        {
            using (var rsa = NuevoRsa())
            {
                rsa.FromXmlString(llaveXml);
                return rsa.VerifyData(datos, "SHA256", firma);
            }
        }
        catch { return false; }
    }

    // Solo la copia instalada (Pixbeast.exe) se actualiza; las de prueba (Pixbeast_nueva.exe) no.
    static bool EsInstalada { get { return string.Equals(Path.GetFileName(ExeActual), "Pixbeast.exe", StringComparison.OrdinalIgnoreCase); } }

    // Se llama cada minuto: busca una vez al día, o al momento si acabas de activarla.
    public static void Revisar(Mascota m, bool ahora)
    {
        if (!Ajustes.Actualizar || buscando || Pendiente != null) return;
        if (!ahora && (DateTime.Now - Ajustes.UltimaBusqueda).TotalHours < 24) return;
        if (!EsInstalada) { if (ahora) m.Decir("Solo se actualiza la copia instalada", 80); return; }
        buscando = true;
        Ajustes.UltimaBusqueda = DateTime.Now; Ajustes.Guardar();
        ThreadPool.QueueUserWorkItem(_ =>
        {
            string res;
            try { res = Buscar(true); } catch (Exception ex) { res = "error: " + ex.Message; }
            m.Dispatcher.BeginInvoke((Action)(() => { buscando = false; Mascota.Log("actualización: " + res); m.TrasBuscar(res, ahora); }));
        });
    }

    // Pregunta a GitHub; si hay una versión más nueva, la baja, revisa su firma y la deja lista en una carpeta temporal.
    public static string Buscar(bool preparar)
    {
        if (string.IsNullOrEmpty(LlavePublica)) return "sin llave pública: no se instala nada";
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var wc = new WebClient())
        {
            wc.Headers[HttpRequestHeader.UserAgent] = "Pixbeast/" + Actual;
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            string json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
            string tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
            var v = LeerVersion(tag);
            if (v == null) return "no entendí la versión publicada";
            if (v <= Actual) return "al día (" + tag + ")";
            string zip = null, sig = null, base_ = "https://github.com/" + Repo + "/releases/download/";
            foreach (Match mm in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
            {
                string u = mm.Groups[1].Value;
                if (!u.StartsWith(base_, StringComparison.Ordinal)) continue;
                if (u.EndsWith(".zip.sig", StringComparison.Ordinal)) sig = u;
                else if (u.EndsWith(".zip", StringComparison.Ordinal)) zip = u;
            }
            if (zip == null || sig == null) return "la " + tag + " no trae zip firmado: no se instala";
            if (!preparar) return "hay versión nueva: " + tag;
            byte[] datos = wc.DownloadData(zip), firma;
            try { firma = Convert.FromBase64String(wc.DownloadString(sig).Trim()); } catch { return "firma ilegible en la " + tag + ": no se instala"; }
            if (!FirmaValida(datos, firma, LlavePublica)) return "FIRMA INVÁLIDA en la " + tag + ": no se instala";
            string dir = Path.Combine(Path.GetTempPath(), "pixbeast_actualizacion_" + v);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            string archivo = Path.Combine(dir, "paquete.zip");
            File.WriteAllBytes(archivo, datos);
            ZipFile.ExtractToDirectory(archivo, Path.Combine(dir, "x"));   // no deja escribir fuera de la carpeta
            string raiz = Path.Combine(dir, "x", "Pixbeast");
            if (!File.Exists(Path.Combine(raiz, "Pixbeast.exe"))) return "el zip de la " + tag + " no trae Pixbeast.exe";
            VersionPendiente = tag; Pendiente = raiz;
            return "lista la " + tag;
        }
    }

    // Copia la versión nueva sobre la carpeta de Pixbeast. El exe en uso no se puede pisar pero sí renombrar:
    // queda como Pixbeast_anterior.exe (por si hay que regresar). Las partidas no se tocan (el zip no las trae).
    public static string Instalar(string nueva, string dir)
    {
        string exe = Path.Combine(dir, "Pixbeast.exe"), ant = Path.Combine(dir, "Pixbeast_anterior.exe");
        try
        {
            string raiz = Path.GetFullPath(nueva).TrimEnd('\\') + "\\";
            foreach (var f in Directory.GetFiles(raiz, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetFullPath(f).Substring(raiz.Length);
                if (rel.Equals("Pixbeast.exe", StringComparison.OrdinalIgnoreCase)) continue;
                string dest = Path.GetFullPath(Path.Combine(dir, rel));
                if (!dest.StartsWith(Path.GetFullPath(dir).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(f, dest, true);
            }
            if (File.Exists(ant)) File.Delete(ant);
            if (File.Exists(exe)) File.Move(exe, ant);
            try { File.Copy(Path.Combine(raiz, "Pixbeast.exe"), exe); }
            catch { if (!File.Exists(exe) && File.Exists(ant)) File.Move(ant, exe); throw; }
            return null;
        }
        catch (Exception ex) { return ex.Message; }
    }
}

static class Ajustes
{
    public static bool Peleas = true;     // llegan Pixbeasts salvajes a pelear de vez en cuando
    public static int Tamano = 3;         // 2 Chica, 3 Normal, 4 Grande, 5 Grande+, 6 Gigante (píxeles de pantalla por píxel del sprite)
    public static int Record;             // mejor puntaje de la carrera
    public static int RecordResortera;    // mejor puntaje de la resortera (en una sola partida)
    public static int RecordVuelo;        // mejor puntaje del vuelo
    public static bool Frases = true;     // te dice frases de ánimo de vez en cuando
    public static bool Correr = true;     // a ratos corre sola en el muelle
    public static string Estilo = "hd";   // estilo de dibujo: hd (más detalle), suave (redondeado) o pixel
    public static bool Actualizar;        // actualización automática (apagada de inicio)
    public static DateTime UltimaBusqueda = DateTime.MinValue;
    public static int Opacidad = 100;     // 30 a 100 %: qué tanto se ve (la mascota, sus cacas y las peleas)
    public static double Alfa { get { return Opacidad / 100.0; } }
    static string Ruta { get { return Path.Combine(Mascota.Dir, "ajustes.txt"); } }

    static Ajustes()
    {
        try
        {
            if (!File.Exists(Ruta)) return;
            foreach (var l in File.ReadAllLines(Ruta))
            {
                var p = l.Split('=');
                if (p.Length != 2) continue;
                string k = p[0].Trim(), v = p[1].Trim();
                int n;
                if (k == "peleas") Peleas = v != "no";
                else if (k == "tamano" && int.TryParse(v, out n) && n >= 2 && n <= 6) Tamano = n;
                else if (k == "record" && int.TryParse(v, out n) && n >= 0) Record = n;
                else if (k == "recordResortera" && int.TryParse(v, out n) && n >= 0) RecordResortera = n;
                else if (k == "recordVuelo" && int.TryParse(v, out n) && n >= 0) RecordVuelo = n;
                else if (k == "correr") Correr = v != "no";
                else if (k == "frases") Frases = v != "no";
                else if (k == "estilo" && (v == "hd" || v == "suave" || v == "pixel")) Estilo = v;
                else if (k == "actualizar") Actualizar = v == "si";
                else if (k == "ultimaBusqueda") { DateTime f; if (DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out f)) UltimaBusqueda = f; }
                else if (k == "opacidad" && int.TryParse(v, out n) && n >= 30 && n <= 100) Opacidad = n;
            }
        }
        catch { }
    }

    public static bool Congelados;   // tras recuperar un respaldo, mientras Pixbeast se cierra para volver a abrirse
    public static void Guardar()
    {
        if (Congelados) return;
        try { File.WriteAllLines(Ruta, new[] { "# Ajustes de Pixbeast. Se cambian desde su ícono junto al reloj.", "peleas=" + (Peleas ? "si" : "no"), "tamano=" + Tamano, "record=" + Record, "recordResortera=" + RecordResortera, "recordVuelo=" + RecordVuelo, "correr=" + (Correr ? "si" : "no"), "frases=" + (Frases ? "si" : "no"), "opacidad=" + Opacidad, "estilo=" + Estilo, "actualizar=" + (Actualizar ? "si" : "no"), "ultimaBusqueda=" + UltimaBusqueda.ToString("s", CultureInfo.InvariantCulture) }); }
        catch (Exception ex) { Mascota.Log("error: no pude guardar ajustes: " + ex.Message); }
    }

    // Iniciar con Windows: el acceso de instalar_mascota.ps1 en la carpeta Inicio. Apagarlo solo le cambia el nombre.
    static string Acceso { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Pixbeast.lnk"); } }
    public static int ConWindows() { return File.Exists(Acceso) ? 1 : File.Exists(Acceso + ".desactivado") ? 0 : -1; }
    public static void CambiarConWindows()
    {
        try
        {
            if (ConWindows() == 1) File.Move(Acceso, Acceso + ".desactivado");
            else if (ConWindows() == 0) File.Move(Acceso + ".desactivado", Acceso);
        }
        catch (Exception ex) { Mascota.Log("error: inicio con Windows: " + ex.Message); }
    }
}

// ======================================================================= ÍCONO JUNTO AL RELOJ
// Clic (izquierdo o derecho) abre un menú con el mismo estilo de 16 bits.
// Usa la llamada directa de Windows (Shell_NotifyIcon) con una ventana oculta para recibir los clics:
// antes usaba WinForms, que cargaba dos bibliotecas enteras solo para esto.
class Bandeja
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public int cbSize; public IntPtr hWnd; public int uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public int dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public int uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public int dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(int msg, ref NOTIFYICONDATA d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadImage(IntPtr inst, string nombre, int tipo, int cx, int cy, int flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int ExtractIconEx(string archivo, int indice, IntPtr[] grandes, IntPtr[] chicos, int n);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    const int NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4, MENSAJE = 0x8001;

    // Para armar el ícono en memoria con el primer cuadro del sprite de la especie.
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint uso, out IntPtr bits, IntPtr seccion, uint desplazamiento);
    [DllImport("gdi32.dll")] static extern IntPtr CreateBitmap(int w, int h, uint planos, uint bits, byte[] datos);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref ICONINFO info);

    readonly Mascota m;
    readonly HwndSource ventana;
    IntPtr icono;                 // el que se ve junto al reloj
    readonly IntPtr iconoFijo;    // mascota.ico: el de siempre, por si algo falla
    string idIcono;               // especie que muestra el ícono
    readonly int lado;
    bool agregado;
    readonly int explorerReinicio;
    string tip = "Pixbeast";
    readonly bool soloPrueba;     // pruebas: arma y cambia íconos, pero no los pone junto al reloj
    int destruidos;               // íconos viejos destruidos (para las pruebas)

    public Bandeja(Mascota mascota) : this(mascota, false) { }

    Bandeja(Mascota mascota, bool prueba)
    {
        m = mascota;
        soloPrueba = prueba;
        // Ventana invisible (de nivel superior, para enterarse si Explorer se reinicia y volver a poner el ícono).
        ventana = new HwndSource(new HwndSourceParameters("PixbeastBandeja") { Width = 0, Height = 0, WindowStyle = 0, ExtendedWindowStyle = 0x80 });
        ventana.AddHook(Mensajes);
        explorerReinicio = RegisterWindowMessage("TaskbarCreated");
        lado = GetSystemMetrics(49);                         // SM_CXSMICON (ya trae el DPI: 16, 20, 24, 32...)
        if (lado < 16) lado = 16;
        var ico = Path.Combine(Mascota.Dir, "mascota.ico");
        if (File.Exists(ico)) iconoFijo = LoadImage(IntPtr.Zero, ico, 1, lado, lado, 0x10);   // IMAGE_ICON, LR_LOADFROMFILE
        if (iconoFijo == IntPtr.Zero)
        {
            var chicos = new IntPtr[1];
            if (ExtractIconEx(Assembly.GetExecutingAssembly().Location, 0, null, chicos, 1) > 0) iconoFijo = chicos[0];
        }
        icono = iconoFijo;
        Actualizar();
        if (soloPrueba) return;
        Enviar(NIM_ADD);
        agregado = true;
    }

    // Para las pruebas: recorre las especies con el mismo camino que la copia normal
    // (Actualizar, cambio de ícono, DestroyIcon del viejo), sin poner nada junto al reloj.
    // Devuelve null si todo salió bien, o qué falló.
    public static string ProbarCambios(Mascota mascota, string[] especies)
    {
        string antes = mascota.D.Id;
        var b = new Bandeja(mascota, true);
        try
        {
            if (b.icono == IntPtr.Zero || b.icono == b.iconoFijo) return "no armó el ícono de " + antes;
            int cambios = 0;
            foreach (var id in especies)
            {
                if (id == b.idIcono) continue;
                mascota.D.Id = id;
                b.Actualizar();
                cambios++;
                if (b.idIcono != id) return "no cambió a " + id;
                if (b.icono == IntPtr.Zero || b.icono == b.iconoFijo) return "no armó el ícono de " + id;
            }
            if (b.destruidos != cambios) return "destruyó " + b.destruidos + " íconos viejos de " + cambios;
            mascota.D.Id = "no_existe";
            b.Actualizar();
            if (b.icono != b.iconoFijo) return "sin sprite no volvió al ícono de siempre";
            mascota.D.Id = antes;
            b.Actualizar();
            if (b.icono == IntPtr.Zero || b.icono == b.iconoFijo) return "no volvió al ícono de " + antes;
            return null;
        }
        finally
        {
            mascota.D.Id = antes;
            b.Quitar();
        }
    }

    // Pone en el ícono la especie actual (al nacer, evolucionar o cambiar de mascota del equipo).
    // Se llama seguido (cada 2 s): si la especie no cambió, no hace nada.
    public void Actualizar()
    {
        string id = m.D.Id;
        if (id == idIcono) return;
        idIcono = id;
        IntPtr nuevo = IntPtr.Zero;
        try { nuevo = CrearIcono(id, lado); }
        catch (Exception ex) { Mascota.Log("error: ícono de la bandeja: " + ex.Message); }
        var viejo = icono;
        icono = nuevo != IntPtr.Zero ? nuevo : iconoFijo;
        if (agregado) Enviar(NIM_MODIFY);
        if (viejo != IntPtr.Zero && viejo != iconoFijo && viejo != icono) { DestroyIcon(viejo); destruidos++; }
        Mascota.Log("bandeja: ícono de " + id + " (" + lado + " px" + (nuevo != IntPtr.Zero ? ")" : ", el de siempre)"));
    }

    // Píxeles (BGRA, sin premultiplicar) del primer cuadro de la especie: recorta lo transparente,
    // lo deja cuadrado y lo escala a "tam" con vecino más cercano. null si no hay sprite.
    public static int[] Pixeles(string especie, int tam)
    {
        if (string.IsNullOrEmpty(especie) || tam < 1 || !Arte.Tiene(especie)) return null;
        var src = Arte.Cuadro(especie, 0, Arte.Crudo);
        int w = src.PixelWidth, h = src.PixelHeight;
        var px = new int[w * h];
        src.CopyPixels(px, w * 4, 0);
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (((px[y * w + x] >> 24) & 0xFF) > 0)
                {
                    if (x < x0) x0 = x; if (x > x1) x1 = x;
                    if (y < y0) y0 = y; if (y > y1) y1 = y;
                }
        if (x1 < 0) return null;
        int lw = x1 - x0 + 1, lh = y1 - y0 + 1, l = Math.Max(lw, lh);
        int ox = x0 - (l - lw) / 2, oy = y0 - (l - lh);      // centrado a lo ancho, pegado abajo
        var r = new int[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                int sx = ox + x * l / tam, sy = oy + y * l / tam;
                if (sx >= 0 && sy >= 0 && sx < w && sy < h) r[y * tam + x] = px[sy * w + sx];
            }
        return r;
    }

    // HICON de la especie (hay que destruirlo con Destruir). IntPtr.Zero si no se pudo.
    public static IntPtr CrearIcono(string especie, int tam)
    {
        var px = Pixeles(especie, tam);
        if (px == null) return IntPtr.Zero;
        var bi = new BITMAPINFOHEADER { biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER)), biWidth = tam, biHeight = -tam, biPlanes = 1, biBitCount = 32 };
        IntPtr bits;
        IntPtr color = CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
        if (color == IntPtr.Zero || bits == IntPtr.Zero) { if (color != IntPtr.Zero) DeleteObject(color); return IntPtr.Zero; }
        Marshal.Copy(px, 0, bits, px.Length);
        // Máscara en ceros: Windows usa el canal alfa del color.
        IntPtr mascara = CreateBitmap(tam, tam, 1, 1, new byte[((tam + 15) / 16) * 2 * tam]);
        IntPtr h = IntPtr.Zero;
        if (mascara != IntPtr.Zero)
        {
            var info = new ICONINFO { fIcon = true, hbmMask = mascara, hbmColor = color };
            h = CreateIconIndirect(ref info);
            DeleteObject(mascara);
        }
        DeleteObject(color);
        return h;
    }

    public static void Destruir(IntPtr h) { if (h != IntPtr.Zero) DestroyIcon(h); }

    // Para las pruebas: crea y destruye el ícono de la especie a varios tamaños.
    public static bool Probar(string especie)
    {
        foreach (int t in new[] { 16, 20, 24, 32 })
        {
            var h = CrearIcono(especie, t);
            if (h == IntPtr.Zero) return false;
            Destruir(h);
        }
        return true;
    }

    NOTIFYICONDATA Datos()
    {
        return new NOTIFYICONDATA
        {
            cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA)), hWnd = ventana.Handle, uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP, uCallbackMessage = MENSAJE, hIcon = icono, szTip = tip,
            szInfo = "", szInfoTitle = ""
        };
    }

    void Enviar(int que) { var d = Datos(); Shell_NotifyIcon(que, ref d); }

    IntPtr Mensajes(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool manejado)
    {
        if (msg == MENSAJE)
        {
            int ev = (int)((long)l & 0xFFFF);
            if (ev == 0x0202 || ev == 0x0205) { manejado = true; m.Dispatcher.BeginInvoke((Action)Abrir); }   // soltar clic izquierdo o derecho
        }
        else if (msg == explorerReinicio) Enviar(NIM_ADD);
        return IntPtr.Zero;
    }

    void Abrir()
    {
        var e = m.D.Esp;
        string t = "Pixbeast · " + m.D.Nombre + (e.Etapa > 0 ? " Lv " + m.D.Nivel : "");
        tip = t.Length > 63 ? t.Substring(0, 63) : t;
        Actualizar();
        Enviar(NIM_MODIFY);
        MenuBandeja.Mostrar(m);
    }

    public void Quitar()
    {
        if (agregado) Enviar(NIM_DELETE);
        agregado = false;
        if (icono != IntPtr.Zero && icono != iconoFijo) DestroyIcon(icono);
        if (iconoFijo != IntPtr.Zero) DestroyIcon(iconoFijo);
        icono = IntPtr.Zero;
        ventana.Dispose();
    }
}

// Ajustes: interruptores, tamaño y transparencia (antes estaban todos en el menú del reloj).
// ======================================================================= RESPALDO
// Tu mascota no vive en Pixbeast.exe sino en archivos de texto de su carpeta: si formateas, se van con ella.
// Respaldar = un solo .zip con la partida (mascota.txt y sus copias, reserva\ y ajustes.txt) para guardarlo en una
// USB o en la nube. Recuperar = elegir ese .zip (o el mascota.txt de una carpeta de Pixbeast copiada a mano) y poner
// esa partida en esta carpeta; la de antes no se borra: se aparta en antes_de_recuperar\<fecha>\.
static class Respaldo
{
    static readonly string[] Sueltos = { "mascota.txt", "mascota.txt.bak", "mascota.txt.bak2", "ajustes.txt" };
    const int MaxBytes = 1 << 20;   // una partida pesa menos de 1 KB: algo más grande no es parte de una
    const int MaxArchivos = 300;
    public const string Filtro = "Respaldo de Pixbeast (*.zip o mascota.txt)|*.zip;mascota.txt|Todos los archivos (*.*)|*.*";

    public class Contenido
    {
        public readonly Dictionary<string, byte[]> Archivos = new Dictionary<string, byte[]>();   // nombre con '/' -> bytes
        public Datos Mascota; public int Reserva; public string Origen;
    }

    // ¿Este nombre (con '/', como dentro del zip) es parte de una partida? Solo esos se leen y se escriben:
    // nada de "..", unidades ni subcarpetas raras.
    public static bool Valido(string n)
    {
        if (string.IsNullOrEmpty(n) || n.Contains("..") || n.Contains(":") || n.Contains("\\") || n.StartsWith("/")) return false;
        foreach (var s in Sueltos) if (n == s) return true;
        string resto = n.StartsWith("reserva/liberadas/") ? n.Substring(18) : n.StartsWith("reserva/") ? n.Substring(8) : null;
        return resto != null && resto.Length > 4 && resto.EndsWith(".txt") && resto.IndexOf('/') < 0 && resto.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    // Los archivos de la partida que hay en una carpeta: nombre con '/' -> ruta.
    static List<KeyValuePair<string, string>> Archivos(string dir)
    {
        var l = new List<KeyValuePair<string, string>>();
        foreach (var s in Sueltos) { var f = Path.Combine(dir, s); if (File.Exists(f)) l.Add(new KeyValuePair<string, string>(s, f)); }
        foreach (var sub in new[] { "reserva", "reserva/liberadas" })
        {
            var d = Path.Combine(dir, sub.Replace('/', '\\'));
            if (Directory.Exists(d))
                foreach (var f in Directory.GetFiles(d, "*.txt"))
                {
                    string n = sub + "/" + Path.GetFileName(f);
                    if (Valido(n)) l.Add(new KeyValuePair<string, string>(n, f));
                }
        }
        return l;
    }

    const string Leeme =
        "RESPALDO DE PIXBEAST\r\n\r\nEste zip tiene tu mascota, tu equipo (reserva) y tus récords.\r\n\r\n" +
        "Para recuperarla: instala Pixbeast, abre Ajustes (clic en su ícono junto al reloj)\r\n" +
        "y elige \"Recuperar un respaldo...\". Luego busca este archivo.\r\n\r\n" +
        "No lo descomprimas ni cambies los archivos de adentro.\r\n";

    // Arma el zip en 'destino': primero en un temporal al lado, lo comprueba y luego lo pone en su lugar.
    // Devuelve null o el error.
    public static string Crear(string dir, string destino)
    {
        var archivos = Archivos(dir);
        if (!archivos.Exists(a => a.Key == "mascota.txt")) return "no encontré mascota.txt";
        string tmp = destino + ".tmp";
        try
        {
            if (File.Exists(tmp)) File.Delete(tmp);
            using (var z = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                foreach (var a in archivos) z.CreateEntryFromFile(a.Value, a.Key, CompressionLevel.Optimal);
                using (var w = new StreamWriter(z.CreateEntry("LEEME.txt").Open(), new UTF8Encoding(true))) w.Write(Leeme);
            }
            string err;
            if (Leer(tmp, out err) == null) throw new IOException("el respaldo no se pudo comprobar: " + err);
            if (File.Exists(destino)) File.Delete(destino);
            File.Move(tmp, destino);
            return null;
        }
        catch (Exception ex) { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } return ex.Message; }
    }

    // Lee un respaldo: un .zip hecho con Respaldar, o el mascota.txt de una carpeta de Pixbeast copiada a mano.
    // Devuelve null (y el motivo en 'error') si no trae una mascota que se pueda leer.
    public static Contenido Leer(string ruta, out string error)
    {
        error = null;
        var c = new Contenido { Origen = Path.GetFileName(ruta) };
        try
        {
            if (ruta.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || ruta.EndsWith(".zip.tmp", StringComparison.OrdinalIgnoreCase))
            {
                using (var z = ZipFile.OpenRead(ruta))
                {
                    if (z.Entries.Count > MaxArchivos) { error = "trae demasiados archivos"; return null; }
                    foreach (var e in z.Entries)
                    {
                        if (!Valido(e.FullName)) continue;                       // LEEME.txt y cualquier otra cosa se ignoran
                        if (e.Length > MaxBytes) { error = e.FullName + " es demasiado grande"; return null; }
                        using (var s = e.Open())
                        using (var ms = new MemoryStream())
                        {
                            var buf = new byte[8192]; int n, total = 0;
                            while ((n = s.Read(buf, 0, buf.Length)) > 0) { total += n; if (total > MaxBytes) { error = e.FullName + " es demasiado grande"; return null; } ms.Write(buf, 0, n); }
                            c.Archivos[e.FullName] = ms.ToArray();
                        }
                    }
                }
            }
            else if (Path.GetFileName(ruta).Equals("mascota.txt", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var a in Archivos(Path.GetDirectoryName(ruta)))
                {
                    if (new FileInfo(a.Value).Length > MaxBytes) { error = a.Key + " es demasiado grande"; return null; }
                    c.Archivos[a.Key] = File.ReadAllBytes(a.Value);
                }
            }
            else { error = "elige un respaldo .zip o un mascota.txt"; return null; }
        }
        catch (Exception ex) { error = "no se pudo abrir (" + ex.Message + ")"; return null; }

        if (!c.Archivos.ContainsKey("mascota.txt") && !c.Archivos.ContainsKey("mascota.txt.bak")) { error = "no trae ninguna mascota"; return null; }
        // Se lee con el mismo lector de siempre (en una carpeta temporal): si no se puede leer, no se recupera.
        string tmp = Path.Combine(Path.GetTempPath(), "pixbeast_respaldo_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(tmp);
            foreach (var s in new[] { "mascota.txt", "mascota.txt.bak", "mascota.txt.bak2" })
                if (c.Archivos.ContainsKey(s)) File.WriteAllBytes(Path.Combine(tmp, s), c.Archivos[s]);
            string origen;
            var d = Datos.Cargar(Path.Combine(tmp, "mascota.txt"), out origen);
            if (origen == "nuevo" || origen.StartsWith("dañado")) { error = "la mascota del respaldo está dañada"; return null; }
            c.Mascota = d;
        }
        catch (Exception ex) { error = "no se pudo leer la mascota (" + ex.Message + ")"; return null; }
        finally { try { Directory.Delete(tmp, true); } catch { } }
        foreach (var k in c.Archivos.Keys) if (k.StartsWith("reserva/") && !k.StartsWith("reserva/liberadas/")) c.Reserva++;
        return c;
    }

    // Pone la partida del respaldo en 'dir'. Antes copia la de ahora a antes_de_recuperar\<fecha>\ y, si algo falla
    // a medio camino, la regresa. Devuelve null o el error.
    public static string Aplicar(Contenido c, string dir)
    {
        string raiz = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
        Func<string, string> ruta = n =>
        {
            string r = Path.GetFullPath(Path.Combine(dir, n.Replace('/', '\\')));
            if (!Valido(n) || !r.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) throw new IOException("nombre no válido: " + n);
            return r;
        };
        var actuales = Archivos(dir);
        string aparte = Path.Combine(dir, "antes_de_recuperar", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        try
        {
            foreach (var a in actuales)
            {
                string destino = Path.Combine(aparte, a.Key.Replace('/', '\\'));
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                File.Copy(a.Value, destino, true);
            }
        }
        catch (Exception ex) { return "no pude apartar la partida de ahora (" + ex.Message + ")"; }
        var escritos = new List<string>();
        try
        {
            foreach (var a in actuales) File.Delete(a.Value);
            foreach (var kv in c.Archivos)
            {
                string destino = ruta(kv.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                File.WriteAllBytes(destino, kv.Value);
                escritos.Add(destino);
            }
            return null;
        }
        catch (Exception ex)
        {
            // Algo falló: quita lo que alcanzó a escribir y regresa la partida de antes.
            foreach (var f in escritos) try { File.Delete(f); } catch { }
            foreach (var a in actuales) try { File.Copy(Path.Combine(aparte, a.Key.Replace('/', '\\')), a.Value, true); } catch { }
            return ex.Message;
        }
    }

    // Dónde abrir el cuadro de guardar: una USB conectada, si no OneDrive, si no Documentos.
    public static string CarpetaSugerida()
    {
        try { foreach (var u in DriveInfo.GetDrives()) if (u.DriveType == DriveType.Removable && u.IsReady) return u.RootDirectory.FullName; } catch { }
        string od = Environment.GetEnvironmentVariable("OneDrive");
        if (!string.IsNullOrEmpty(od) && Directory.Exists(od)) return od;
        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    public static string NombreSugerido(Datos d)
    {
        string n = d.Nombre;
        foreach (var ch in Path.GetInvalidFileNameChars()) n = n.Replace(ch, '_');
        return "Pixbeast-respaldo-" + n.Replace(' ', '_') + "-" + DateTime.Now.ToString("yyyy-MM-dd") + ".zip";
    }
}

class AjustesVentana : Window
{
    readonly Mascota m;
    Action<int> enfocado;   // el deslizador bajo el mouse: las flechas izquierda/derecha lo mueven

    // Deslizador de 16 bits: una fila de bloques. Clic o arrastrar elige el valor; también la rueda del mouse
    // y las flechas con el mouse encima. Cada cambio se aplica al momento (sin cerrar el menú).
    // desdeCero: el mínimo se ve con todos los bloques vacíos (para la transparencia: 0 % = nada lleno).
    UIElement Deslizador(int icono, int min, int max, int valor, Func<int, string> texto, Action<int> cambio, bool desdeCero = false)
    {
        const double Bloque = 16, Hueco = 3;
        int n = max - min + (desdeCero ? 0 : 1), actual = Math.Max(min, Math.Min(max, valor));
        var amarillo = new SolidColorBrush(Arte.Hex("FFE45C")); var vacio = new SolidColorBrush(Arte.Hex("2A2238"));
        var borde = new SolidColorBrush(Arte.K);

        var fila = new StackPanel { Orientation = Orientation.Horizontal };
        var cursor = Arte.Texto("►", 13, Arte.Hex("FFE45C")); cursor.Visibility = Visibility.Hidden; cursor.Margin = new Thickness(0, 0, 3, 0); cursor.VerticalAlignment = VerticalAlignment.Center;
        var ic = Arte.Imagen(Arte.Icono(icono), 1); ic.Margin = new Thickness(0, 0, 5, 0); ic.VerticalAlignment = VerticalAlignment.Center;
        var lbl = Arte.Texto(texto(actual), 13, Colors.White); lbl.VerticalAlignment = VerticalAlignment.Center;
        fila.Children.Add(cursor); fila.Children.Add(ic); fila.Children.Add(lbl);

        var barra = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent, Margin = new Thickness(36, 3, 10, 4), Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left };
        var bloques = new List<Border>();
        for (int i = 0; i < n; i++)
        {
            var b = new Border { Width = Bloque, Height = 10, BorderBrush = borde, BorderThickness = new Thickness(2), Margin = new Thickness(0, 0, i < n - 1 ? Hueco : 0, 0) };
            bloques.Add(b); barra.Children.Add(b);
        }
        Action pintar = () => { for (int i = 0; i < n; i++) bloques[i].Background = min + i + (desdeCero ? 1 : 0) <= actual ? amarillo : vacio; lbl.Text = texto(actual); };
        Action<int> poner = v => { v = Math.Max(min, Math.Min(max, v)); if (v == actual) return; actual = v; pintar(); cambio(v); };
        Action<double> desdeX = x => poner(min + (desdeCero ? (int)Math.Round(x / (Bloque + Hueco)) : (int)Math.Floor(x / (Bloque + Hueco))));
        pintar();

        var caja = new StackPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 2, 0, 2) };
        caja.Children.Add(fila); caja.Children.Add(barra);
        Action<int> mover = d => poner(actual + d);
        caja.MouseEnter += (s, e) => { cursor.Visibility = Visibility.Visible; lbl.Foreground = amarillo; enfocado = mover; };
        caja.MouseLeave += (s, e) => { cursor.Visibility = Visibility.Hidden; lbl.Foreground = Brushes.White; if (enfocado == mover) enfocado = null; };
        caja.MouseWheel += (s, e) => { mover(e.Delta > 0 ? 1 : -1); e.Handled = true; };
        barra.MouseLeftButtonDown += (s, e) => { barra.CaptureMouse(); desdeX(e.GetPosition(barra).X); e.Handled = true; };
        barra.MouseMove += (s, e) => { if (barra.IsMouseCaptured) desdeX(e.GetPosition(barra).X); };
        barra.MouseLeftButtonUp += (s, e) => { barra.ReleaseMouseCapture(); e.Handled = true; };
        return caja;
    }


    public AjustesVentana(Mascota mascota)
    {
        m = mascota;
        Ventanas.Estilo(this, "Ajustes");
        PreviewKeyDown += (s, ev) => { if (enfocado != null && (ev.Key == Key.Left || ev.Key == Key.Right)) { enfocado(ev.Key == Key.Right ? 1 : -1); ev.Handled = true; } };
        Armar();
    }

    // Los interruptores vuelven a armar la ventana para mostrar su nuevo valor.
    void Armar()
    {
        enfocado = null;
        var sp = new StackPanel { MinWidth = 280 };
        sp.Children.Add(Ventanas.Titulo("AJUSTES", "Los cambios se guardan y se ven al momento."));
        Action<int, string, bool, Action> op = (icono, texto, activo, accion) =>
            sp.Children.Add(MenuMascota.Opcion(icono, texto, activo, () => { accion(); Armar(); }, this));

        sp.Children.Add(Ventanas.Seccion("QUÉ HACE SOLA"));
        op(Arte.IEspada, "Peleas al azar: " + (Ajustes.Peleas ? "Sí" : "No"), true, () =>
        {
            Ajustes.Peleas = !Ajustes.Peleas; Ajustes.Guardar();
            if (!Ajustes.Peleas && PeleaEscritorio.Actual != null) PeleaEscritorio.Actual.Cortar("Ajustes");
        });
        op(Arte.INota, "Frases de ánimo: " + (Ajustes.Frases ? "Sí" : "No"), true, () => { Ajustes.Frases = !Ajustes.Frases; Ajustes.Guardar(); });
        op(Arte.IPelota, "Carreras solas: " + (Ajustes.Correr ? "Sí" : "No"), true, () =>
        {
            Ajustes.Correr = !Ajustes.Correr; Ajustes.Guardar();
            if (!Ajustes.Correr) m.DetenerCarrera("Ajustes");
        });

        sp.Children.Add(Ventanas.Seccion("CÓMO SE VE"));
        string[] estilos = { "hd", "suave", "pixel" }, nombres = { "HD", "Suave", "Pixel" };
        int ie = Math.Max(0, Array.IndexOf(estilos, Ajustes.Estilo));
        op(Arte.IBrillo, "Estilo: " + nombres[ie], true, () => m.CambiarEstilo(estilos[(ie + 1) % 3]));
        string[] tam = { "", "", "Chica", "Normal", "Grande", "Grande+", "Gigante" };
        sp.Children.Add(Deslizador(Arte.IBascula, 2, 6, Ajustes.Tamano, v => "Tamaño: " + tam[v], v => { if (v != Ajustes.Tamano) m.CambiarTamano(v); }));
        // Transparencia de 0 a 70 % (opacidad de 100 a 30 %): más bloques llenos = más transparente.
        sp.Children.Add(Deslizador(Arte.ISol, 0, 7, (100 - Ajustes.Opacidad) / 10, v => "Transparencia: " + (v * 10) + " %",
            v => { if (100 - v * 10 != Ajustes.Opacidad) m.CambiarOpacidad(100 - v * 10); }, true));

        sp.Children.Add(Ventanas.Seccion("WINDOWS"));
        int cw = Ajustes.ConWindows();
        op(Arte.IEstrella, "Iniciar con Windows: " + (cw == 1 ? "Sí" : "No"), cw >= 0, Ajustes.CambiarConWindows);
        op(Arte.IRayo, "Actualizar solo: " + (Ajustes.Actualizar ? "Sí" : "No"), true, () =>
        {
            Ajustes.Actualizar = !Ajustes.Actualizar; Ajustes.Guardar();
            if (Ajustes.Actualizar) Actualizador.Revisar(m, true);
        });
        var nota = Arte.Texto("Una vez al día busca en GitHub. Solo instala\nversiones firmadas por el autor.", 10, Ventanas.Claro);
        nota.Margin = new Thickness(36, 0, 0, 4); sp.Children.Add(nota);

        sp.Children.Add(Ventanas.Seccion("TU PARTIDA"));
        if (porRecuperar == null)
        {
            op(Arte.ICorazon, "Respaldar mi mascota...", true, GuardarRespaldo);
            op(Arte.IReloj, "Recuperar un respaldo...", true, ElegirRespaldo);
            var nota2 = Arte.Texto("Si vas a formatear o cambiar de PC, guarda\nel respaldo en una USB o en la nube.", 10, Ventanas.Claro);
            nota2.Margin = new Thickness(36, 0, 0, 4); sp.Children.Add(nota2);
        }
        else
        {
            // Confirmar: qué trae el respaldo y qué pasa con la partida de ahora.
            var d = porRecuperar.Mascota;
            string quien = d.Nombre + (string.IsNullOrEmpty(d.Apodo) ? "" : " (" + d.Esp.Nombre + ")") + (d.Esp.Etapa > 0 ? ", nivel " + d.Nivel : "");
            string ahora = m != null ? " (" + m.D.Nombre + (m.D.Esp.Etapa > 0 ? ", nivel " + m.D.Nivel : "") + ")" : "";
            var t = Arte.Texto(string.Format("Respaldo: {0}{1}\nguardado el {2:dd/MM/yyyy HH:mm}.\n\nToma el lugar de tu partida de ahora{3}.\nEsa no se borra: queda en antes_de_recuperar.",
                quien, porRecuperar.Reserva > 0 ? " + " + porRecuperar.Reserva + " en reserva" : "", d.Guardado, ahora), 11, Colors.White);
            t.Margin = new Thickness(8, 2, 0, 6); sp.Children.Add(t);
            sp.Children.Add(MenuMascota.Opcion(Arte.IReloj, "Sí, recuperar", true, () =>
            {
                var c = porRecuperar; porRecuperar = null;
                if (m == null) { Armar(); return; }
                Close();
                var r = m.Recuperar(c);   // si sale bien, Pixbeast se cierra y se vuelve a abrir con la partida del respaldo
                if (r != null) m.Decir(r, 120);
            }, this));
            op(-1, "Cancelar", true, () => porRecuperar = null);
        }
        if (aviso != null)
        {
            var a = Arte.Texto(aviso, 11, avisoBien ? Ventanas.Amarillo : Arte.Hex("FF6A4B"));
            a.TextWrapping = TextWrapping.Wrap; a.MaxWidth = 300; a.HorizontalAlignment = HorizontalAlignment.Left; a.Margin = new Thickness(8, 2, 0, 4);
            sp.Children.Add(a);
        }
        op(Arte.ITrofeo, "Abrir su carpeta", true, () => { try { System.Diagnostics.Process.Start("explorer.exe", Mascota.Dir); } catch { } });

        var cerrar = MenuMascota.Opcion(-1, "Cerrar", true, Close, this);
        ((FrameworkElement)cerrar).Margin = new Thickness(0, 10, 0, 0);
        sp.Children.Add(cerrar);
        Content = Arte.Caja(sp);
    }

    // ---------------------------------------------------------------- respaldo
    Respaldo.Contenido porRecuperar;   // respaldo elegido, esperando que confirmes
    string aviso; bool avisoBien;

    void GuardarRespaldo()
    {
        aviso = null;
        if (m == null) return;
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Guarda el respaldo en una USB o en la nube", FileName = Respaldo.NombreSugerido(m.D), DefaultExt = ".zip", AddExtension = true,
            Filter = "Respaldo de Pixbeast (*.zip)|*.zip", InitialDirectory = Respaldo.CarpetaSugerida(), OverwritePrompt = true
        };
        if (dlg.ShowDialog(this) != true) return;
        string destino = dlg.FileName;
        if (!destino.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) destino += ".zip";
        string err = m.Respaldar(destino);
        if (err != null) { aviso = "No pude respaldar: " + err; avisoBien = false; return; }
        aviso = "Listo, respaldo guardado en:\n" + destino; avisoBien = true;
        // En el mismo disco de Windows (y fuera de OneDrive) se borraría al formatear.
        string od = Environment.GetEnvironmentVariable("OneDrive");
        bool enNube = !string.IsNullOrEmpty(od) && destino.StartsWith(od.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
        if (!enNube && string.Equals(Path.GetPathRoot(destino), Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase))
            aviso += "\nOjo: está en el disco de Windows. Antes de formatear, cópialo a una USB o a la nube.";
    }

    void ElegirRespaldo()
    {
        aviso = null;
        if (m == null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Elige tu respaldo de Pixbeast", Filter = Respaldo.Filtro, InitialDirectory = Respaldo.CarpetaSugerida(), CheckFileExists = true };
        if (dlg.ShowDialog(this) != true) return;
        if (string.Equals(Path.GetDirectoryName(Path.GetFullPath(dlg.FileName)).TrimEnd('\\'), Mascota.Dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        { aviso = "Esa es la partida de ahora: elige la de tu respaldo."; avisoBien = false; return; }
        string err;
        var c = Respaldo.Leer(dlg.FileName, out err);
        if (c == null) { aviso = "Ese archivo no sirve: " + err; avisoBien = false; return; }
        porRecuperar = c;
    }

    // Para la vista previa: la ventana preguntando si recuperar este respaldo.
    public void MostrarRecuperar(Respaldo.Contenido c) { porRecuperar = c; Armar(); }
}

class MenuBandeja : Window
{
    static MenuBandeja abierto;
    public static void Mostrar(Mascota m)
    {
        if (abierto != null) { abierto.Close(); return; }
        abierto = new MenuBandeja(m);
        abierto.Show(); abierto.Activate();
    }

    public MenuBandeja(Mascota m)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        var e = m.D.Esp;
        var sp = new StackPanel { MinWidth = 200 };

        var cab = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        var ins = Arte.Imagen(Arte.Icono(Arte.Insignia(e.Linea)), 2); ins.Margin = new Thickness(0, 0, 8, 0);
        cab.Children.Add(ins);
        var nom = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nom.Children.Add(Arte.Texto("PIXBEAST", 15, Colors.White));
        nom.Children.Add(Arte.Texto(m.D.Nombre + (e.Etapa > 0 ? " · Lv " + m.D.Nivel : "") + (m.Escondida ? " · oculta" : ""), 11, Arte.Hex("BFC8FF")));
        cab.Children.Add(nom);
        sp.Children.Add(cab);
        sp.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Arte.Hex("6E82FF")), Margin = new Thickness(0, 2, 0, 4) });

        Action<int, string, bool, Action> op = (icono, texto, activo, accion) =>
            sp.Children.Add(MenuMascota.Opcion(icono, texto, activo, () => { Close(); accion(); }, this));
        op(Arte.ICorazon, "Abrir su menú", !m.Escondida && !m.EnBatalla && !m.MenuAbierto, m.AbrirMenu);
        if (m.Escondida) op(Arte.ISol, "Mostrar a Pixbeast", true, m.Mostrar);
        else op(Arte.IReloj, "Ocultar 1 hora", true, () => m.Ocultar(60));
        op(Arte.IBascula, "Ajustes...", !m.MenuAbierto, m.AbrirAjustes);
        sp.Children.Add(new Border { Height = 2, Background = new SolidColorBrush(Arte.Hex("6E82FF")), Margin = new Thickness(0, 4, 0, 4) });
        op(Arte.IAlerta, "Apagar Pixbeast", true, m.Apagar);

        Content = Arte.Caja(sp);
        // Arriba del cursor, dentro de la pantalla (junto al reloj).
        Loaded += (s, ev) =>
        {
            var c = Win.Cursor(); var wa = SystemParameters.WorkArea;
            Left = Math.Max(wa.Left + 4, Math.Min(wa.Right - ActualWidth - 4, c.X - ActualWidth / 2));
            Top = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - ActualHeight - 6, c.Y - ActualHeight - 8));
        };
        Deactivated += (s, ev) => { if (IsVisible) Close(); };
        KeyDown += (s, ev) => { if (ev.Key == Key.Escape) Close(); };
        Closed += (s, ev) => { abierto = null; m.Dispatcher.BeginInvoke((Action)Win.Adelgazar, DispatcherPriority.ApplicationIdle); };
    }
}

// ======================================================================= CARRERA (minijuego)
// Tu mascota corre y brinca pinos, arbustos, rocas y troncos; desde los 300 puntos salen pájaros a tres alturas.
// Espacio, flecha arriba o clic = saltar. Flecha abajo = agacharse (en el aire, baja más rápido). Esc = salir.
// Todo se mide en píxeles del juego (1 = un píxel del sprite) y se dibuja a 2 píxeles de pantalla por píxel.
// <especie>_correr.png: 0-3 correr, 4 sube, 5 baja, 6 agachada, 7 tropieza. Sin esa hoja usa sus cuadros de siempre.
// carrera.png (32x32 en 4x2): 0 pino chico, 1 pino alto, 2 arbusto, 3 roca, 4 tronco, 5 dos piedras, 6-7 pájaro.
class Carrera : Window
{
    const int U = 2, AnchoJ = 300, AltoJ = 104, Piso = 94, PX = 26;
    readonly Mascota m; readonly string id; readonly bool hojaCorrer, hojaAcciones;
    readonly double s;                                   // DIP por píxel del juego
    readonly Canvas juego = new Canvas();
    readonly Image yo;
    readonly TextBlock txtPuntos, txtRecord, aviso;
    readonly DispatcherTimer reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Random rnd = new Random();
    class Obs { public Image I; public double X, Y; public int Tipo; public Int32Rect C; }
    readonly List<Obs> obs = new List<Obs>();
    readonly List<FrameworkElement> piedritas = new List<FrameworkElement>(), nubes = new List<FrameworkElement>();
    readonly Canvas colinas = new Canvas();
    double y = Piso, vy, vel, dist, proximo;
    bool agachado, enJuego, perdio;
    int t, pedidoHasta = -1, puntos, carreras, mejorSesion, totalSesion;
    public bool Auto;                                    // juega sola (para la prueba)
    public int Muertes;

    public Carrera(Mascota mascota)
    {
        m = mascota; id = m.D.Id;
        hojaCorrer = Arte.Tiene(id + "_correr"); hojaAcciones = Arte.Tiene(id + "_acciones");
        s = Arte.Px(U);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        Title = "Pixbeast · Carrera";

        bool noche = DateTime.Now.Hour >= 20 || DateTime.Now.Hour < 7;
        juego.Width = AnchoJ * s; juego.Height = AltoJ * s; juego.ClipToBounds = true;
        juego.Background = new LinearGradientBrush(Arte.Hex(noche ? "101848" : "4F9BE0"), Arte.Hex(noche ? "2E44B8" : "BFE6FF"), 90);
        if (noche)
            for (int i = 0; i < 18; i++) Poner(Cuadro(1, 1, "FFF6C8"), rnd.Next(AnchoJ), rnd.Next(Piso - 40));
        for (int i = 0; i < 3; i++) { var n = Nube(); nubes.Add(n); Poner(n, i * 110 + rnd.Next(40), 8 + rnd.Next(26)); }
        // Dos tramos de colinas iguales, uno tras otro, que se recorren despacio (efecto de profundidad).
        for (int k = 0; k < 2; k++)
        {
            var c = new Canvas();
            c.Children.Add(Colina(0, 150, 26, noche ? "24406A" : "6FAF6A"));
            c.Children.Add(Colina(110, 300, 34, noche ? "1C3458" : "5A9A58"));
            c.Children.Add(Colina(200, 300, 20, noche ? "24406A" : "6FAF6A"));
            Canvas.SetLeft(c, k * AnchoJ * s); colinas.Children.Add(c);
        }
        juego.Children.Add(colinas);
        Poner(Cuadro(AnchoJ, AltoJ - Piso, noche ? "3B2A1E" : "8B5A2B"), 0, Piso);
        Poner(Cuadro(AnchoJ, 2, noche ? "2E6B2A" : "5CBF4A"), 0, Piso);
        for (int i = 0; i < 14; i++) { var p = Cuadro(1 + rnd.Next(3), 1, noche ? "2A1C12" : "6B3F1E"); piedritas.Add(p); Poner(p, rnd.Next(AnchoJ), Piso + 3 + rnd.Next(AltoJ - Piso - 4)); }

        yo = Arte.Imagen(Cuadro(0), U); juego.Children.Add(yo);

        txtPuntos = Arte.Texto("00000", 15, Colors.White);
        txtRecord = Arte.Texto("REC " + Ajustes.Record.ToString("00000"), 12, Arte.Hex("FFE45C"));
        aviso = Arte.Texto("", 13, Colors.White); aviso.TextAlignment = TextAlignment.Center;
        var avisoCaja = new Border { Background = new SolidColorBrush(Color.FromArgb(190, 0x10, 0x18, 0x48)), Padding = new Thickness(8, 4, 8, 4), CornerRadius = new CornerRadius(3), Child = aviso, IsHitTestVisible = false };
        avisoCaja.Loaded += (sd, ev) => { Canvas.SetLeft(avisoCaja, (juego.Width - avisoCaja.ActualWidth) / 2); Canvas.SetTop(avisoCaja, 10 * s); };
        aviso.SizeChanged += (sd, ev) => Canvas.SetLeft(avisoCaja, (juego.Width - avisoCaja.ActualWidth) / 2);
        juego.Children.Add(avisoCaja);
        Canvas.SetLeft(avisoCaja, AnchoJ * s / 4); Canvas.SetTop(avisoCaja, 10 * s);

        var cab = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent };
        var der = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        txtRecord.Margin = new Thickness(0, 0, 14, 0); txtRecord.VerticalAlignment = VerticalAlignment.Center;
        der.Children.Add(txtRecord); der.Children.Add(txtPuntos);
        DockPanel.SetDock(der, Dock.Right); cab.Children.Add(der);
        var tit = new StackPanel { Orientation = Orientation.Horizontal };
        var ic = Arte.Imagen(Arte.Icono(Arte.IEstrella), 1); ic.Margin = new Thickness(0, 0, 6, 0); ic.VerticalAlignment = VerticalAlignment.Center;
        tit.Children.Add(ic); tit.Children.Add(Arte.Texto("CARRERA · " + m.D.Nombre.ToUpper(), 14, Colors.White));
        cab.Children.Add(tit);
        cab.MouseLeftButtonDown += (sd, ev) => { try { DragMove(); } catch { } };   // se arrastra del título
        var pie = Arte.Texto("ESPACIO / ↑ / CLIC saltar   ↓ agacharse   ESC salir", 11, Arte.Hex("BFC8FF"));
        pie.Margin = new Thickness(0, 6, 0, 0);
        var sp = new StackPanel();
        sp.Children.Add(cab);
        sp.Children.Add(new Border { BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(2), Child = juego });
        sp.Children.Add(pie);
        Content = Arte.Caja(sp);

        juego.MouseLeftButtonDown += (sd, ev) => Saltar();
        KeyDown += (sd, ev) =>
        {
            if (ev.Key == Key.Escape) Close();
            else if (ev.Key == Key.Space || ev.Key == Key.Up || ev.Key == Key.W) Saltar();
            else if (ev.Key == Key.Down || ev.Key == Key.S) agachado = true;
            ev.Handled = true;
        };
        KeyUp += (sd, ev) => { if (ev.Key == Key.Down || ev.Key == Key.S) agachado = false; };
        Loaded += (sd, ev) =>
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Left + (wa.Width - ActualWidth) / 2; Top = Math.Max(wa.Top, wa.Bottom - ActualHeight - 190);
            Activate(); Focus();
        };
        Closed += (sd, ev) =>
        {
            reloj.Stop();
            // Si sales a media carrera, ese intento también cuenta (puntos, récord y efecto en energía y ánimo).
            if (enJuego) { mejorSesion = Math.Max(mejorSesion, puntos); totalSesion += puntos; if (puntos > Ajustes.Record) { Ajustes.Record = puntos; Ajustes.Guardar(); } enJuego = false; }
            m.TrasCarrera(carreras, mejorSesion, totalSesion);
        };
        reloj.Tick += (sd, ev) => Paso();
        Esperar();
        Dibujar();
    }

    public void Iniciar() { reloj.Start(); }

    // ---------------------------------------------------------------- piezas de dibujo
    FrameworkElement Cuadro(double w, double h, string col) { return new Border { Width = w * s, Height = h * s, Background = new SolidColorBrush(Arte.Hex(col)) }; }
    void Poner(FrameworkElement e, double gx, double gy) { Canvas.SetLeft(e, gx * s); Canvas.SetTop(e, gy * s); juego.Children.Add(e); }
    FrameworkElement Nube()
    {
        var c = new Canvas();
        Action<double, double, double, double> r = (x, yy, w, h) => { var b = Cuadro(w, h, "F4F8FF"); Canvas.SetLeft(b, x * s); Canvas.SetTop(b, yy * s); c.Children.Add(b); };
        r(4, 0, 10, 3); r(0, 3, 22, 4); r(12, 1, 8, 2);
        c.Opacity = 0.85;
        return c;
    }
    UIElement Colina(double x0, double x1, double alto, string col)
    {
        var pg = new System.Windows.Shapes.Polygon { Fill = new SolidColorBrush(Arte.Hex(col)) };
        double mitad = (x0 + x1) / 2;
        pg.Points.Add(new Point(x0 * s, Piso * s)); pg.Points.Add(new Point((x0 + (mitad - x0) * 0.4) * s, (Piso - alto * 0.7) * s));
        pg.Points.Add(new Point(mitad * s, (Piso - alto) * s)); pg.Points.Add(new Point((mitad + (x1 - mitad) * 0.6) * s, (Piso - alto * 0.6) * s));
        pg.Points.Add(new Point(x1 * s, Piso * s));
        RenderOptions.SetEdgeMode(pg, EdgeMode.Aliased);
        return pg;
    }

    // Cuadro del corredor: 0 quieto, 1-4 correr, 5 sube, 6 baja, 7 agachado, 8 tropieza.
    BitmapSource Cuadro(int que)
    {
        if (hojaCorrer && que > 0) { int c = que <= 4 ? que - 1 : que - 1; return Arte.Recorte(id + "_correr", c * 32, 0, 32, 32, 0); }
        if (que == 0) return Arte.Cuadro(id, 0, 0);
        if (que <= 4) return Arte.Cuadro(id, 2 + (que - 1) % 2, 0);
        if (que == 5 || que == 6) return hojaAcciones ? Arte.Recorte(id + "_acciones", 3 * 32, 0, 32, 32, 0) : Arte.Cuadro(id, 5, 0);
        if (que == 7) return hojaAcciones ? Arte.Recorte(id + "_acciones", 2 * 32, 0, 32, 32, 0) : Arte.Cuadro(id, 4, 0);
        return Arte.Cuadro(id, 6, 0);
    }

    // Rectángulo de los píxeles no transparentes (para choques justos).
    static readonly Dictionary<BitmapSource, Int32Rect> contornos = new Dictionary<BitmapSource, Int32Rect>();
    public static void OlvidarContornos() { contornos.Clear(); }
    public static Int32Rect Contorno(BitmapSource b)
    {
        Int32Rect r;
        if (contornos.TryGetValue(b, out r)) return r;
        int w = b.PixelWidth, h = b.PixelHeight; var px = new int[w * h];
        b.CopyPixels(px, w * 4, 0);
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            if (((px[j * w + i] >> 24) & 0xFF) > 0) { x0 = Math.Min(x0, i); y0 = Math.Min(y0, j); x1 = Math.Max(x1, i); y1 = Math.Max(y1, j); }
        // En píxeles del sprite (un cuadro suave mide 4 veces más en píxeles).
        int f = Math.Max(1, (int)Math.Round(w / Math.Max(1.0, b.Width)));
        r = x1 < 0 ? new Int32Rect(0, 0, w / f, h / f) : new Int32Rect(x0 / f, y0 / f, x1 / f - x0 / f + 1, y1 / f - y0 / f + 1);
        contornos[b] = r;
        return r;
    }

    // ---------------------------------------------------------------- juego
    void Esperar()
    {
        enJuego = false; perdio = false;
        aviso.Text = "ESPACIO o CLIC para correr";
    }

    void Saltar()
    {
        // Tras perder espera un momento, para que no reinicie sin querer al ir saltando.
        if (!enJuego) { if (!perdio || t >= tPerdio + 12) Empezar(); return; }
        pedidoHasta = t + 4;     // si lo pides un poquito antes de caer, igual salta
    }

    void Empezar()
    {
        foreach (var o in obs) juego.Children.Remove(o.I);
        obs.Clear();
        y = Piso; vy = 0; dist = 0; puntos = 0; proximo = 120; vel = 4;
        enJuego = true; perdio = false; aviso.Text = "";
        ((FrameworkElement)aviso.Parent).Visibility = Visibility.Collapsed;
        carreras++;
    }
    int tPerdio;

    void Perder()
    {
        enJuego = false; perdio = true; tPerdio = t; Muertes++;
        mejorSesion = Math.Max(mejorSesion, puntos); totalSesion += puntos;
        bool record = puntos > Ajustes.Record;
        if (record) { Ajustes.Record = puntos; Ajustes.Guardar(); txtRecord.Text = "REC " + puntos.ToString("00000"); }
        aviso.Text = (record ? "¡RÉCORD! " : "¡Ay! ") + puntos + " puntos\nESPACIO para otra · ESC para salir";
        ((FrameworkElement)aviso.Parent).Visibility = Visibility.Visible;
    }

    void Nuevo()
    {
        int tipo;
        if (puntos > 300 && rnd.Next(100) < 28) tipo = 6;
        else { int[] suelo = { 0, 0, 1, 2, 3, 4, 5 }; tipo = suelo[rnd.Next(suelo.Length)]; }
        var b = Arte.Recorte("carrera", (tipo % 4) * 32, (tipo / 4) * 32, 32, 32, 0);
        var c = Contorno(b);
        double gy;
        if (tipo == 6)
        {
            // Pájaro: bajito (se brinca), a media altura (agáchate) o alto (pasa por debajo).
            var agachada = Contorno(Cuadro(7));
            int alt = rnd.Next(3);
            double fondo = alt == 0 ? Piso - 3 : alt == 1 ? Piso - (32 - agachada.Y) - 3 : Piso - 46;
            gy = fondo - (c.Y + c.Height);
        }
        else gy = Piso - (c.Y + c.Height);
        var im = Arte.Imagen(b, U); im.IsHitTestVisible = false;
        juego.Children.Insert(juego.Children.IndexOf(yo), im);
        obs.Add(new Obs { I = im, X = AnchoJ + 4, Y = gy, Tipo = tipo, C = c });
    }

    public void Paso()
    {
        t++;
        if (t % 60 == 0) Win.RecogerBasura();   // cada ~2 s
        if (enJuego)
        {
            vel = Math.Min(9.5, 4 + dist / 2600.0);
            dist += vel; puntos = (int)(dist / 10);
            if (Auto) Piloto();
            if (pedidoHasta >= t && y >= Piso) { vy = -8.4; pedidoHasta = -1; }
            vy += (agachado && y < Piso) ? 1.6 : 0.56;
            y = Math.Min(Piso, y + vy);
            if (y >= Piso) vy = 0;
            for (int i = obs.Count - 1; i >= 0; i--)
            {
                var o = obs[i];
                o.X -= o.Tipo == 6 ? vel * 1.12 : vel;
                if (o.Tipo == 6) { var b = Arte.Recorte("carrera", ((6 + (t / 5) % 2) % 4) * 32, 32, 32, 32, 0); if (!ReferenceEquals(o.I.Source, b)) o.I.Source = b; }
                if (o.X < -40) { juego.Children.Remove(o.I); obs.RemoveAt(i); }
            }
            proximo -= vel;
            if (proximo <= 0) { Nuevo(); proximo = vel * 34 + rnd.Next(10, 150); }
            if (Choca()) Perder();
        }
        Dibujar();
    }

    bool Choca()
    {
        var c = Contorno((BitmapSource)yo.Source);
        double ax = PX + c.X + 4, ay = y - 32 + c.Y + 4, aw = c.Width - 8, ah = c.Height - 6;
        foreach (var o in obs)
        {
            double bx = o.X + o.C.X + 3, by = o.Y + o.C.Y + 3, bw = o.C.Width - 6, bh = o.C.Height - 5;
            if (ax < bx + bw && bx < ax + aw && ay < by + bh && by < ay + ah) return true;
        }
        return false;
    }

    // Jugador automático (solo para la prueba): salta y se agacha a tiempo.
    void Piloto()
    {
        agachado = false;
        foreach (var o in obs)
        {
            double frente = o.X + o.C.X - (PX + 26);
            if (frente < -o.C.Width) continue;
            double fondo = o.Y + o.C.Y + o.C.Height;
            if (o.Tipo == 6 && fondo < Piso - 30) break;            // alto: pasa por debajo
            if (o.Tipo == 6 && fondo < Piso - 8) { if (frente < 30) agachado = true; break; }
            if (frente < vel * 6 + 2 && y >= Piso) pedidoHasta = t + 1;
            break;
        }
    }

    void Dibujar()
    {
        int que = !enJuego ? (perdio ? 8 : 0) : y < Piso ? (vy < 0 ? 5 : 6) : agachado ? 7 : 1 + (t / 3) % 4;
        var b = Cuadro(que);
        if (!ReferenceEquals(yo.Source, b)) yo.Source = b;
        Canvas.SetLeft(yo, PX * s); Canvas.SetTop(yo, (y - 32) * s);
        foreach (var o in obs) { Canvas.SetLeft(o.I, Math.Round(o.X) * s); Canvas.SetTop(o.I, o.Y * s); }
        if (enJuego)
        {
            for (int i = 0; i < piedritas.Count; i++)
            {
                double px = Canvas.GetLeft(piedritas[i]) / s - vel;
                if (px < -4) px += AnchoJ + 8;
                Canvas.SetLeft(piedritas[i], Math.Round(px) * s);
            }
            foreach (var n in nubes)
            {
                double nx = Canvas.GetLeft(n) / s - vel * 0.15;
                if (nx < -26) nx += AnchoJ + 30;
                Canvas.SetLeft(n, nx * s);
            }
            Canvas.SetLeft(colinas, -Math.Round((dist * 0.35) % AnchoJ) * s);
        }
        txtPuntos.Text = puntos.ToString("00000");
    }
}

// ======================================================================= MINIJUEGOS: ARTE DE RESPALDO
// Si Codex todavía no hizo resortera.png y vuelo.png, el juego dibuja las suyas con el mismo acomodo
// (128x64 píxeles, 4x2 celdas de 32x32; ver prompts_codex.md, hojas 39 y 40). En cuanto existan las de Codex, se usan esas.
//   resortera: 0 resortera, 1 diana, 2 diana caída, 3 polvo | 4 madera, 5 piedra, 6 cristal (texturas que llenan la celda), 7 grietas
//   vuelo:     0-3 texturas de columna (brasa, marea, bosque, tormenta) | 4-7 la tapa de cada columna, pegada arriba de la celda
static class ArteJuegos
{
    const int K = unchecked((int)0xFF1B1426);
    static int C(string hex) { return unchecked((int)(0xFF000000 | Convert.ToUInt32(hex, 16))); }
    static int Alfa(int c, int a) { return (c & 0xFFFFFF) | (a << 24); }

    class Lienzo
    {
        public readonly int W, H; public readonly int[] P;
        public Lienzo(int w, int h) { W = w; H = h; P = new int[w * h]; }
        public void Px(int x, int y, int c) { if (x >= 0 && y >= 0 && x < W && y < H) P[y * W + x] = c; }
        public void Rect(int x, int y, int w, int h, int c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Px(i, j, c); }
        public void Elipse(double cx, double cy, double rx, double ry, int c)
        {
            for (int j = (int)(cy - ry - 1); j <= cy + ry + 1; j++)
                for (int i = (int)(cx - rx - 1); i <= cx + rx + 1; i++)
                {
                    double dx = (i + 0.5 - cx) / rx, dy = (j + 0.5 - cy) / ry;
                    if (dx * dx + dy * dy <= 1) Px(i, j, c);
                }
        }
        // Pinta dentro de una celda de 32x32 repitiendo hacia arriba y abajo (para texturas que se repiten).
        public void Celda(int cx, int cy, int x, int y, int c) { Px(cx + ((x % 32) + 32) % 32, cy + ((y % 32) + 32) % 32, c); }
        // Contorno oscuro de 1 px alrededor de lo que se dibujó en esa zona.
        public void Contorno(int x0, int y0, int w, int h)
        {
            var copia = (int[])P.Clone();
            for (int j = y0; j < y0 + h; j++)
                for (int i = x0; i < x0 + w; i++)
                {
                    if (((copia[j * W + i] >> 24) & 0xFF) != 0) continue;
                    bool vecino = false;
                    for (int d = 0; d < 4 && !vecino; d++)
                    {
                        int xx = i + (d == 0 ? 1 : d == 1 ? -1 : 0), yy = j + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (xx < x0 || yy < y0 || xx >= x0 + w || yy >= y0 + h) continue;
                        if (((copia[yy * W + xx] >> 24) & 0xFF) != 0) vecino = true;
                    }
                    if (vecino) P[j * W + i] = K;
                }
        }
        public BitmapSource Bmp() { return BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, P, W * 4); }
    }

    public static BitmapSource Resortera()
    {
        var l = new Lienzo(128, 64);
        var r = new Random(7);
        int ma = C("A86A34"), mo = C("6E4220"), mc = C("D49A5C");
        // 0: resortera de madera en Y (sin ligas: las pone el juego).
        l.Rect(14, 17, 4, 13, ma); l.Rect(17, 17, 1, 13, mo); l.Rect(14, 17, 1, 13, mc);
        l.Rect(9, 13, 14, 5, ma); l.Rect(9, 17, 14, 1, mo); l.Rect(9, 13, 14, 1, mc);
        l.Rect(8, 3, 4, 11, ma); l.Rect(11, 3, 1, 11, mo); l.Rect(8, 3, 1, 11, mc);
        l.Rect(20, 3, 4, 11, ma); l.Rect(23, 3, 1, 11, mo); l.Rect(20, 3, 1, 11, mc);
        l.Rect(8, 6, 4, 2, C("4A2A14")); l.Rect(20, 6, 4, 2, C("4A2A14"));
        l.Rect(12, 29, 8, 2, mo);
        l.Contorno(0, 0, 32, 32);
        // 1: diana en su caballete.
        int blanco = C("F4F0E6"), rojo = C("D83A3A"), oro = C("FFD23F");
        l.Rect(40, 17, 3, 14, ma); l.Rect(53, 17, 3, 14, ma); l.Rect(47, 20, 2, 11, mo);
        double[] radios = { 11, 9.5, 7.5, 5.5, 3.5, 2 };
        int[] colores = { blanco, rojo, blanco, rojo, blanco, oro };
        for (int i = 0; i < radios.Length; i++) l.Elipse(48, 12, radios[i], radios[i], colores[i]);
        l.Contorno(32, 0, 32, 32);
        // 2: la diana tirada y rota.
        l.Rect(66, 29, 6, 2, ma); l.Rect(88, 28, 5, 2, ma); l.Rect(84, 30, 4, 1, mo);
        for (int i = 0; i < radios.Length; i++) l.Elipse(80, 27, radios[i] + 1, (radios[i] + 1) / 3.0, colores[i]);
        l.Px(78, 24, K); l.Px(79, 25, K); l.Px(79, 26, K); l.Px(80, 27, K); l.Px(81, 28, K);
        l.Contorno(64, 0, 32, 32);
        // 3: polvo y astillas.
        int polvo = C("E8E6F0"), sombra = C("B8B4C8");
        l.Elipse(108, 18, 6, 5, sombra); l.Elipse(116, 15, 6, 6, sombra); l.Elipse(113, 21, 5, 4, sombra);
        l.Elipse(107, 17, 5, 4, polvo); l.Elipse(115, 14, 5, 5, polvo); l.Elipse(112, 20, 4, 3, polvo);
        for (int i = 0; i < 7; i++) { int x = 100 + r.Next(26), y = 4 + r.Next(24); l.Rect(x, y, 2, 1, ma); }
        l.Contorno(96, 0, 32, 32);
        // 4: madera (tablas con vetas y un nudo).
        for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++) l.Px(i, 32 + j, j % 8 == 7 ? C("7A4A22") : j % 8 == 0 ? C("DDA265") : C("C98A4B"));
        for (int k = 0; k < 26; k++) { int j = r.Next(32); if (j % 8 == 7 || j % 8 == 0) continue; int i0 = r.Next(32), n = 3 + r.Next(6); for (int i = i0; i < i0 + n; i++) l.Px(i % 32, 32 + j, C("A86A34")); }
        l.Elipse(20, 43, 2, 1.3, C("7A4A22"));
        // 5: piedra (ladrillos).
        for (int j = 0; j < 32; j++)
            for (int i = 0; i < 32; i++)
            {
                int fila = j / 8, desfase = fila % 2 == 0 ? 0 : 8;
                int c = C("9AA3B5");
                if (j % 8 == 7 || (i + desfase) % 16 == 15) c = C("6C7487");
                else if (j % 8 == 0 || (i + desfase) % 16 == 0) c = C("C9D0DC");
                l.Px(32 + i, 32 + j, c);
            }
        for (int k = 0; k < 18; k++) l.Px(32 + r.Next(32), 32 + r.Next(32), C("838CA0"));
        // 6: cristal (hielo con brillos en diagonal).
        for (int j = 0; j < 32; j++)
            for (int i = 0; i < 32; i++)
            {
                int c = C("8FE3F5");
                if ((i + j) % 11 == 0) c = C("DFF8FF");
                else if ((i + j) % 11 == 1) c = C("BDEFFB");
                else if ((i - j + 64) % 13 == 0) c = C("5FC3E5");
                l.Px(64 + i, 32 + j, c);
            }
        // 7: grietas sobre transparente.
        int g = C("3A2A3A");
        for (int k = 0; k < 4; k++)
        {
            int x = 98 + r.Next(28), y = 34 + r.Next(10);
            for (int paso = 0; paso < 14; paso++) { l.Px(x, y, g); y += 1; x += r.Next(3) - 1; if (y > 62 || x < 96 || x > 127) break; }
        }
        return l.Bmp();
    }

    public static BitmapSource Vuelo()
    {
        var l = new Lienzo(128, 64);
        var r = new Random(11);
        // Texturas (se repiten de arriba a abajo).
        string[] base0 = { "3A2A2E", "3F7F8F", "7A7566", "3A2F6B" }, base1 = { "2A1E22", "2F6270", "5F5A4D", "4B3F8A" };
        for (int t = 0; t < 4; t++)
        {
            int cx = t * 32;
            for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++) l.Px(cx + i, j, C(base0[t]));
            for (int k = 0; k < 7; k++) { int x = r.Next(32), y = r.Next(32); for (int a = 0; a < 5; a++) for (int b = 0; b < 3; b++) l.Celda(cx, 0, x + a, y + b + (a % 2), C(base1[t])); }
            if (t == 0)
                for (int v = 0; v < 3; v++) { int x = 4 + r.Next(24); for (int y = 0; y < 32; y++) { l.Celda(cx, 0, x, y, C("FF7A2F")); if (y % 3 == 0) l.Celda(cx, 0, x + 1, y, C("FFD23F")); if (r.Next(4) == 0) x += r.Next(3) - 1; x = Math.Max(1, Math.Min(30, x)); } }
            if (t == 1)
                for (int k = 0; k < 6; k++) { int x = r.Next(30), y = r.Next(30); l.Celda(cx, 0, x, y, C("FF8FA3")); l.Celda(cx, 0, x + 1, y, C("FF8FA3")); l.Celda(cx, 0, x, y + 1, C("E8F0F0")); }
            if (t == 2)
            {
                for (int k = 0; k < 5; k++) { int x = r.Next(28), y = r.Next(28); for (int a = 0; a < 4; a++) for (int b = 0; b < 2; b++) l.Celda(cx, 0, x + a, y + b, C("4FA04A")); }
                for (int v = 0; v < 2; v++) { int x = 3 + r.Next(26); for (int y = 0; y < 32; y++) { l.Celda(cx, 0, x + (y / 4) % 2, y, C("2E7D32")); } }
            }
            if (t == 3)
                for (int k = 0; k < 4; k++) { int x = r.Next(32), y = r.Next(32); for (int a = 0; a < 6; a++) l.Celda(cx, 0, x + a, y + a, C("8F7BFF")); l.Celda(cx, 0, x + 2, y + 1, C("BFE6FF")); }
        }
        // Tapas: anchas y pegadas arriba de su celda (el juego las voltea para la columna de arriba).
        string[] tapa0 = { "2A1E22", "2F6270", "6A6556", "4B3F8A" }, tapa1 = { "FF7A2F", "FF8FA3", "4FA04A", "8F7BFF" };
        for (int t = 0; t < 4; t++)
        {
            int cx = t * 32;
            l.Rect(cx + 1, 33, 30, 8, C(tapa0[t]));
            l.Rect(cx + 2, 34, 28, 1, C(base0[t]));
            for (int i = 2; i < 30; i += 3) l.Px(cx + i, 39, C(tapa1[t]));
            l.Rect(cx + 1, 40, 30, 1, C(tapa1[t]));
            l.Contorno(cx, 32, 32, 32);
        }
        return l.Bmp();
    }

    // Piezas nuevas de la resortera (resortera2.png). Fila de arriba: barril, roca, globo y globo reventado, dibujados
    // en 16x16 con cada píxel al doble (se muestran a 16 px del mundo). Fila de abajo, en 32x32: explosión y humo.
    public static BitmapSource Resortera2()
    {
        var l = new Lienzo(128, 64);
        int ma = C("A86A34"), mo = C("6E4220"), mc = C("D49A5C"), fierro = C("5A5F72"), brillo = C("9AA0B5");
        // 0: barril de pólvora con aros de fierro, banda roja y una chispa pintada.
        var b = new Lienzo(16, 16);
        for (int j = 1; j < 15; j++) { int m = (j == 1 || j == 14) ? 3 : (j == 2 || j == 13) ? 2 : 1; b.Rect(2 + m, j, 12 - 2 * m, 1, ma); b.Px(2 + m, j, mc); b.Px(13 - m, j, mo); }
        b.Rect(3, 3, 10, 1, fierro); b.Rect(3, 12, 10, 1, fierro); b.Px(4, 3, brillo); b.Px(4, 12, brillo);
        b.Rect(3, 7, 10, 2, C("D83A3A")); b.Rect(4, 7, 2, 1, C("FF7A6A"));
        b.Px(8, 5, C("FFD23F")); b.Px(7, 6, C("FFD23F")); b.Px(8, 9, C("FFD23F")); b.Px(9, 10, C("FFD23F"));
        b.Contorno(0, 0, 16, 16);
        Doble(l, b, 0, 0);
        // 1: roca redonda con musgo.
        var r = new Lienzo(16, 16);
        r.Elipse(8, 8.5, 6.8, 6.3, C("8C8C9C"));
        r.Elipse(6.5, 7, 4, 3.5, C("A8A8B8")); r.Elipse(6, 6, 1.6, 1.3, C("C8C8D6"));
        for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) { double dx = i + 0.5 - 8, dy = j + 0.5 - 8.5; if (dx * dx / 46.0 + dy * dy / 40.0 <= 1 && dx + dy > 5) r.Px(i, j, C("6A6A7A")); }
        r.Px(5, 3, C("5CBF4A")); r.Px(6, 3, C("5CBF4A")); r.Px(7, 2, C("4FA04A")); r.Px(9, 3, C("4FA04A")); r.Px(10, 4, C("5CBF4A"));
        r.Px(10, 10, C("6A6A7A")); r.Px(11, 9, C("6A6A7A"));
        r.Contorno(0, 0, 16, 16);
        Doble(l, r, 32, 0);
        // 2: globo rojo con su hilo (llega a la orilla de abajo: ahí se amarra la diana).
        var g = new Lienzo(16, 16);
        g.Elipse(8, 5.5, 4.6, 5.2, C("E8434F")); g.Elipse(6.5, 4, 1.4, 1.8, C("FF9AA0")); g.Px(6, 3, C("FFFFFF"));
        g.Rect(7, 11, 2, 1, C("B82A36"));
        g.Contorno(0, 0, 16, 13);
        int hilo = C("D8D0E0"); g.Px(8, 12, hilo); g.Px(7, 13, hilo); g.Px(8, 14, hilo); g.Px(8, 15, hilo);
        Doble(l, g, 64, 0);
        // 3: el globo reventado (tiritas).
        var gr = new Lienzo(16, 16);
        gr.Rect(3, 6, 3, 1, C("E8434F")); gr.Rect(10, 5, 2, 2, C("E8434F")); gr.Rect(6, 10, 2, 1, C("B82A36")); gr.Rect(11, 11, 2, 1, C("E8434F")); gr.Px(7, 3, C("FF9AA0"));
        gr.Contorno(0, 0, 16, 16);
        Doble(l, gr, 96, 0);
        // 4: explosión (estrella de fuego).
        for (int k = 0; k < 12; k++)
        {
            double a = k * Math.PI / 6 + 0.2, largo = k % 2 == 0 ? 14 : 10;
            for (double t = 4; t < largo; t += 0.5) l.Elipse(16 + Math.Cos(a) * t, 48 + Math.Sin(a) * t, 1.6, 1.6, C(t > largo - 3 ? "D83A3A" : "FF7A2F"));
        }
        l.Elipse(16, 48, 8, 8, C("FF7A2F")); l.Elipse(16, 48, 5.5, 5.5, C("FFD23F")); l.Elipse(15, 47, 2.5, 2.5, C("FFF6C8"));
        l.Contorno(0, 32, 32, 32);
        // 5: humo.
        l.Elipse(44, 50, 7, 6, C("7A7488")); l.Elipse(53, 45, 7, 7, C("8A8498")); l.Elipse(50, 53, 6, 5, C("6A6478"));
        l.Elipse(43, 49, 5, 4, C("A8A4B8")); l.Elipse(52, 44, 5, 5, C("B8B4C8"));
        l.Contorno(32, 32, 32, 32);
        return l.Bmp();
    }

    // Copia un dibujo de 16x16 a una celda de 32x32 con cada píxel al doble.
    static void Doble(Lienzo destino, Lienzo src, int cx, int cy)
    {
        for (int j = 0; j < src.H; j++) for (int i = 0; i < src.W; i++) { int c = src.P[j * src.W + i]; if (((c >> 24) & 0xFF) != 0) destino.Rect(cx + i * 2, cy + j * 2, 2, 2, c); }
    }

    // Piezas de resortera2.png: 0 barril, 1 roca, 2 globo, 3 globo reventado, 4 explosión, 5 humo.
    public static BitmapSource Extra(int i) { return Arte.Recorte("resortera2", (i % 4) * 32, (i / 4) * 32, 32, 32, 0); }

    // Colores para las astillas de cada material (sacados de su textura, así siguen al arte de Codex).
    static readonly Dictionary<int, Brush[]> astillas = new Dictionary<int, Brush[]>();
    public static Brush[] Astillas(int mat)
    {
        Brush[] r;
        if (astillas.TryGetValue(mat, out r)) return r;
        if (mat == 3) r = new Brush[] { Pincel(C("D83A3A")), Pincel(C("F4F0E6")), Pincel(C("FFD23F")) };
        else if (mat == 4) r = new Brush[] { Pincel(C("FFD23F")), Pincel(C("FF7A2F")), Pincel(C("D83A3A")), Pincel(C("5A5060")) };
        else if (mat == 5) r = new Brush[] { Pincel(C("8C8C9C")), Pincel(C("6A6A7A")) };
        else if (mat < 0) r = new Brush[] { Pincel(C("D8D4E4")), Pincel(C("A8A4B8")) };   // polvo
        else
        {
            var px = Arte.Pixeles("resortera", mat * 32, 32, 32, 32);
            var lista = new List<Brush>();
            foreach (var pt in new[] { 6 * 32 + 6, 14 * 32 + 20, 24 * 32 + 11, 10 * 32 + 27 })
            {
                int c = px[pt];
                if (((c >> 24) & 0xFF) < 128) continue;
                lista.Add(Pincel(c | unchecked((int)0xFF000000)));
            }
            if (lista.Count == 0) lista.Add(Pincel(C("8A8A8A")));
            r = lista.ToArray();
        }
        astillas[mat] = r;
        return r;
    }
    static Brush Pincel(int c) { var b = new SolidColorBrush(Color.FromArgb(255, (byte)(c >> 16), (byte)(c >> 8), (byte)c)); b.Freeze(); return b; }

    // Nube de tormenta del vuelo (32x14): oscura, con orilla clara abajo.
    static BitmapSource nube;
    public static BitmapSource Nube()
    {
        if (nube != null) return nube;
        var l = new Lienzo(32, 14);
        l.Elipse(9, 8, 8, 5, C("3A3A5A")); l.Elipse(18, 6, 9, 6, C("3A3A5A")); l.Elipse(25, 8.5, 6.5, 4.5, C("3A3A5A"));
        l.Elipse(16, 5, 6, 3.5, C("4E4E72")); l.Elipse(8, 7, 4, 2.5, C("4E4E72"));
        for (int i = 3; i < 30; i++) for (int j = 9; j < 13; j++) if (((l.P[j * 32 + i] >> 24) & 0xFF) != 0 && ((l.P[Math.Min(13, j + 1) * 32 + i] >> 24) & 0xFF) == 0) l.Px(i, j, C("6A6A9A"));
        l.Contorno(0, 0, 32, 14);
        nube = Arte.DeCrudo(l.P, 32, 14);
        return nube;
    }

    // Puntas de la resortera (donde se amarran las ligas), en píxeles de su celda.
    static Point[] puntas;
    public static Point[] Puntas()
    {
        if (puntas != null) return puntas;
        var px = Arte.Pixeles("resortera", 0, 0, 32, 32);
        var res = new[] { new Point(10, 5), new Point(22, 5) };
        for (int lado = 0; lado < 2; lado++)
            for (int j = 0; j < 20; j++)
            {
                double suma = 0; int n = 0;
                for (int i = lado * 16; i < lado * 16 + 16; i++) if (((px[j * 32 + i] >> 24) & 0xFF) > 128) { suma += i; n++; }
                if (n > 0) { res[lado] = new Point(suma / n + 0.5, j + 2); break; }
            }
        puntas = res;
        return res;
    }

    // Un bloque de w x h píxeles: la textura de su material, contorno, brillo arriba y a la izquierda y, si está dañado, grietas.
    static readonly Dictionary<string, BitmapSource> bloques = new Dictionary<string, BitmapSource>();
    public static void Olvidar() { bloques.Clear(); puntas = null; astillas.Clear(); nube = null; }
    public static BitmapSource Bloque(int material, int w, int h, bool danado)
    {
        string clave = material + "|" + w + "|" + h + "|" + danado + "|" + Arte.Suave;
        BitmapSource b;
        if (bloques.TryGetValue(clave, out b)) return b;
        var tex = Arte.Pixeles("resortera", material * 32, 32, 32, 32);
        var grieta = danado ? Arte.Pixeles("resortera", 96, 32, 32, 32) : null;
        var px = new int[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int p = tex[(j % 32) * 32 + (i % 32)];
                if (((p >> 24) & 0xFF) < 128) p = C("8A8A8A");
                if (grieta != null) { int g = grieta[(j % 32) * 32 + (i % 32)]; if (((g >> 24) & 0xFF) > 128) p = g; }
                int rr = (p >> 16) & 0xFF, gg = (p >> 8) & 0xFF, bb = p & 0xFF;
                if (i == 0 || j == 0 || i == w - 1 || j == h - 1) { px[j * w + i] = K; continue; }
                if (i == 1 || j == 1) { rr = Math.Min(255, rr + 40); gg = Math.Min(255, gg + 40); bb = Math.Min(255, bb + 40); }
                else if (i == w - 2 || j == h - 2) { rr = rr * 3 / 4; gg = gg * 3 / 4; bb = bb * 3 / 4; }
                px[j * w + i] = (material == 2 ? (0xE6 << 24) : unchecked((int)0xFF000000)) | (rr << 16) | (gg << 8) | bb;
            }
        b = Arte.DeCrudo(px, w, h);
        bloques[clave] = b;
        return b;
    }

    // Lo que no es bloque: 0 resortera, 1 diana, 2 diana caída, 3 polvo.
    public static BitmapSource Pieza(int i) { return Arte.Recorte("resortera", i * 32, 0, 32, 32, 0); }
}

// ======================================================================= RESORTERA: EL MUNDO (sin ventanas)
// Física sencilla de cajas: todo se mide en píxeles del sprite, x crece hacia el castillo, y crece hacia abajo
// y el suelo está en y = 0. Los bloques no giran libres: al salir volando dan cuartos de vuelta y aterrizan acostados.
// Así es estable (un castillo armado no se cae solo) y se puede probar sin ventanas (--prueba-resortera).
class PiezaR
{
    // Mat: 0 madera, 1 piedra, 2 cristal, 3 diana, 4 barril (explota), 5 roca (rueda).
    // Forma: 0 cuadro, 1 tabla, 2 poste, 3 diana, 4 barril, 5 roca.
    public int Mat, Forma, Giro;
    public double X, Y, Vx, Vy, W0, H0;        // centro, velocidad y medidas sin girar
    public double XInicial, YInicial;
    public bool Suelta, Gira, Rota, Caida, Contada, Fuera;
    public bool Vuela; public double Amp; public int Periodo;   // diana con globo: sube y baja en el aire
    public double Rodado;                      // lo que ha rodado la roca (gira su dibujo)
    public int Danio, Quieta, TicsSuelta;
    public double W { get { return Giro % 2 == 0 ? W0 : H0; } }
    public double H { get { return Giro % 2 == 0 ? H0 : W0; } }
    public double L { get { return X - W / 2; } }
    public double R { get { return X + W / 2; } }
    public double T { get { return Y - H / 2; } }
    public double B { get { return Y + H / 2; } }
    public bool Diana { get { return Mat == 3; } }
    public bool Roca { get { return Mat == 5; } }
    public bool Activa { get { return !Rota && !Fuera && !(Diana && Caida); } }   // choca con lo demás
    public double Masa { get { return W0 * H0 / 128.0 * (Mat == 1 ? 2.6 : Mat == 2 ? 0.7 : Mat == 3 ? 0.4 : Mat == 4 ? 0.8 : Mat == 5 ? 3.0 : 1.0); } }
    public PiezaR Copia() { return (PiezaR)MemberwiseClone(); }
}

// Algo que pasó en el mundo y se tiene que ver (astillas, puntos, temblor). La Resortera los recoge en cada tic.
class EvR { public int Tipo, Mat, Puntos; public double X, Y; }

class MundoR
{
    public const double G = 0.35, Radio = 28, LadoM = 20, MasaM = 1.5;
    public readonly double Ancho, Alto;          // espacio disponible
    public double HondaX, HondaY = -26;          // donde descansa la mascota en la resortera
    public readonly List<PiezaR> Piezas = new List<PiezaR>();
    public double MX, MY, MVx, MVy;              // la mascota (centro de su caja de 20x20)
    public bool Volando;
    public int Puntos, Tics, Calma, TicsVuelo, quietaM, Explosiones;
    // Lo que pasó y se tiene que ver. Las copias del apuntado automático no lo anotan (Silencio).
    public const int ERompe = 0, EDiana = 1, EPuntos = 2, EExplota = 3, EGolpe = 4, EGlobo = 5, EPolvo = 6;
    public const double RadioExplosion = 44;
    public readonly List<EvR> Eventos = new List<EvR>();
    public bool Silencio;

    public MundoR(double ancho, double alto) { Ancho = ancho; Alto = alto; HondaX = Math.Max(36, ancho * 0.12); MX = HondaX; MY = HondaY; }

    void Evento(int tipo, double x, double y, int mat, int puntos)
    {
        if (tipo == EExplota) Explosiones++;
        if (Silencio) return;
        if (Eventos.Count >= 80) Eventos.RemoveAt(0);
        Eventos.Add(new EvR { Tipo = tipo, X = x, Y = y, Mat = mat, Puntos = puntos });
    }

    // Velocidad de un jalón completo: a 45° llega a ~85 % del espacio hacia el castillo.
    public double VMax { get { return Math.Sqrt(Math.Max(200, Ancho - HondaX) * 0.95 * G); } }
    public int DianasEnPie { get { int n = 0; foreach (var p in Piezas) if (p.Diana && !p.Caida && !p.Fuera) n++; return n; } }
    public bool Quieto { get { return !Volando && Calma >= 12; } }

    public MundoR Copia()
    {
        var w = new MundoR(Ancho, Alto) { HondaX = HondaX, HondaY = HondaY, MX = MX, MY = MY, MVx = MVx, MVy = MVy, Volando = Volando, Puntos = Puntos, Tics = Tics, Calma = Calma, TicsVuelo = TicsVuelo, Silencio = true };
        foreach (var p in Piezas) w.Piezas.Add(p.Copia());
        return w;
    }

    // El jalón (jx, jy) es hacia dónde llevaste a la mascota desde su lugar; sale disparada al revés.
    public void Disparar(double jx, double jy)
    {
        double largo = Math.Sqrt(jx * jx + jy * jy);
        if (largo > Radio) { jx *= Radio / largo; jy *= Radio / largo; }
        MX = HondaX + jx; MY = HondaY + jy;
        MVx = -jx / Radio * VMax; MVy = -jy / Radio * VMax;
        Volando = true; TicsVuelo = 0; quietaM = 0; Calma = 0;
        foreach (var p in Piezas) p.TicsSuelta = 0;
    }

    // ---------------------------------------------------------------- niveles
    // Cada pieza: material (M madera, P piedra, C cristal) + forma (c cuadro 2x2, t tabla 4x1, p poste 1x4) + x,y;
    // D x,y = diana (3 de ancho y 3.5 de alto, como su dibujo); G x,y = diana con globo (sube y baja 2 unidades);
    // B x,y = barril que explota (2x2); R x,y = roca redonda que rueda (2x2).
    // Unidades de 8 px; y = altura de su base sobre el suelo.
    // Las piezas nuevas salen pronto: barril en el 3, roca en el 5 y globo en el 7.
    static readonly string[] Niveles =
    {
        "Mp0,0 Mp3,0 Mt0,4 D0,5",
        "Mc0,0 Mc0,2 D0,4 Mc5,0 D5,2",
        "Pc0,0 Pc0,2 D0,4 B3,0 Pc5,0 Pc5,2 D5,4",
        "Cp0,0 Cp3,0 Ct0,4 Cp0,5 Cp3,5 Ct0,9 D0,10",
        "Mp0,0 Mp3,0 Mt0,4 R1,5 D6,0 D10,0",
        "Mp0,0 Mp3,0 Mp4,0 Mp7,0 Mt0,4 Mt4,4 D0,5 D5,5",
        "Mp0,0 Mp3,0 Mt0,4 D0,5 G6,9",
        "Mc0,0 Mc2,0 Mc4,0 Mc1,2 Mc3,2 Mc2,4 D1,6",
        "Pc0,0 Pc2,0 Pt0,2 Mp0,3 Mp3,3 Mt0,7 D0,8 D7,0",
        "Mc0,0 Mc0,2 B2,0 B2,2 Mc5,0 Mc5,2 Mt0,4 Mt4,4 D0,5 D5,5",
        "Cc0,0 Cc0,2 Cc0,4 Cc0,6 D0,8 Mp5,0 Mp8,0 Mt5,4 D5,5",
        "Pc0,0 Pc0,2 Pc0,4 Pc6,0 Pc6,2 Pc6,4 Mt0,6 Mt4,6 D0,7 D5,7 D3,0",
        "Pc0,0 Pc0,2 Pc0,4 Mt0,6 R0,7 B6,0 D8,0 D11,0 Mp14,0 Mp17,0 Mt14,4 D14,5",
        "Mp0,0 Mp3,0 Ct0,4 Mp0,5 Mp3,5 Mt0,9 Cc1,10 D0,12 Pc6,0 D6,2",
        "Pp0,0 Pp3,0 Pt0,4 Pp0,5 Pp3,5 Pt0,9 D0,10 Mc6,0 Mc6,2 Mc6,4 D6,6",
        "Pp0,0 Pp3,0 Pt0,4 D0,5 G5,11 Cc6,0 Cc6,2 D6,4 G10,6",
        "Cc0,0 Cc2,0 Cc4,0 Cc6,0 Mt0,2 Mt4,2 D0,3 D5,3 Pc3,3 D9,0",
        "Pc0,0 Pc0,2 Pc0,4 Pc0,6 Pc8,0 Pc8,2 Pc8,4 Pc8,6 Mt0,8 Mt7,8 Cp4,0 Cp7,0 Ct4,4 D4,5 D0,9 D7,9",
    };
    public static int NivelesHechos { get { return Niveles.Length; } }

    // Después de los hechos a mano, niveles al azar (siempre iguales para el mismo número) con mesas, torres, pirámides,
    // edificios, barriles, rocas y dianas con globo. Cada módulo mide a lo más 6 unidades, para que quepan en pantallas chicas.
    public static string Generar(int n)
    {
        var r = new Random(n * 7919);
        var sb = new System.Text.StringBuilder();
        string[] mats = { "M", "P", "C" };
        int x = 0, modulos = n > NivelesHechos + 6 ? 3 : 2;
        for (int k = 0; k < modulos; k++)
        {
            string m = mats[r.Next(3)];
            switch (r.Next(7))
            {
                case 0: sb.AppendFormat("{0}p{1},0 {0}p{2},0 {0}t{1},4 D{1},5 ", m, x, x + 3); x += 4; break;
                case 1:
                    int alto = 1 + r.Next(3);
                    for (int i = 0; i < alto; i++) sb.AppendFormat("{0}c{1},{2} ", m, x, i * 2);
                    sb.AppendFormat("D{0},{1} ", x, alto * 2); x += 3; break;
                case 2: sb.AppendFormat("{0}c{1},0 {0}c{2},0 {0}c{3},0 {0}c{4},2 {0}c{5},2 {0}c{6},4 D{7},6 ", m, x, x + 2, x + 4, x + 1, x + 3, x + 2, x + 1); x += 6; break;
                case 3: sb.AppendFormat("B{1},0 {0}c{2},0 {0}c{2},2 D{2},4 ", m, x, x + 2); x += 5; break;
                case 4: sb.AppendFormat("G{0},{1} ", x, 6 + r.Next(5)); x += 3; break;
                case 5: sb.AppendFormat("{0}c{1},0 R{1},2 D{2},0 ", m, x, x + 3); x += 6; break;
                default: sb.AppendFormat("{0}p{1},0 {0}p{2},0 {0}t{1},4 {0}p{1},5 {0}p{2},5 {0}t{1},9 D{1},10 ", m, x, x + 3); x += 4; break;
            }
            x += 1 + r.Next(2);
        }
        return sb.ToString().Trim();
    }

    public static MundoR Nivel(int n, double ancho, double alto) { return DeTexto(n >= 1 && n <= Niveles.Length ? Niveles[n - 1] : Generar(n), ancho, alto); }

    // Un mundo armado con la lista de piezas (también lo usan las pruebas para casos chicos).
    public static MundoR DeTexto(string def, double ancho, double alto)
    {
        var w = new MundoR(ancho, alto);
        var lista = new List<PiezaR>();
        double derecha = 0;
        foreach (var tok in def.Split(' '))
        {
            if (tok.Length < 3) continue;
            int mat, forma; string resto;
            if (tok[0] == 'D' || tok[0] == 'G') { mat = 3; forma = 3; resto = tok.Substring(1); }
            else if (tok[0] == 'B') { mat = 4; forma = 4; resto = tok.Substring(1); }
            else if (tok[0] == 'R') { mat = 5; forma = 5; resto = tok.Substring(1); }
            else { mat = tok[0] == 'M' ? 0 : tok[0] == 'P' ? 1 : 2; forma = tok[1] == 'c' ? 0 : tok[1] == 't' ? 1 : 2; resto = tok.Substring(2); }
            var xy = resto.Split(',');
            double ux = double.Parse(xy[0], CultureInfo.InvariantCulture), uy = double.Parse(xy[1], CultureInfo.InvariantCulture);
            double w0 = forma == 0 || forma >= 4 ? 16 : forma == 1 ? 32 : forma == 2 ? 8 : 24, h0 = forma == 0 || forma >= 4 ? 16 : forma == 1 ? 8 : forma == 2 ? 32 : 28;
            var p = new PiezaR { Mat = mat, Forma = forma, W0 = w0, H0 = h0, X = ux * 8 + w0 / 2, Y = -uy * 8 - h0 / 2 };
            // La diana con globo sube y baja; cada una a su ritmo, para que no vayan parejas.
            if (tok[0] == 'G') { p.Vuela = true; p.Amp = 16; p.Periodo = 110 + (int)(ux * 9 + uy * 5) % 50; }
            lista.Add(p);
            derecha = Math.Max(derecha, ux * 8 + w0);
        }
        // El castillo, del lado contrario a la resortera, sin salirse de la pantalla.
        double x0 = Math.Max(w.HondaX + 130, Math.Min(ancho * 0.6, ancho - 16 - derecha));
        foreach (var p in lista) { p.X += x0; p.XInicial = p.X; p.YInicial = p.Y; w.Piezas.Add(p); }
        return w;
    }

    // ---------------------------------------------------------------- física
    // Golpe que rompe: cristal con cualquiera, barril con uno mediano (y explota), madera con uno fuerte, piedra con uno muy fuerte.
    // La roca no se rompe: rueda.
    static double Rompe(PiezaR p) { return p.Mat == 2 ? 8 : p.Mat == 4 ? 45 : p.Mat == 0 ? 110 : p.Mat == 5 ? 1e9 : 600; }
    static double Empuja(PiezaR p) { return p.Mat == 1 ? 60 : p.Mat == 5 ? 20 : 6; }
    static bool Cruzan(double x, double y, double w, double h, PiezaR q) { return x - w / 2 < q.R && q.L < x + w / 2 && y - h / 2 < q.B && q.T < y + h / 2; }
    static bool Cruzan(PiezaR p, PiezaR q) { return p.L < q.R - 0.01 && q.L < p.R - 0.01 && p.T < q.B - 0.01 && q.T < p.B - 0.01; }

    public void Tic()
    {
        Tics++;
        Flotar();
        if (Volando) MoverMascota();
        bool algo = false;
        foreach (var p in Piezas.ToArray()) if (p.Suelta && !p.Rota && !p.Fuera) { MoverPieza(p); algo = true; }
        Apoyos();
        Calma = (algo || Volando) ? 0 : Calma + 1;
    }

    // Las dianas con globo suben y bajan. Si en su vaivén tocan algo (una pieza que cayó ahí), se caen.
    void Flotar()
    {
        foreach (var p in Piezas)
        {
            if (!p.Vuela || p.Caida || p.Fuera) continue;
            double a = 2 * Math.PI * Tics / p.Periodo;
            p.Y = p.YInicial + p.Amp * Math.Sin(a);
            p.Vy = p.Amp * 2 * Math.PI / p.Periodo * Math.Cos(a);
            foreach (var q in Piezas) if (q != p && q.Activa && Cruzan(p, q)) { Derribar(p, 0, 0); break; }
        }
    }

    void MoverMascota()
    {
        TicsVuelo++;
        MVy += G;
        double vel = Math.Sqrt(MVx * MVx + MVy * MVy);
        int n = Math.Max(1, (int)Math.Ceiling(vel / 3));
        bool apoyada = false;
        for (int k = 0; k < n; k++)
        {
            MX += MVx / n; MY += MVy / n;
            foreach (var p in Piezas)
                if (p.Activa && Cruzan(MX, MY, LadoM, LadoM, p) && ChocaMascota(p)) apoyada = true;
            if (MY + LadoM / 2 > 0)
            {
                MY = -LadoM / 2; apoyada = true;
                if (MVy > 3.5) Evento(EPolvo, MX, 0, 0, 0);
                MVy = MVy > 2 ? -MVy * 0.3 : 0;
                MVx *= 0.8;
            }
        }
        if (apoyada && Math.Abs(MVx) < 0.3 && Math.Abs(MVy) < 0.7) quietaM++; else quietaM = 0;
        if (quietaM > 8 || MX < -60 || MX > Ancho + 60 || TicsVuelo > 420) Volando = false;
    }

    // Devuelve true si la mascota quedó apoyada encima de la pieza.
    bool ChocaMascota(PiezaR p)
    {
        double v = Math.Sqrt(MVx * MVx + MVy * MVy);
        if (p.Diana) { if (v > 1.2 || p.Vuela) Derribar(p, MVx * 0.6, MVy * 0.6 - 1); MVx *= 0.85; MVy *= 0.85; return false; }
        double e = MasaM * v * v;
        if (e > 60) Evento(EGolpe, MX, MY, p.Mat, (int)e);
        if (e > Rompe(p) * (p.Danio > 0 ? 0.5 : 1)) { double f = p.Mat == 2 ? 0.85 : 0.55; MVx *= f; MVy *= f; Romper(p); return false; }
        if (e > Rompe(p) * 0.4 && p.Mat != 2) p.Danio = 1;
        if (e > Empuja(p)) Empujar(p, MVx, MVy, MasaM);
        // Se separa por el lado que menos se metió y rebota poquito.
        double ox = Math.Min(MX + LadoM / 2, p.R) - Math.Max(MX - LadoM / 2, p.L);
        double oy = Math.Min(MY + LadoM / 2, p.B) - Math.Max(MY - LadoM / 2, p.T);
        if (ox <= 0 || oy <= 0) return false;
        if (oy <= ox)
        {
            if (MY < p.Y) { MY -= oy; if (MVy > 0) MVy = MVy > 2 ? -MVy * 0.2 : 0; MVx *= 0.85; return true; }
            MY += oy; if (MVy < 0) MVy = -MVy * 0.2;
        }
        else { MX += MX < p.X ? -ox : ox; if ((MX < p.X && MVx > 0) || (MX > p.X && MVx < 0)) MVx = -MVx * 0.25; }
        return false;
    }

    void Empujar(PiezaR p, double vx, double vy, double m)
    {
        double f = m / (m + p.Masa) * 1.6;
        p.Suelta = true; p.Quieta = 0;
        p.Vx += vx * f; p.Vy += vy * f - 0.4;
        if (!p.Roca && (Math.Abs(vx * f) > 1.2 || p.H > p.W)) p.Gira = true;
    }

    void Romper(PiezaR p)
    {
        if (p.Rota) return;
        p.Rota = true; p.Suelta = false;
        int pts = 0;
        if (!p.Contada) { p.Contada = true; Puntos += 50; pts = 50; }
        Evento(ERompe, p.X, p.Y, p.Mat, pts);
        if (p.Mat == 4) Explotar(p);
    }

    // El barril revienta: tira las dianas cercanas, rompe el cristal, la madera de cerca y otros barriles (en cadena),
    // agrieta la piedra y avienta todo lo demás hacia afuera.
    void Explotar(PiezaR b)
    {
        Evento(EExplota, b.X, b.Y, 4, 0);
        foreach (var q in Piezas)
        {
            if (q == b || !q.Activa) continue;
            double dx = q.X - b.X, dy = q.Y - b.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double alcance = RadioExplosion + Math.Max(q.W, q.H) / 2;
            if (d >= alcance) continue;
            double f = Math.Max(0.2, 1 - d / alcance);
            if (d < 0.01) { dx = 0; dy = -1; d = 1; }
            double nx = dx / d, ny = dy / d;
            if (q.Diana) { Derribar(q, nx * 3 * f, ny * 3 * f - 2.5 * f); continue; }
            if (q.Mat == 4 || q.Mat == 2 || (q.Mat == 0 && f > 0.45)) { Romper(q); continue; }
            if (q.Mat == 1 && f > 0.5) q.Danio = 1;
            double k = 7 * f / Math.Sqrt(Math.Max(0.5, q.Masa));
            q.Suelta = true; q.Quieta = 0; q.TicsSuelta = 0;
            q.Vx += nx * k; q.Vy += ny * k - 2 * f;
            if (!q.Roca) q.Gira = true;
        }
        // A la mascota también la avienta, si anda cerca.
        if (Volando)
        {
            double dx = MX - b.X, dy = MY - b.Y, d = Math.Sqrt(dx * dx + dy * dy), alcance = RadioExplosion + 10;
            if (d < alcance && d > 0.01) { double f = 1 - d / alcance; MVx += dx / d * 4 * f; MVy += dy / d * 4 * f - 2 * f; }
        }
    }

    void Derribar(PiezaR p, double vx, double vy)
    {
        if (p.Caida) return;
        if (p.Vuela) { p.Vuela = false; Evento(EGlobo, p.X, p.T - 8, 3, 0); }
        p.Caida = true; p.Suelta = true; p.Vx = vx; p.Vy = vy; p.Contada = true;
        Puntos += 500;
        Evento(EDiana, p.X, p.Y, 3, 500);
    }

    void Contar(PiezaR p)
    {
        if (p.Contada || p.Diana) return;
        if (p.Fuera || p.Y - p.YInicial > 6 || Math.Abs(p.X - p.XInicial) > 10) { p.Contada = true; Puntos += 50; if (!p.Fuera) Evento(EPuntos, p.X, p.Y, p.Mat, 50); }
    }

    // Una pieza que se iba a quedar quieta encimada en otra (apretada entre dos) se sube encima de ellas.
    bool Desencimar(PiezaR p)
    {
        double tope = double.MaxValue;
        foreach (var q in Piezas)
            if (q != p && q.Activa && Math.Min(p.R, q.R) - Math.Max(p.L, q.L) > 0.5 && Math.Min(p.B, q.B) - Math.Max(p.T, q.T) > 0.5) tope = Math.Min(tope, q.T);
        if (tope == double.MaxValue) return false;
        p.Y = tope - p.H / 2; p.Vy = 0;
        return true;
    }

    // Si quedó parada, se acuesta (un poste que sale volando cae de lado).
    static void Acostar(PiezaR p) { if (p.H > p.W) { p.Giro = (p.Giro + 1) % 4; } p.Y = -p.H / 2; }

    void MoverPieza(PiezaR p)
    {
        p.Vy += G;
        double vel = Math.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
        int n = Math.Max(1, (int)Math.Ceiling(vel / 3));
        bool apoyada = false;
        // Una diana tirada solo cae al suelo y se queda ahí.
        bool fantasma = p.Diana && p.Caida;
        for (int k = 0; k < n && !p.Rota; k++)
        {
            p.X += p.Vx / n; p.Y += p.Vy / n;
            if (p.B > 0)
            {
                p.Y -= p.B; apoyada = true;
                if (p.Gira) { Acostar(p); p.Gira = false; }
                if (p.Mat == 2 && p.Vy > 4) { Romper(p); break; }
                if (p.Mat == 4 && p.Vy > 5) { Romper(p); break; }   // un barril que cae de alto revienta
                p.Vy = p.Vy > 2.5 ? -p.Vy * 0.15 : 0;
                p.Vx *= p.Roca ? 0.975 : 0.7;                        // la roca sigue rodando
                if (p.Diana && !p.Caida && p.Y - p.YInicial > 7) Derribar(p, p.Vx, 0);
            }
            if (fantasma) continue;
            foreach (var q in Piezas)
            {
                if (q == p || !q.Activa || !Cruzan(p, q)) continue;
                if (q.Diana && q.Vuela) { Derribar(q, p.Vx * 0.5, p.Vy * 0.5 - 0.5); continue; }   // al globo lo tumba cualquier roce
                double rx = p.Vx - q.Vx, ry = p.Vy - q.Vy, rel = Math.Sqrt(rx * rx + ry * ry);
                if (rel > 1.5)
                {
                    double e = p.Masa * rel * rel * 0.5;
                    if (q.Diana) { Derribar(q, p.Vx * 0.5, p.Vy * 0.5 - 0.5); continue; }
                    if (e > Rompe(q) * (q.Danio > 0 ? 0.5 : 1)) { Romper(q); p.Vx *= 0.7; p.Vy *= 0.7; continue; }
                    if (e > Empuja(q) && !q.Suelta) Empujar(q, rx, ry, p.Masa * 0.8);
                    if (p.Mat == 2 && e > Rompe(p)) { Romper(p); break; }
                }
                // Se separa: solo se mueve la que venía en movimiento.
                double ox = Math.Min(p.R, q.R) - Math.Max(p.L, q.L), oy = Math.Min(p.B, q.B) - Math.Max(p.T, q.T);
                if (ox <= 0 || oy <= 0) continue;
                // Si quedó debajo pero ya está en el suelo, no se puede hundir: sale de lado.
                if (oy <= ox && !(p.Y >= q.Y && p.B + oy > 0.01))
                {
                    if (p.Y < q.Y)
                    {
                        p.Y -= oy; apoyada = true;
                        if (p.Diana && !p.Caida && (p.Vy > 3 || p.Y - p.YInicial > 7)) Derribar(p, p.Vx, 0);
                        if (p.Vy > 0) p.Vy = 0; p.Vx *= p.Roca ? 0.975 : 0.8;
                    }
                    else { p.Y += oy; if (p.Vy < 0) p.Vy = 0; }
                }
                else { p.X += p.X < q.X ? -ox : ox; if ((p.X < q.X && p.Vx > 0) || (p.X > q.X && p.Vx < 0)) p.Vx = -p.Vx * 0.2; }
            }
        }
        if (p.Rota) return;
        if (p.B > 0) p.Y -= p.B;
        // Si en 13 s no se acomoda (atorada entre dos piezas), se rompe: mejor eso que temblar para siempre.
        if (++p.TicsSuelta > 400) { Romper(p); return; }
        if (p.Gira && !apoyada && Tics % 4 == 0) p.Giro = (p.Giro + 1) % 4;
        if (p.Roca) { p.Rodado += p.Vx; p.Giro = (((int)Math.Floor(p.Rodado / 10)) % 4 + 4) % 4; }   // gira al rodar
        if (p.X < -80 || p.X > Ancho + 80) { p.Fuera = true; p.Suelta = false; Contar(p); return; }
        if (apoyada && Math.Abs(p.Vx) < 0.25 && Math.Abs(p.Vy) < 0.4) p.Quieta++; else p.Quieta = 0;
        if (p.Quieta >= 4)
        {
            // Si se acuesta al final, sigue suelta unos tics más para hacerse a un lado si quedó encima de otra.
            if (p.Gira) { p.Gira = false; if (p.B >= -0.5 && p.H > p.W) { Acostar(p); p.Quieta = 0; return; } }
            if (!fantasma && Desencimar(p)) { p.Quieta = 0; return; }
            p.Suelta = false; p.Vx = p.Vy = 0; p.Quieta = 0;
            Contar(p);
        }
    }

    // Lo que ya no tiene nada abajo se cae; lo que quedó con el centro fuera de su apoyo se voltea.
    void Apoyos()
    {
        foreach (var p in Piezas)
        {
            if (p.Suelta || !p.Activa || p.B >= -0.5 || p.Vuela) continue;   // el globo la sostiene
            double minL = double.MaxValue, maxR = double.MinValue; bool alguno = false;
            foreach (var q in Piezas)
            {
                if (q == p || !q.Activa || q.Suelta || q.Vuela) continue;
                if (Math.Abs(q.T - p.B) <= 1.0 && q.R > p.L + 0.5 && q.L < p.R - 0.5) { alguno = true; minL = Math.Min(minL, q.L); maxR = Math.Max(maxR, q.R); }
            }
            if (!alguno) { p.Suelta = true; p.Vy = 0; continue; }
            if (p.X < minL - 1 || p.X > maxR + 1) { p.Suelta = true; p.Gira = p.H > p.W; p.Vx = p.X < minL ? -0.6 : 0.6; }
        }
    }

    // ---------------------------------------------------------------- jugador automático (pruebas y --medir)
    // Prueba muchos tiros en copias del mundo y se queda con el que tira más dianas.
    // adelanto = cuántos tics pasan entre apuntar y soltar (las dianas con globo se siguen moviendo).
    public static void MejorTiro(MundoR w, out double jx, out double jy) { MejorTiro(w, 0, out jx, out jy); }
    public static void MejorTiro(MundoR w, int adelanto, out double jx, out double jy)
    {
        double mejor = double.MinValue; jx = -Radio * 0.7; jy = Radio * 0.7;
        int antes = w.DianasEnPie;
        var base0 = w.Copia();
        for (int k = 0; k < adelanto; k++) base0.Tic();
        for (double ang = 5; ang <= 80; ang += 2.5)
            for (double f = 0.4; f <= 1.0001; f += 0.05)
            {
                double a = ang * Math.PI / 180, x = -Math.Cos(a) * f * Radio, y = Math.Sin(a) * f * Radio;
                var c = base0.Copia();
                c.Disparar(x, y);
                for (int k = 0; k < 900 && !c.Quieto; k++) c.Tic();
                double valor = (antes - c.DianasEnPie) * 10000.0 + c.Puntos - f;
                if (valor > mejor) { mejor = valor; jx = x; jy = y; }
            }
    }
}

// ======================================================================= RESORTERA (en el escritorio)
// Sobre la barra de tareas sale una resortera del lado donde está tu Pixbeast y, del otro lado, un castillo con dianas.
// La jalas hacia atrás con el mouse, la sueltas y sale volando. 3 tiros por nivel: diana 500, bloque 50, tiro que sobra 1000.
// Cada cosa es una ventanita transparente (como en la pelea): ninguna ventana gigante encima de tu escritorio.
// Ventanita sin foco con una imagen que se puede girar y voltear.
class VentanaR : Window
{
    public readonly Canvas Lienzo = new Canvas();
    public readonly Image Img = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false };
    readonly RotateTransform rota = new RotateTransform(0);
    readonly ScaleTransform voltea = new ScaleTransform(1, 1);
    IntPtr hwnd; double ultL = double.NaN, ultT = double.NaN;

    public VentanaR(double w, double h) : this(w, h, false) { }
    // atravesable: los clics pasan de largo (efectos que solo se ven).
    public VentanaR(double w, double h, bool atravesable)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; ShowActivated = false;
        Opacity = Mascota.AlfaJuego;
        Width = w; Height = h; Lienzo.Width = w; Lienzo.Height = h;
        Arte.Escalar(Img);
        Img.RenderTransformOrigin = new Point(0.5, 0.5);
        var tg = new TransformGroup(); tg.Children.Add(voltea); tg.Children.Add(rota); Img.RenderTransform = tg;
        Lienzo.Children.Add(Img);
        Content = Lienzo;
        if (atravesable) IsHitTestVisible = false;
        SourceInitialized += (s, e) => { if (Mascota.Midiendo || atravesable) Win.Atravesable(this); else Win.SinFoco(this); hwnd = new WindowInteropHelper(this).Handle; };
    }

    // Pasa al frente de las demás ventanitas del juego.
    public void AlFrente() { if (IsVisible) { Topmost = false; Topmost = true; } }

    public void Ver(BitmapSource b, double w, double h, int giro, bool volteada)
    {
        if (!ReferenceEquals(Img.Source, b)) Img.Source = b;
        if (Img.Width != w) { Img.Width = w; Canvas.SetLeft(Img, (Width - w) / 2); }
        if (Img.Height != h) { Img.Height = h; Canvas.SetTop(Img, (Height - h) / 2); }
        double a = (giro % 4) * 90;
        if (rota.Angle != a) rota.Angle = a;
        double sx = volteada ? -1 : 1;
        if (voltea.ScaleX != sx) voltea.ScaleX = sx;
    }

    public void Centrar(double cx, double cy) { Win.Mover(this, hwnd, Math.Round(cx - Width / 2), Math.Round(cy - Height / 2), ref ultL, ref ultT); }
}

class Resortera
{
    public static Resortera Actual;
    public enum Fase { Entrada, Listo, Jalando, Vuelo, Mareo, Regreso, Entre, Fin }
    readonly Mascota m; readonly string id; readonly bool hojaAcciones;
    public readonly bool SinVentanas, Auto;
    readonly DispatcherTimer reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Rect wa; readonly int dir; readonly double u;
    public MundoR W;
    public int Nivel = 1, Tiros, TirosSesion, Mejor, PuntosSesion, Tics, NivelesGanados;
    int puntosAntes, contados;                        // puntos al empezar el nivel; puntos del nivel ya sumados a la sesión
    public Fase Etapa { get { return fase; } }
    public bool Terminada;
    Fase fase; int tFase;
    double px, py, desdeX, desdeY, jx, jy, autoJx, autoJy;   // la mascota en el mundo y el jalón
    int mira = 1, pasosRegreso;
    readonly VentanaR honda, yo;
    readonly List<VentanaR> puntitos = new List<VentanaR>();
    readonly System.Windows.Shapes.Line ligaA, ligaB;
    class VP { public PiezaR P; public VentanaR V; public int Estado, T; public Image Globo; }
    readonly List<VP> piezas = new List<VP>();
    Window hud;
    TextBlock txtNivel, txtPuntos, txtRecord, aviso;
    readonly List<Image> iconosTiros = new List<Image>();
    Border btnOtra;
    // Efectos: astillas, polvo, puntos que flotan y explosiones, en unas pocas ventanitas que se reusan.
    class Particula { public Border E; public double X, Y, Vx, Vy; }
    class Efecto { public VentanaR V; public int T = 99, Max; public double X, Y, TextoY; public int Sprite = -1; public readonly List<Particula> Ps = new List<Particula>(); public Border Texto; }
    readonly List<Efecto> efectos = new List<Efecto>();
    const double LadoEfecto = 88; const int MaxEfectos = 5;
    readonly Random azar = new Random();
    int temblor; double fuerzaTemblor, tdx, tdy;     // la escena tiembla tras los golpes fuertes
    readonly List<Image> estrellas = new List<Image>();   // estrellitas de mareo sobre su cabeza
    public int EfectosVistos, Temblores;
    public int VentanasEfecto { get { return efectos.Count; } }
    public int Total { get { return puntosAntes + (W != null ? W.Puntos : 0); } }

    public Resortera(Mascota mascota, double cx, double cy, bool auto, bool sinVentanas)
    {
        m = mascota; Auto = auto; SinVentanas = sinVentanas;
        id = m.D.Id; hojaAcciones = Arte.Tiene(id + "_acciones");
        wa = SystemParameters.WorkArea;
        // Respeta el tamaño elegido, pero deja al menos 420 píxeles de juego a lo ancho (en Gigante, en una pantalla chica).
        double esc = Math.Min(Ajustes.Tamano / 3.0, wa.Width / (420 * Arte.Px(Pelea.Fis)));
        u = Arte.Px(Pelea.Fis) * esc;
        dir = cx > wa.Left + wa.Width / 2 ? -1 : 1;     // la resortera sale del lado de tu mascota
        Actual = this;
        Armar(1);

        // La resortera con sus ligas: cubre el radio del jalón.
        honda = new VentanaR(92 * u, 76 * u);
        honda.Ver(ArteJuegos.Pieza(0), 32 * u, 32 * u, 0, dir < 0);
        Canvas.SetTop(honda.Img, (76 - 2 - 32) * u);
        ligaA = Liga(); ligaB = Liga();
        honda.Lienzo.Children.Insert(0, ligaA); honda.Lienzo.Children.Add(ligaB);
        honda.Centrar(SX(W.HondaX), SY(-36));
        // Los puntitos de la trayectoria.
        for (int i = 0; i < 6; i++)
        {
            var v = new VentanaR(4 * u, 4 * u);
            v.Lienzo.Children.Add(new Border { Width = 2.5 * u, Height = 2.5 * u, Margin = new Thickness(0.75 * u), Background = Brushes.White, BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(Math.Max(1, u * 0.5)), CornerRadius = new CornerRadius(u), IsHitTestVisible = false });
            v.Lienzo.Opacity = 0;
            puntitos.Add(v);
        }
        // Tu mascota: se jala con el mouse. Su ventana deja lugar arriba para las estrellitas de mareo.
        yo = new VentanaR(44 * u, 56 * u);
        for (int i = 0; i < 3; i++)
        {
            var st = new Image { Source = Arte.Objeto(Arte.OEstrellita), Width = 9 * u, Height = 9 * u, Stretch = Stretch.Fill, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            Arte.Escalar(st);
            yo.Lienzo.Children.Add(st); estrellas.Add(st);
        }
        yo.Img.IsHitTestVisible = true; yo.Img.Cursor = Cursors.Hand;
        yo.ToolTip = "Jálala hacia atrás y suéltala · Clic derecho: salir";
        yo.MouseLeftButtonDown += (s, e) =>
        {
            if (fase != Fase.Listo || Auto) return;
            fase = Fase.Jalando; tFase = 0; jx = jy = 0;
            yo.CaptureMouse(); e.Handled = true;
        };
        yo.MouseLeftButtonUp += (s, e) => { if (fase == Fase.Jalando && !Auto) { Soltar(); yo.ReleaseMouseCapture(); } };
        yo.LostMouseCapture += (s, e) => { if (fase == Fase.Jalando && !Auto) Soltar(); };

        desdeX = WX(cx); desdeY = Math.Min(-10, WY(cy));
        px = desdeX; py = desdeY;
        fase = Fase.Entrada; tFase = 0;
        CrearHud();
        var fijas = new List<Window> { honda, yo }; fijas.AddRange(puntitos);
        foreach (var v in fijas) v.MouseRightButtonUp += (s, e) => { e.Handled = true; Terminar(true); };
        if (!SinVentanas)
        {
            honda.Show();
            foreach (var v in puntitos) v.Show();
            MostrarPiezas();
            yo.Show();
            hud.Show();
            reloj.Tick += (s, e) => Tic();
            reloj.Start();
        }
        Dibujar();
        Mascota.Log(string.Format("resortera: empieza ({0}, escala {1:0.##}, mundo {2:0}x{3:0})", dir > 0 ? "a la derecha" : "a la izquierda", esc, W.Ancho, W.Alto));
    }

    System.Windows.Shapes.Line Liga()
    {
        var l = new System.Windows.Shapes.Line { Stroke = new SolidColorBrush(Arte.Hex("4A2A14")), StrokeThickness = Math.Max(2, u * 1.3), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false };
        return l;
    }

    IEnumerable<Window> Ventanas()
    {
        yield return honda; yield return yo;
        foreach (var v in puntitos) yield return v;
        foreach (var p in piezas) if (p.V != null && p.Estado != 4) yield return p.V;
        foreach (var e in efectos) yield return e.V;
    }

    // ---------------------------------------------------------------- mundo <-> pantalla
    // (tdx, tdy) = el temblor tras un golpe fuerte: mueve todo el juego unos píxeles.
    double SX(double wx) { return (dir > 0 ? wa.Left + wx * u : wa.Right - wx * u) + tdx; }
    double SY(double wy) { return wa.Bottom + wy * u + tdy; }
    double WX(double sx) { return dir > 0 ? (sx - wa.Left) / u : (wa.Right - sx) / u; }
    double WY(double sy) { return (sy - wa.Bottom) / u; }

    // ---------------------------------------------------------------- niveles
    void Armar(int n)
    {
        if (!SinVentanas) foreach (var p in piezas) if (p.V != null && p.Estado != 4) p.V.Close();
        piezas.Clear();
        Nivel = n; Tiros = 3; contados = 0;
        W = MundoR.Nivel(n, wa.Width / u, wa.Height / u);
        foreach (var p in W.Piezas)
        {
            double lado = p.Diana ? 32 : Math.Max(p.W0, p.H0);
            // La diana con globo: ventana más alta, con el globo arriba (su hilo llega a la diana).
            var v = p.Vuela ? new VentanaR(34 * u, 74 * u) : new VentanaR((lado + 2) * u, (lado + 2) * u);
            v.MouseRightButtonUp += (s, e) => { e.Handled = true; Terminar(true); };
            var vp = new VP { P = p, V = v };
            if (p.Vuela)
            {
                vp.Globo = new Image { Source = ArteJuegos.Extra(2), Width = 16 * u, Height = 16 * u, Stretch = Stretch.Fill, IsHitTestVisible = false };
                Arte.Escalar(vp.Globo);
                Canvas.SetLeft(vp.Globo, 9 * u); Canvas.SetTop(vp.Globo, (37 - 16 - 13) * u);
                v.Lienzo.Children.Add(vp.Globo);
            }
            piezas.Add(vp);
        }
    }

    void MostrarPiezas()
    {
        if (SinVentanas) return;
        foreach (var p in piezas) if (p.V != null && !p.V.IsVisible) { PintarPieza(p); p.V.Show(); }
        // La mascota y la resortera quedan encima de los bloques.
        if (yo != null && yo.IsVisible) { yo.Topmost = false; yo.Topmost = true; }
    }

    // ---------------------------------------------------------------- juego
    public void Tic()
    {
        if (Terminada) return;
        try
        {
            Tics++; tFase++;
            if (Tics % 60 == 0) Win.RecogerBasura();   // cada ~2 s
            if (fase != Fase.Fin && fase != Fase.Entrada) W.Tic();
            if (W.Eventos.Count > 0) { foreach (var ev in W.Eventos) Mostrar(ev); W.Eventos.Clear(); }
            if (temblor > 0)
            {
                temblor--;
                double a = fuerzaTemblor * u * (0.35 + temblor / (temblor + 4.0));
                tdx = Math.Round((azar.NextDouble() * 2 - 1) * a); tdy = Math.Round((azar.NextDouble() * 2 - 1) * a * 0.6);
                if (temblor == 0) { fuerzaTemblor = 0; tdx = tdy = 0; }
            }
            switch (fase)
            {
                case Fase.Entrada:
                    {
                        // Brinca de donde estaba a la resortera.
                        double f = Math.Min(1, tFase / 20.0);
                        px = desdeX + (W.HondaX - desdeX) * f; py = desdeY + (W.HondaY - desdeY) * f - 30 * Math.Sin(Math.PI * f);
                        mira = W.HondaX >= desdeX ? 1 : -1;
                        if (f >= 1) Cambiar(Fase.Listo);
                        break;
                    }
                case Fase.Listo:
                    px = W.HondaX; py = W.HondaY; mira = 1;
                    // Apunta contando los 22 tics que tarda en jalar (las dianas con globo se siguen moviendo).
                    if (Auto && tFase > 12 && W.Quieto) { MundoR.MejorTiro(W, 22, out autoJx, out autoJy); Cambiar(Fase.Jalando); }
                    break;
                case Fase.Jalando:
                    if (Auto) { double f = Math.Min(1, tFase / 15.0); jx = autoJx * f; jy = autoJy * f; if (tFase >= 22) Soltar(); }
                    else
                    {
                        var c = Win.Cursor();
                        jx = WX(c.X) - W.HondaX; jy = WY(c.Y) - W.HondaY;
                        double l = Math.Sqrt(jx * jx + jy * jy);
                        if (l > MundoR.Radio) { jx *= MundoR.Radio / l; jy *= MundoR.Radio / l; }
                        if (W.HondaY + jy > -10) jy = -10 - W.HondaY;    // no se mete bajo la barra
                    }
                    if (fase == Fase.Jalando) { px = W.HondaX + jx; py = W.HondaY + jy; mira = 1; }
                    break;
                case Fase.Vuelo:
                    px = W.MX; py = W.MY;
                    if (Math.Abs(W.MVx) > 0.2) mira = W.MVx > 0 ? 1 : -1;
                    if (!W.Volando)
                    {
                        bool fuera = W.MX < -20 || W.MX > W.Ancho + 20;
                        if (fuera) { px = W.HondaX; py = -W.Alto - 20; desdeX = px; desdeY = py; Regresar(); }
                        else Cambiar(Fase.Mareo);
                    }
                    break;
                case Fase.Mareo:
                    if (tFase >= (golpeFuerte ? 30 : 18)) { desdeX = Math.Max(10, Math.Min(W.Ancho - 10, W.MX)); desdeY = Math.Min(-10, W.MY); Regresar(); }
                    break;
                case Fase.Regreso:
                    {
                        double f = Math.Min(1, tFase / (double)pasosRegreso);
                        px = desdeX + (W.HondaX - desdeX) * f; py = desdeY + (W.HondaY - desdeY) * f - 22 * Math.Sin(Math.PI * f);
                        mira = W.HondaX >= desdeX ? 1 : -1;
                        if (f >= 1 && (W.Quieto || tFase > pasosRegreso + 150)) Revisar();
                        break;
                    }
                case Fase.Entre:
                    px = W.HondaX; py = W.HondaY - (tFase % 16 < 8 ? (tFase % 8) * 1.5 : 0); mira = 1;
                    if (tFase >= 70) { puntosAntes += W.Puntos; Armar(Nivel + 1); MostrarPiezas(); Cambiar(Fase.Listo); Avisar(""); }
                    break;
                case Fase.Fin:
                    px = W.HondaX; py = W.HondaY; mira = 1;
                    if (Auto && tFase >= 40) OtraVez();
                    break;
            }
            MoverEfectos();
            Dibujar();
        }
        catch (Exception ex) { Mascota.Log("error resortera: " + ex.Message + " @ " + ex.StackTrace); Terminar(true); }
    }

    void Cambiar(Fase f) { fase = f; tFase = 0; }

    void Regresar()
    {
        double d = Math.Abs(W.HondaX - desdeX) + Math.Abs(W.HondaY - desdeY);
        pasosRegreso = (int)Math.Max(14, Math.Min(45, d / 6));
        W.MX = W.HondaX; W.MY = W.HondaY; W.MVx = W.MVy = 0;
        Cambiar(Fase.Regreso);
    }

    void Soltar()
    {
        if (fase != Fase.Jalando) return;
        if (Math.Sqrt(jx * jx + jy * jy) < 5) { Cambiar(Fase.Listo); return; }   // casi no la jalaste: no tira
        W.Disparar(jx, jy);
        Tiros--; TirosSesion++;
        golpeFuerte = false;
        Cambiar(Fase.Vuelo);
    }
    bool golpeFuerte;    // en este tiro chocó fuerte: al caer queda mareada con estrellitas

    // Ya se calmó todo tras un tiro: ¿ganaste el nivel, te quedaste sin tiros o sigue?
    void Revisar()
    {
        if (W.DianasEnPie == 0)
        {
            int extra = Tiros * 1000;
            W.Puntos += extra;
            NivelesGanados++;
            Sumar();
            Avisar(string.Format("¡NIVEL {0} LISTO!{1}", Nivel, extra > 0 ? "  +" + extra + " por tiros de sobra" : ""));
            Cambiar(Fase.Entre);
        }
        else if (Tiros <= 0)
        {
            Sumar();
            Avisar(string.Format("Sin tiros · {0} {1}", Total, Total == 1 ? "punto" : "puntos"));
            if (btnOtra != null) btnOtra.Visibility = Visibility.Visible;
            Cambiar(Fase.Fin);
        }
        else Cambiar(Fase.Listo);
    }

    // Lleva la cuenta de la sesión (para el premio) y del récord.
    void Sumar()
    {
        if (W == null) return;
        PuntosSesion += W.Puntos - contados; contados = W.Puntos;
        Mejor = Math.Max(Mejor, Total);
    }

    // Otra vez el mismo nivel, con los puntos que llevabas al empezarlo.
    public void OtraVez()
    {
        if (fase != Fase.Fin) return;
        Armar(Nivel);
        MostrarPiezas();
        if (btnOtra != null) btnOtra.Visibility = Visibility.Collapsed;
        Avisar("");
        Cambiar(Fase.Listo);
    }

    public void CambiarOpacidad(double alfa)
    {
        foreach (var v in Ventanas()) v.Opacity = alfa;
    }

    public void Terminar(bool abortada)
    {
        if (Terminada) return;
        Terminada = true; reloj.Stop();
        Sumar();
        bool record = Mejor > Ajustes.RecordResortera;
        if (record) { Ajustes.RecordResortera = Mejor; Ajustes.Guardar(); }
        double x = SX(px);
        if (!SinVentanas)
        {
            foreach (var v in new List<Window>(Ventanas())) v.Close();
            if (hud != null) hud.Close();
        }
        Actual = null;
        Mascota.Log(string.Format("resortera: {0} tiros, nivel {1}, {2} niveles ganados, mejor {3}, récord {4}{5}", TirosSesion, Nivel, NivelesGanados, Mejor, Ajustes.RecordResortera, abortada ? " (cortada)" : ""));
        if (m != null && !SinVentanas) m.TrasResortera(TirosSesion, Mejor, PuntosSesion, record, x);
    }

    // ---------------------------------------------------------------- dibujo
    BitmapSource CuadroMascota()
    {
        switch (fase)
        {
            case Fase.Jalando: return hojaAcciones ? Arte.Recorte(id + "_acciones", 64, 0, 32, 32, 0) : Arte.Cuadro(id, 4, 0);
            case Fase.Vuelo: case Fase.Entrada: return hojaAcciones ? Arte.Recorte(id + "_acciones", 96, 0, 32, 32, 0) : Arte.Cuadro(id, 5, 0);
            case Fase.Mareo: return Arte.Cuadro(id, 6, 0);
            case Fase.Regreso: return Arte.Cuadro(id, 2 + (Tics / 4) % 2, 0);
            case Fase.Entre: return Arte.Cuadro(id, tFase % 16 < 8 ? 5 : 0, 0);
            default: return Arte.Cuadro(id, (Tics / 12) % 2, 0);
        }
    }

    void Dibujar()
    {
        // Tu mascota: su dibujo va 5 px arriba del centro de su caja de choque (así pisa el suelo).
        var cuadro = CuadroMascota();
        yo.Ver(cuadro, 32 * u, 32 * u, 0, (mira < 0) != (dir < 0));
        yo.Centrar(SX(px), SY(py - 5));
        // Mareada tras un golpe fuerte: tres estrellitas le dan vueltas sobre la cabeza.
        bool mareada = fase == Fase.Mareo && golpeFuerte;
        double cabeza = (yo.Height - 32 * u) / 2 + (Carrera.Contorno(cuadro).Y - 1) * u;
        for (int i = 0; i < estrellas.Count; i++)
        {
            var st = estrellas[i];
            var vis = mareada ? Visibility.Visible : Visibility.Collapsed;
            if (st.Visibility != vis) st.Visibility = vis;
            if (!mareada) continue;
            double ang = tFase * 0.28 + i * 2 * Math.PI / 3;
            Canvas.SetLeft(st, yo.Width / 2 + Math.Cos(ang) * 10 * u - st.Width / 2);
            Canvas.SetTop(st, cabeza + Math.Sin(ang) * 2.5 * u - st.Height / 2);
        }
        honda.Centrar(SX(W.HondaX), SY(-36));   // por si tiembla
        // Ligas: de cada punta a la mascota mientras está en la resortera; si no, rectas de punta a punta.
        var pt = ArteJuegos.Puntas();
        double hl = SX(W.HondaX) - honda.Width / 2, ht = SY(-36) - honda.Height / 2;
        Point a = new Point(SX(W.HondaX - 16 + pt[0].X) - hl, SY(-32 + pt[0].Y) - ht), b = new Point(SX(W.HondaX - 16 + pt[1].X) - hl, SY(-32 + pt[1].Y) - ht);
        bool cargada = fase == Fase.Listo || fase == Fase.Jalando || fase == Fase.Fin || fase == Fase.Entre;
        Point c = cargada ? new Point(SX(px) - hl, SY(py + 4) - ht) : new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2 + u);
        Linea(ligaA, a, c); Linea(ligaB, b, c);
        // Puntitos de la trayectoria al jalar.
        bool ver = fase == Fase.Jalando && Math.Sqrt(jx * jx + jy * jy) >= 5;
        double vx = -jx / MundoR.Radio * W.VMax, vy = -jy / MundoR.Radio * W.VMax;
        for (int i = 0; i < puntitos.Count; i++)
        {
            var v = puntitos[i];
            double op = ver ? 1 - i * 0.12 : 0;
            if (v.Lienzo.Opacity != op) v.Lienzo.Opacity = op;
            if (!ver) continue;
            int k = (i + 1) * 4;
            v.Centrar(SX(W.HondaX + jx + vx * k), SY(W.HondaY + jy + vy * k + MundoR.G * k * (k + 1) / 2));
        }
        foreach (var p in piezas) PintarPieza(p);
        Marcador();
    }

    void Linea(System.Windows.Shapes.Line l, Point a, Point b)
    {
        if (l.X1 != a.X) l.X1 = a.X; if (l.Y1 != a.Y) l.Y1 = a.Y;
        if (l.X2 != b.X) l.X2 = b.X; if (l.Y2 != b.Y) l.Y2 = b.Y;
    }

    // Estados de cada pieza en pantalla: 0 en pie, 1 se rompe (polvo), 2 diana tirada, 3 se desvanece, 4 ya no está.
    void PintarPieza(VP v)
    {
        var p = v.P;
        if (v.Estado == 4) return;
        if (p.Fuera) { Quitar(v); return; }
        if (p.Rota && v.Estado == 0) { v.Estado = 1; v.T = 0; }
        if (p.Diana && p.Caida && v.Estado == 0) { v.Estado = 2; v.T = 0; }
        v.T++;
        double lado = (v.V.Width / u) - 2;
        if (v.Estado == 1)
        {
            v.V.Ver(ArteJuegos.Pieza(3), lado * u, lado * u, 0, false);
            double op = Math.Max(0, 1 - v.T / 12.0);
            if (v.V.Lienzo.Opacity != op) v.V.Lienzo.Opacity = op;
            if (v.T >= 12) Quitar(v);
        }
        else if (p.Diana)
        {
            v.V.Ver(ArteJuegos.Pieza(v.Estado >= 2 ? 2 : 1), 32 * u, 32 * u, 0, dir < 0);
            if (v.Globo != null && p.Caida && v.Globo.Visibility == Visibility.Visible) v.Globo.Visibility = Visibility.Collapsed;   // el globo revienta
            if (v.Estado == 2 && !p.Suelta && v.T > 40) { v.Estado = 3; v.T = 0; }
            if (v.Estado == 3) { double op = Math.Max(0, 1 - v.T / 15.0); if (v.V.Lienzo.Opacity != op) v.V.Lienzo.Opacity = op; if (v.T >= 15) { Quitar(v); return; } }
        }
        else if (p.Mat >= 4) v.V.Ver(ArteJuegos.Extra(p.Mat == 4 ? 0 : 1), 16 * u, 16 * u, p.Giro, dir < 0);
        else v.V.Ver(ArteJuegos.Bloque(p.Mat, (int)p.W0, (int)p.H0, p.Danio > 0), p.W0 * u, p.H0 * u, p.Giro, dir < 0);
        v.V.Centrar(SX(p.X), SY(p.Y));
    }

    // ---------------------------------------------------------------- efectos
    void Temblar(int tics, double fuerza)
    {
        if (fuerza <= 0) return;
        Temblores++;
        temblor = Math.Max(temblor, tics);
        fuerzaTemblor = Math.Max(fuerzaTemblor, fuerza);
    }

    // Lo que pasó en el mundo, a la vista: astillas del material, confeti de la diana, puntos que suben, explosión y temblor.
    void Mostrar(EvR ev)
    {
        int n = 0; Brush[] colores = null; double tam = 2, empuje = 1; string texto = null; Color colTexto = Colors.White; double fuente = 16; int sprite = -1;   // celda de resortera2.png: 4 explosión, 3 globo reventado
        switch (ev.Tipo)
        {
            case MundoR.ERompe:
                n = 9; colores = ArteJuegos.Astillas(ev.Mat); tam = ev.Mat == 1 ? 3 : 2;
                if (ev.Puntos > 0) texto = "+" + ev.Puntos;
                if (ev.Mat == 1) Temblar(5, 1.2); else if (ev.Mat == 0) Temblar(3, 0.6);
                if (fase == Fase.Vuelo) golpeFuerte = true;
                break;
            case MundoR.EDiana: n = 8; colores = ArteJuegos.Astillas(3); texto = "+500"; colTexto = Arte.Hex("FFE45C"); fuente = 18; Temblar(4, 0.8); break;
            case MundoR.EPuntos: texto = "+" + ev.Puntos; break;
            case MundoR.EExplota: n = 12; colores = ArteJuegos.Astillas(4); tam = 3; empuje = 1.5; sprite = 4; Temblar(12, 2.6); if (fase == Fase.Vuelo) golpeFuerte = true; break;
            case MundoR.EGolpe: Temblar(5, Math.Min(2, ev.Puntos / 110.0)); if (fase == Fase.Vuelo) golpeFuerte = true; return;
            case MundoR.EGlobo: n = 6; colores = ArteJuegos.Astillas(3); sprite = 3; break;
            case MundoR.EPolvo: n = 5; colores = ArteJuegos.Astillas(-1); empuje = 0.7; break;
        }
        if (n == 0 && texto == null) return;
        EfectosVistos++;
        var e = PedirEfecto();
        e.T = 0; e.Max = sprite == 4 ? 30 : 26; e.X = ev.X; e.Y = ev.Y; e.Sprite = sprite;
        e.V.Lienzo.Opacity = 1;
        for (int i = 0; i < e.Ps.Count; i++)
        {
            var p = e.Ps[i];
            if (i >= n) { if (p.E.Visibility != Visibility.Collapsed) p.E.Visibility = Visibility.Collapsed; continue; }
            double lado = (tam + (i % 3 == 0 ? 1 : 0)) * u;
            p.E.Width = p.E.Height = lado; p.E.Background = colores[i % colores.Length];
            p.X = (azar.NextDouble() * 2 - 1) * 3; p.Y = (azar.NextDouble() * 2 - 1) * 3;
            p.Vx = (azar.NextDouble() * 2 - 1) * 1.3 * empuje; p.Vy = -(0.8 + azar.NextDouble() * 2.0) * empuje;
            if (ev.Tipo == MundoR.EPolvo) { p.Vy *= 0.5; p.Vx *= 1.6; }
            p.E.Visibility = Visibility.Visible;
        }
        if (texto != null)
        {
            e.Texto.Child = Arte.Texto(texto, Math.Max(9, fuente * u / 3), colTexto);
            e.Texto.Visibility = Visibility.Visible; e.TextoY = -4;
        }
        else e.Texto.Visibility = Visibility.Collapsed;
        if (sprite >= 0) { e.V.Img.Source = ArteJuegos.Extra(sprite); e.V.Img.Visibility = Visibility.Visible; }
        else e.V.Img.Visibility = Visibility.Collapsed;
        PintarEfecto(e);
        e.V.AlFrente();
    }

    Efecto PedirEfecto()
    {
        foreach (var e in efectos) if (e.T >= e.Max) return e;
        if (efectos.Count < MaxEfectos)
        {
            var v = new VentanaR(LadoEfecto * u, LadoEfecto * u, true);
            v.Lienzo.IsHitTestVisible = false; v.Lienzo.Opacity = 0;
            var nuevo = new Efecto { V = v };
            for (int i = 0; i < 12; i++) { var b = new Border { IsHitTestVisible = false, Visibility = Visibility.Collapsed }; v.Lienzo.Children.Add(b); nuevo.Ps.Add(new Particula { E = b }); }
            nuevo.Texto = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 0x1B, 0x14, 0x26)), Padding = new Thickness(3, 0, 3, 0), CornerRadius = new CornerRadius(3), IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            v.Lienzo.Children.Add(nuevo.Texto);
            v.MouseRightButtonUp += (s, ev) => { ev.Handled = true; Terminar(true); };
            efectos.Add(nuevo);
            if (!SinVentanas) v.Show();
            return nuevo;
        }
        // Todas ocupadas: reusa la que va más adelantada.
        Efecto vieja = efectos[0];
        foreach (var e in efectos) if (e.T > vieja.T) vieja = e;
        return vieja;
    }

    void MoverEfectos()
    {
        foreach (var e in efectos)
        {
            if (e.T >= e.Max) continue;
            e.T++;
            foreach (var p in e.Ps)
            {
                if (p.E.Visibility != Visibility.Visible) continue;
                p.Vy += MundoR.G * 0.6; p.X += p.Vx; p.Y += p.Vy;
                if (e.Y + p.Y > 0) { p.Y = -e.Y; p.Vy = -p.Vy * 0.3; p.Vx *= 0.6; }   // rebotan en la barra
            }
            if (e.Texto.Visibility == Visibility.Visible) e.TextoY -= 0.9;
            double op = e.T > e.Max - 8 ? Math.Max(0, (e.Max - e.T) / 8.0) : 1;
            e.V.Lienzo.Opacity = op;
            if (e.T >= e.Max)
            {
                foreach (var p in e.Ps) p.E.Visibility = Visibility.Collapsed;
                e.Texto.Visibility = Visibility.Collapsed; e.Texto.Child = null;
                e.V.Img.Source = null;
                continue;
            }
            PintarEfecto(e);
        }
    }

    void PintarEfecto(Efecto e)
    {
        double c = LadoEfecto / 2 * u;
        foreach (var p in e.Ps)
        {
            if (p.E.Visibility != Visibility.Visible) continue;
            Canvas.SetLeft(p.E, c + (dir < 0 ? -p.X : p.X) * u - p.E.Width / 2);
            Canvas.SetTop(p.E, c + p.Y * u - p.E.Height / 2);
        }
        if (e.Texto.Visibility == Visibility.Visible)
        {
            e.Texto.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(e.Texto, c - e.Texto.DesiredSize.Width / 2);
            Canvas.SetTop(e.Texto, c + (e.TextoY - 10) * u - e.Texto.DesiredSize.Height / 2);
        }
        if (e.Sprite == 4)
        {
            // La explosión crece de golpe y se queda un momento.
            double lado = Math.Min(64, 26 + e.T * 7);
            e.V.Ver(ArteJuegos.Extra(e.T > 12 ? 5 : 4), lado * u, lado * u, 0, false);
        }
        else if (e.Sprite == 3 && e.T < 10) e.V.Ver(ArteJuegos.Extra(3), 32 * u, 32 * u, 0, dir < 0);   // el globo reventado (al doble: estalla), un momento
        else if (e.Sprite == 3 && e.V.Img.Visibility == Visibility.Visible) e.V.Img.Visibility = Visibility.Collapsed;
        e.V.Centrar(SX(e.X), SY(e.Y));
    }

    void Quitar(VP v) { if (v.Estado == 4) return; v.Estado = 4; if (!SinVentanas) v.V.Close(); }

    // Para las pruebas: cómo se ven los efectos a media animación (astillas de madera y de cristal, la diana con su +500,
    // la explosión del barril y el globo que revienta), uno junto al otro sobre un cielo. Usa un juego sin ventanas.
    public BitmapSource FotoEfectos(int tics)
    {
        var tipos = new[] { MundoR.ERompe, MundoR.ERompe, MundoR.EDiana, MundoR.EExplota, MundoR.EGlobo };
        var mats = new[] { 0, 2, 3, 4, 3 };
        var usados = new List<Efecto>();
        for (int i = 0; i < tipos.Length; i++)
        {
            Mostrar(new EvR { Tipo = tipos[i], Mat = mats[i], Puntos = i < 2 ? 50 : 0, X = 0, Y = -24 });
            foreach (var e in efectos) if (!usados.Contains(e) && e.T == 0) { usados.Add(e); break; }
        }
        for (int k = 0; k < tics; k++) MoverEfectos();
        // Y tu mascota mareada, con sus estrellitas.
        fase = Fase.Mareo; golpeFuerte = true; tFase = tics * 3;
        Dibujar();
        double lado = LadoEfecto * u;
        int celdas = usados.Count + 1;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Arte.Hex("2E3A58"), Arte.Hex("4A6688"), 90), null, new Rect(0, 0, lado * celdas, lado));
            for (int i = 0; i < celdas; i++)
            {
                var l = i < usados.Count ? usados[i].V.Lienzo : yo.Lienzo;
                double w = i < usados.Count ? lado : yo.Width, h = i < usados.Count ? lado : yo.Height;
                l.Measure(new Size(w, h)); l.Arrange(new Rect(0, 0, w, h)); l.UpdateLayout();
                var r = new RenderTargetBitmap((int)w, (int)h, 96, 96, PixelFormats.Pbgra32); r.Render(l);
                dc.DrawImage(r, new Rect(i * lado + (lado - w) / 2, (lado - h) / 2, w, h));
            }
        }
        var rtb = new RenderTargetBitmap((int)(lado * celdas), (int)lado, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        return rtb;
    }

    // ---------------------------------------------------------------- marcador
    void CrearHud()
    {
        hud = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true,
            ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.WidthAndHeight, Title = "Pixbeast · Resortera", Opacity = Mascota.Midiendo ? 0.03 : 1,
            ShowActivated = !Mascota.Midiendo
        };
        if (Mascota.Midiendo) hud.SourceInitialized += (s, e) => Win.Atravesable(hud);
        hud.Content = Marco(m.D.Nombre, out txtNivel, out txtPuntos, out txtRecord, out aviso, iconosTiros, out btnOtra, OtraVez, () => Terminar(true));
        hud.KeyDown += (s, e) => { if (e.Key == Key.Escape) Terminar(true); e.Handled = true; };
        hud.MouseRightButtonUp += (s, e) => { e.Handled = true; Terminar(true); };
        hud.Closed += (s, e) => { if (!Terminada) Terminar(true); };
        hud.Loaded += (s, e) =>
        {
            hud.Left = wa.Left + (wa.Width - hud.ActualWidth) / 2; hud.Top = wa.Top + 12;
            if (!Mascota.Midiendo) hud.Activate();
        };
    }

    // El marcador (también lo usa la vista previa de la prueba).
    public static UIElement Marco(string nombre, out TextBlock nivel, out TextBlock puntos, out TextBlock record, out TextBlock aviso, List<Image> tiros, out Border otra, Action alOtra, Action alSalir)
    {
        var sp = new StackPanel { MinWidth = 300 };
        var cab = new DockPanel { Margin = new Thickness(0, 0, 0, 4), Background = Brushes.Transparent };
        nivel = Arte.Texto("NIVEL 1", 13, Arte.Hex("FFE45C")); nivel.VerticalAlignment = VerticalAlignment.Center; nivel.Margin = new Thickness(14, 0, 0, 0);
        DockPanel.SetDock(nivel, Dock.Right); cab.Children.Add(nivel);
        var tit = new StackPanel { Orientation = Orientation.Horizontal };
        var ic = Arte.Imagen(Arte.Icono(Arte.IPelota), 1); ic.Margin = new Thickness(0, 0, 6, 0); ic.VerticalAlignment = VerticalAlignment.Center;
        tit.Children.Add(ic); tit.Children.Add(Arte.Texto("RESORTERA · " + nombre.ToUpper(), 14, Colors.White));
        cab.Children.Add(tit);
        cab.MouseLeftButtonDown += (s, e) => { try { Window.GetWindow(cab).DragMove(); } catch { } };
        sp.Children.Add(cab);

        var fila = new DockPanel();
        var der = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        record = Arte.Texto("REC " + Ajustes.RecordResortera.ToString("00000"), 12, Arte.Hex("FFE45C")); record.Margin = new Thickness(0, 0, 12, 0); record.VerticalAlignment = VerticalAlignment.Center;
        puntos = Arte.Texto("00000", 15, Colors.White);
        der.Children.Add(record); der.Children.Add(puntos);
        DockPanel.SetDock(der, Dock.Right); fila.Children.Add(der);
        var izq = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        izq.Children.Add(new TextBlock { Text = "TIROS ", FontFamily = Arte.Fuente, FontSize = 12, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Arte.Hex("BFC8FF")), VerticalAlignment = VerticalAlignment.Center });
        for (int i = 0; i < 3; i++) { var t = Arte.Imagen(Arte.Icono(Arte.IPelota), 1); t.Margin = new Thickness(0, 0, 3, 0); tiros.Add(t); izq.Children.Add(t); }
        fila.Children.Add(izq);
        sp.Children.Add(fila);

        aviso = Arte.Texto("", 13, Colors.White); aviso.Margin = new Thickness(0, 6, 0, 0); aviso.TextAlignment = TextAlignment.Center; aviso.Visibility = Visibility.Collapsed;
        sp.Children.Add(aviso);
        var botones = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        otra = Boton("OTRA VEZ", alOtra); otra.Visibility = Visibility.Collapsed;
        botones.Children.Add(otra); botones.Children.Add(Boton("SALIR", alSalir));
        sp.Children.Add(botones);
        var pie = Arte.Texto("Jala a tu Pixbeast hacia atrás y suéltala\nESC o clic derecho: salir", 11, Arte.Hex("BFC8FF"));
        pie.Margin = new Thickness(0, 6, 0, 0); pie.TextAlignment = TextAlignment.Center;
        sp.Children.Add(pie);
        return Arte.Caja(sp);
    }

    static Border Boton(string texto, Action accion)
    {
        var b = new Border { Background = new SolidColorBrush(Arte.Hex("3E56D6")), BorderBrush = new SolidColorBrush(Arte.Hex("E8ECFF")), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3), Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(4, 6, 4, 0), Cursor = Cursors.Hand, Child = Arte.Texto(texto, 12, Colors.White) };
        b.MouseEnter += (s, e) => b.Background = new SolidColorBrush(Arte.Hex("5A72F0"));
        b.MouseLeave += (s, e) => b.Background = new SolidColorBrush(Arte.Hex("3E56D6"));
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (accion != null) accion(); };
        return b;
    }

    int ultNivel = -1, ultTotal = -1, ultTiros = -1;
    void Marcador()
    {
        if (txtNivel == null) return;
        if (Nivel == ultNivel && Total == ultTotal && Tiros == ultTiros) return;
        ultNivel = Nivel; ultTotal = Total; ultTiros = Tiros;
        txtNivel.Text = "NIVEL " + Nivel;
        txtPuntos.Text = Total.ToString("00000");
        int rec = Math.Max(Ajustes.RecordResortera, Math.Max(Mejor, Total));
        txtRecord.Text = "REC " + rec.ToString("00000");
        for (int i = 0; i < iconosTiros.Count; i++) iconosTiros[i].Opacity = i < Tiros ? 1 : 0.25;
    }

    void Avisar(string texto)
    {
        if (aviso == null) return;
        aviso.Text = texto;
        aviso.Visibility = texto == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    // ---------------------------------------------------------------- foto del mundo (pruebas y capturas)
    // escala = píxeles de la foto por píxel del mundo; alto = cuántos píxeles del mundo se ven sobre el suelo.
    public static BitmapSource Foto(MundoR w, string especie, double petX, double petY, int cuadro, double escala, double alto, double jx, double jy)
    {
        var dv = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(dv, BitmapScalingMode.NearestNeighbor);
        double ancho = w.Ancho;
        Func<double, double> X = wx => wx * escala;
        Func<double, double> Y = wy => (alto + wy) * escala;
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(Arte.Hex("2B3A55"), Arte.Hex("4A6A8A"), 90), null, new Rect(0, 0, ancho * escala, alto * escala));
            dc.DrawRectangle(new SolidColorBrush(Arte.Hex("1C1C24")), null, new Rect(0, alto * escala, ancho * escala, 12 * escala));
            // Resortera y ligas.
            dc.DrawImage(ArteJuegos.Pieza(0), new Rect(X(w.HondaX - 16), Y(-32), 32 * escala, 32 * escala));
            var pt = ArteJuegos.Puntas();
            var liga = new Pen(new SolidColorBrush(Arte.Hex("4A2A14")), Math.Max(2, escala * 1.3));
            Point a = new Point(X(w.HondaX - 16 + pt[0].X), Y(-32 + pt[0].Y)), b = new Point(X(w.HondaX - 16 + pt[1].X), Y(-32 + pt[1].Y));
            bool cargada = Math.Abs(petX - w.HondaX) <= MundoR.Radio + 1 && Math.Abs(petY - w.HondaY) <= MundoR.Radio + 1;
            var centro = cargada ? new Point(X(petX), Y(petY + 4)) : new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2 + escala);
            dc.DrawLine(liga, a, centro);
            dc.DrawLine(liga, b, centro);
            // Puntitos de la trayectoria.
            if (jx != 0 || jy != 0)
            {
                double vx = -jx / MundoR.Radio * w.VMax, vy = -jy / MundoR.Radio * w.VMax;
                for (int i = 1; i <= 6; i++) { int k = i * 4; dc.DrawEllipse(Brushes.White, new Pen(new SolidColorBrush(Arte.K), 1), new Point(X(w.HondaX + jx + vx * k), Y(w.HondaY + jy + vy * k + MundoR.G * k * (k + 1) / 2)), 1.3 * escala, 1.3 * escala); }
            }
            foreach (var p in w.Piezas)
            {
                if (p.Rota || p.Fuera) continue;
                if (p.Diana)
                {
                    if (p.Vuela) dc.DrawImage(ArteJuegos.Extra(2), new Rect(X(p.X - 8), Y(p.Y - 16 - 13), 16 * escala, 16 * escala));
                    dc.DrawImage(ArteJuegos.Pieza(p.Caida ? 2 : 1), new Rect(X(p.X - 16), Y(p.Y - 16), 32 * escala, 32 * escala));
                    continue;
                }
                dc.PushTransform(new RotateTransform((p.Giro % 4) * 90, X(p.X), Y(p.Y)));
                if (p.Mat >= 4) dc.DrawImage(ArteJuegos.Extra(p.Mat == 4 ? 0 : 1), new Rect(X(p.X - 8), Y(p.Y - 8), 16 * escala, 16 * escala));
                else dc.DrawImage(ArteJuegos.Bloque(p.Mat, (int)p.W0, (int)p.H0, p.Danio > 0), new Rect(X(p.X - p.W0 / 2), Y(p.Y - p.H0 / 2), p.W0 * escala, p.H0 * escala));
                dc.Pop();
            }
            dc.DrawImage(Arte.Cuadro(especie, cuadro, 0), new Rect(X(petX - 16), Y(petY - 5 - 16), 32 * escala, 32 * escala));
        }
        var r = new RenderTargetBitmap((int)Math.Ceiling(ancho * escala), (int)Math.Ceiling((alto + 12) * escala), 96, 96, PixelFormats.Pbgra32);
        r.Render(dv); r.Freeze();
        return r;
    }
}

// ======================================================================= VUELO (minijuego en su ventana)
// Tu Pixbeast vuela entre columnas de roca flotante: ESPACIO, ↑ o clic para aletear. Cada columna que pasas da 1 punto
// y la galleta que sale en algunos huecos da 5. El hueco se cierra poco a poco y todo va un poco más rápido.
// El paisaje depende de su elemento: brasa (volcanes al atardecer), marea (mar), bosque y tormenta (con relámpagos).
class Vuelo : Window
{
    const int U = 2, AnchoJ = 240, AltoJ = 160, Piso = 148, PX = 56, AnchoCol = 24;
    const double Gravedad = 0.36, Aleteo = -4.4, Techo = 12, CaidaMax = 6.5;
    readonly Mascota m; readonly string id; readonly bool hojaVuelo, hojaAcciones;
    readonly int tema; readonly bool noche;
    readonly double s;                                   // DIP por píxel del juego
    readonly Canvas juego = new Canvas(), lejos = new Canvas(), techo = new Canvas();
    readonly Image yo;
    readonly Border destello;
    readonly TextBlock txtPuntos, txtRecord, aviso;
    readonly DispatcherTimer reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
    readonly Random rnd = new Random();
    class Col
    {
        public Canvas C; public double X, Centro, Hueco, Ancho = AnchoCol; public bool Pasada; public Image Galleta; public readonly List<Rect> Partes = new List<Rect>();
        public bool Mueve; public double Base, Amp, Fase, Dy;                  // desde la columna 8: el hueco sube y baja
        public double Viento; public readonly List<Border> Rayas = new List<Border>(); public readonly List<double> RayasY = new List<double>();   // desde la 14
        public bool Nube, RayoActivo; public double NubeY; public int Ciclo; public Image NubeImg; public UIElement Rayo, Aviso;              // desde la 20
    }
    readonly List<Col> cols = new List<Col>();
    const double Ola = 2 * Math.PI / 130, ZonaViento = 40;
    const int CicloRayo = 75, AvisoRayo = 50, RayoDesde = 65;
    int creadas; double topeNube; string choqueCon = "";
    // Efectos: bocanadas, chispas, polvo, el +5 que sube, estrellitas de mareo, el aviso de récord y el temblor de la ventana.
    class Chispa { public Border E; public double X, Y, Vx, Vy, Peso; public int Vida, Max; }
    readonly List<Chispa> chispas = new List<Chispa>();
    const int MaxChispas = 24;
    readonly Dictionary<string, Brush> pinceles = new Dictionary<string, Brush>();
    readonly Border flotanteCaja, banner; readonly TextBlock flotante;
    double flotX, flotY; int flotVida, bannerHasta; bool avisoRecord, enSuelo;
    readonly List<Image> estrellas = new List<Image>();
    int sacudir; double baseLeft, baseTop;
    public int Bocanadas, Chispazos, Moviles, Vientos, Nubes, Rayos, AvisosRecord, Polvos, Sacudidas;
    public bool RayoFijo;                                // pruebas: el rayo no se apaga
    public bool EstrellasVisibles { get { return estrellas.Count > 0 && estrellas[0].Visibility == Visibility.Visible; } }
    public bool BannerVisible { get { return banner.Visibility == Visibility.Visible; } }
    public bool RayoVisible { get { foreach (var o in cols) if (o.RayoActivo) return true; return false; } }
    public int Elementos { get { return juego.Children.Count; } }
    public bool EnViento { get { return VientoEn(Caja()) != 0; } }
    readonly ImageBrush cuerpo;
    readonly BitmapSource tapa; readonly int tapaX, tapaAncho, tapaAlto;
    double y = 70, vy, vel = 1.7, dist, proxima, ultimoCentro = 80;
    bool enJuego, perdio, pedido;
    int t, tPerdio, puntos, columnas, vuelos, mejorSesion, totalSesion, destelloHasta = -99, proxDestello = 120;
    public bool Auto;                                    // vuela sola (pruebas y --medir)
    public bool Seguir;                                  // en --medir: al caer vuelve a empezar sola
    public int Muertes, Pasadas, Galletas;
    public string UltimoChoque = "";
    public int Puntos { get { return puntos; } }
    public bool EnJuego { get { return enJuego; } }

    // Colores por tema: brasa, marea, bosque, tormenta.
    static readonly string[][] Cielo = { new[] { "FF9A5A", "FFD9A0", "2A0F1E", "6B2A2A" }, new[] { "3FA9D9", "BFF0FF", "0A1E3A", "1E4A7A" },
                                         new[] { "6FC3E8", "D6F5D0", "0F2A1E", "2A5A3A" }, new[] { "4A4F7A", "9AA0C8", "141432", "2E2E5A" } };
    static readonly string[] Lejos = { "8A3A3A", "2F7FA8", "3F8F5A", "5A5F8A" }, LejosNoche = { "3A1420", "0E2A4A", "183A28", "22224A" };
    static readonly string[] Suelo = { "3A2A2E", "E8D29A", "6B4A2A", "2E2E5A" }, Orilla = { "FF7A2F", "F4E6B8", "5CBF4A", "8F7BFF" };

    public Vuelo(Mascota mascota)
    {
        m = mascota; id = m.D.Id;
        hojaVuelo = Arte.Tiene(id + "_vuelo"); hojaAcciones = Arte.Tiene(id + "_acciones");
        string linea = m.D.Esp.Linea;
        tema = linea == "marea" ? 1 : linea == "bosque" ? 2 : linea == "tormenta" ? 3 : 0;
        noche = DateTime.Now.Hour >= 20 || DateTime.Now.Hour < 7;
        s = Arte.Px(U);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        Title = "Pixbeast · Vuelo";
        if (Mascota.Midiendo) { Opacity = 0.03; ShowActivated = false; SourceInitialized += (sd, ev) => Win.Atravesable(this); }

        // Columnas: el cuerpo repite la textura de su tema; la tapa sale de la fila de abajo de vuelo.png.
        var tex = Arte.Recorte("vuelo", tema * 32 + 4, 0, AnchoCol, 32, Arte.Crudo);
        cuerpo = new ImageBrush(tex) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, AnchoCol * s, 32 * s), Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(cuerpo, BitmapScalingMode.NearestNeighbor);
        cuerpo.Freeze();
        var px = Arte.Pixeles("vuelo", tema * 32, 32, 32, 32);
        int x0 = 32, y0 = 32, x1 = -1, y1 = -1;
        for (int j = 0; j < 32; j++) for (int i = 0; i < 32; i++)
            if (((px[j * 32 + i] >> 24) & 0xFF) > 0) { x0 = Math.Min(x0, i); y0 = Math.Min(y0, j); x1 = Math.Max(x1, i); y1 = Math.Max(y1, j); }
        if (x1 >= 0 && y1 - y0 < 16) { tapaX = x0; tapaAncho = x1 - x0 + 1; tapaAlto = y1 - y0 + 1; tapa = Arte.Recorte("vuelo", tema * 32 + x0, 32 + y0, tapaAncho, tapaAlto, 0); }

        juego.Width = AnchoJ * s; juego.Height = AltoJ * s; juego.ClipToBounds = true;
        var c = Cielo[tema];
        juego.Background = new LinearGradientBrush(Arte.Hex(noche ? c[2] : c[0]), Arte.Hex(noche ? c[3] : c[1]), 90);
        if (noche) for (int i = 0; i < 18; i++) Poner(Cuadro(1, 1, "FFF6C8"), rnd.Next(AnchoJ), rnd.Next(Piso - 50));
        // Paisaje lejano: dos tramos iguales, uno tras otro, que se recorren despacio.
        for (int k = 0; k < 2; k++)
        {
            var p = Silueta(tema, noche ? LejosNoche[tema] : Lejos[tema]);
            Canvas.SetLeft(p, k * AnchoJ * s); lejos.Children.Add(p);
            if (tema == 3) { var nube = Nubarron(noche ? "0C0C22" : "3A3E62"); Canvas.SetLeft(nube, k * AnchoJ * s); techo.Children.Add(nube); }
        }
        juego.Children.Add(lejos);
        if (tema == 1) Poner(Cuadro(AnchoJ, 6, noche ? "0F3560" : "2A8FC0"), 0, Piso - 6);   // el mar al fondo
        juego.Children.Add(techo);

        yo = Arte.Imagen(Cuadro(7), U); yo.IsHitTestVisible = false; juego.Children.Add(yo);
        Poner(Cuadro(AnchoJ, AltoJ - Piso, Suelo[tema]), 0, Piso);
        Poner(Cuadro(AnchoJ, 2, Orilla[tema]), 0, Piso);
        for (int i = 0; i < 3; i++)
        {
            var st = new Image { Source = Arte.Objeto(Arte.OEstrellita), Width = 8 * s, Height = 8 * s, Stretch = Stretch.Fill, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
            Arte.Escalar(st); juego.Children.Add(st); estrellas.Add(st);
        }
        flotante = Arte.Texto("+5", 13, Arte.Hex("FFE45C"));
        flotanteCaja = new Border { Background = new SolidColorBrush(Color.FromArgb(190, 0x1B, 0x14, 0x26)), Padding = new Thickness(3, 0, 3, 0), CornerRadius = new CornerRadius(3), Child = flotante, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        juego.Children.Add(flotanteCaja);
        destello = new Border { Width = juego.Width, Height = juego.Height, Background = Brushes.White, Opacity = 0, IsHitTestVisible = false };
        juego.Children.Add(destello);

        txtPuntos = Arte.Texto("00000", 15, Colors.White);
        txtRecord = Arte.Texto("REC " + Ajustes.RecordVuelo.ToString("00000"), 12, Arte.Hex("FFE45C"));
        aviso = Arte.Texto("", 13, Colors.White); aviso.TextAlignment = TextAlignment.Center;
        var avisoCaja = new Border { Background = new SolidColorBrush(Color.FromArgb(190, 0x10, 0x18, 0x48)), Padding = new Thickness(8, 4, 8, 4), CornerRadius = new CornerRadius(3), Child = aviso, IsHitTestVisible = false };
        avisoCaja.Loaded += (sd, ev) => Canvas.SetLeft(avisoCaja, (juego.Width - avisoCaja.ActualWidth) / 2);
        aviso.SizeChanged += (sd, ev) => Canvas.SetLeft(avisoCaja, (juego.Width - avisoCaja.ActualWidth) / 2);
        Canvas.SetLeft(avisoCaja, AnchoJ * s / 4); Canvas.SetTop(avisoCaja, 30 * s);
        juego.Children.Add(avisoCaja);
        // A media partida, al pasar tu récord: un aviso arriba que no tapa el camino.
        banner = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 0x1B, 0x14, 0x26)), Padding = new Thickness(6, 1, 6, 1), CornerRadius = new CornerRadius(3), IsHitTestVisible = false, Visibility = Visibility.Collapsed, Child = Arte.Texto("¡NUEVO RÉCORD!", 14, Arte.Hex("FFE45C")) };
        banner.SizeChanged += (sd, ev) => Canvas.SetLeft(banner, (juego.Width - banner.ActualWidth) / 2);
        Canvas.SetLeft(banner, AnchoJ * s / 3); Canvas.SetTop(banner, 2 * s);
        juego.Children.Add(banner);

        var cab = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.Transparent };
        var der = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        txtRecord.Margin = new Thickness(0, 0, 14, 0); txtRecord.VerticalAlignment = VerticalAlignment.Center;
        der.Children.Add(txtRecord); der.Children.Add(txtPuntos);
        DockPanel.SetDock(der, Dock.Right); cab.Children.Add(der);
        var tit = new StackPanel { Orientation = Orientation.Horizontal };
        var ic = Arte.Imagen(Arte.Icono(Arte.IBrillo), 1); ic.Margin = new Thickness(0, 0, 6, 0); ic.VerticalAlignment = VerticalAlignment.Center;
        tit.Children.Add(ic); tit.Children.Add(Arte.Texto("VUELO · " + m.D.Nombre.ToUpper(), 14, Colors.White));
        cab.Children.Add(tit);
        cab.MouseLeftButtonDown += (sd, ev) => { try { DragMove(); } catch { } };   // se arrastra del título
        var pie = Arte.Texto("ESPACIO / ↑ / CLIC aletear   ESC salir", 11, Arte.Hex("BFC8FF"));
        pie.Margin = new Thickness(0, 6, 0, 0);
        var sp = new StackPanel();
        sp.Children.Add(cab);
        sp.Children.Add(new Border { BorderBrush = new SolidColorBrush(Arte.K), BorderThickness = new Thickness(2), Child = juego });
        sp.Children.Add(pie);
        Content = Arte.Caja(sp);

        juego.MouseLeftButtonDown += (sd, ev) => Tocar();
        KeyDown += (sd, ev) =>
        {
            if (ev.Key == Key.Escape) Close();
            else if (ev.Key == Key.Space || ev.Key == Key.Up || ev.Key == Key.W) Tocar();
            ev.Handled = true;
        };
        Loaded += (sd, ev) =>
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Left + (wa.Width - ActualWidth) / 2; Top = Math.Max(wa.Top, wa.Bottom - ActualHeight - 190);
            if (!Mascota.Midiendo) { Activate(); Focus(); }
        };
        Closed += (sd, ev) =>
        {
            reloj.Stop();
            Contar();
            m.TrasVuelo(vuelos, mejorSesion, totalSesion);
        };
        reloj.Tick += (sd, ev) => Paso();
        Esperar();
        Dibujar();
    }

    public void Iniciar() { reloj.Start(); }

    // ---------------------------------------------------------------- piezas de dibujo
    FrameworkElement Cuadro(double w, double h, string col) { return new Border { Width = w * s, Height = h * s, Background = new SolidColorBrush(Arte.Hex(col)), IsHitTestVisible = false }; }
    void Poner(FrameworkElement e, double gx, double gy) { Canvas.SetLeft(e, gx * s); Canvas.SetTop(e, gy * s); juego.Children.Add(e); }

    // Perfil del paisaje lejano (se repite cada AnchoJ): volcanes, islas, pinos o lomas bajo la tormenta.
    UIElement Silueta(int tem, string col)
    {
        var pg = new System.Windows.Shapes.Polygon { Fill = new SolidColorBrush(Arte.Hex(col)), IsHitTestVisible = false };
        pg.Points.Add(new Point(0, Piso * s));
        for (int x = 0; x <= AnchoJ; x += 2)
        {
            double a;
            if (tem == 0) a = 6 + Math.Min(40, Math.Max(0, 52 - Math.Abs(x - 60) * 1.1)) + Math.Min(28, Math.Max(0, 38 - Math.Abs(x - 180) * 0.9));
            else if (tem == 1) a = 6 + 14 * Math.Max(0, 1 - Math.Pow((x - 50) / 36.0, 2)) + 22 * Math.Max(0, 1 - Math.Pow((x - 170) / 40.0, 2));
            else if (tem == 2) a = 14 + ((x / 12) % 4) * 4 + (12 - Math.Abs(x % 12 - 6) * 2);
            else a = 8 + 10 * Math.Pow(Math.Sin(x / (double)AnchoJ * Math.PI * 3), 2);
            pg.Points.Add(new Point(x * s, (Piso - a) * s));
        }
        pg.Points.Add(new Point(AnchoJ * s, Piso * s));
        RenderOptions.SetEdgeMode(pg, EdgeMode.Aliased);
        return pg;
    }

    // Nubarrones colgando del techo (solo en tormenta).
    UIElement Nubarron(string col)
    {
        var pg = new System.Windows.Shapes.Polygon { Fill = new SolidColorBrush(Arte.Hex(col)), IsHitTestVisible = false };
        pg.Points.Add(new Point(0, 0));
        for (int x = 0; x <= AnchoJ; x += 2) pg.Points.Add(new Point(x * s, (5 + 6 * Math.Abs(Math.Sin(x / (double)AnchoJ * Math.PI * 4))) * s));
        pg.Points.Add(new Point(AnchoJ * s, 0));
        RenderOptions.SetEdgeMode(pg, EdgeMode.Aliased);
        pg.Opacity = 0.9;
        return pg;
    }

    // Cuadro de la voladora: 0 planear, 1 aletear, 3 en picada, 4 golpe, 7 flotar esperando.
    BitmapSource Cuadro(int que)
    {
        if (que == 4) return Arte.Cuadro(id, 6, 0);
        if (hojaVuelo)
        {
            int c = que == 1 ? (t / 2) % 4 : que == 3 ? 5 : que == 7 ? 7 : 4;
            return Arte.Recorte(id + "_vuelo", c * 32, 0, 32, 32, 0);
        }
        // Sin hoja de vuelo: brinca y se encoge, como si aleteara.
        if (que == 1) return (t / 3) % 2 == 0 ? (hojaAcciones ? Arte.Recorte(id + "_acciones", 96, 0, 32, 32, 0) : Arte.Cuadro(id, 5, 0)) : Arte.Cuadro(id, 1, 0);
        if (que == 3) return hojaAcciones ? Arte.Recorte(id + "_acciones", 96, 0, 32, 32, 0) : Arte.Cuadro(id, 5, 0);
        return Arte.Cuadro(id, que == 7 ? (t / 8) % 2 : 0, 0);
    }

    // Un par de columnas con su hueco. Partes = rectángulos de choque, relativos a la orilla izquierda de la columna
    // (en las que se mueven, con el hueco en su lugar de en medio). Desde la columna 8 algunas suben y bajan, desde la 14
    // algunas traen una ráfaga de viento y desde la 20 a veces les sigue una nube de tormenta con su rayo.
    void NuevaCol()
    {
        int n = creadas++;
        bool tope = topeNube > 0;
        bool mueve = n >= 7 && !tope && rnd.Next(100) < 40;
        double amp = mueve ? 10 : 0;
        double hueco = Math.Max(58, 80 - columnas * 0.5) + (mueve ? 8 : 0);
        double min = 18 + hueco / 2 + amp, max = Piso - 12 - hueco / 2 - amp;
        if (tope) { min = Math.Max(min, topeNube - 40); max = Math.Max(min, Math.Min(max, topeNube - 15)); }   // tras la nube, a su altura
        topeNube = 0;
        double centro = Math.Max(min, Math.Min(max, ultimoCentro + rnd.Next(-32, 33)));
        ultimoCentro = centro;
        double arriba = Math.Round(centro - hueco / 2), abajo = Math.Round(centro + hueco / 2);
        var o = new Col { X = AnchoJ + 4, Centro = centro, Hueco = hueco, C = new Canvas { IsHitTestVisible = false } };
        if (mueve) { o.Mueve = true; o.Base = centro; o.Amp = amp; o.Fase = rnd.NextDouble() * 2 * Math.PI; Moviles++; }
        // Las que se mueven son más largas por los dos lados, para que no se despeguen del techo ni del piso.
        double ext = mueve ? 20 : 0;
        // Arriba: cuerpo desde el techo y la tapa volteada justo encima del hueco.
        Cuerpo(o.C, -ext, arriba - tapaAlto + 1 + ext);
        o.Partes.Add(new Rect(0, -40, AnchoCol, arriba + 40));
        // Abajo: tapa sobre el hueco y cuerpo hasta el piso.
        Cuerpo(o.C, abajo + tapaAlto - 1, Piso + ext - (abajo + tapaAlto - 1));
        o.Partes.Add(new Rect(0, abajo, AnchoCol, Piso + ext - abajo));
        if (tapa != null)
        {
            double dx = (AnchoCol - tapaAncho) / 2.0;
            var ta = Arte.Imagen(tapa, U); ta.RenderTransformOrigin = new Point(0.5, 0.5); ta.RenderTransform = new ScaleTransform(1, -1);
            Canvas.SetLeft(ta, Math.Round(dx) * s); Canvas.SetTop(ta, (arriba - tapaAlto) * s); o.C.Children.Add(ta);
            var tb = Arte.Imagen(tapa, U);
            Canvas.SetLeft(tb, Math.Round(dx) * s); Canvas.SetTop(tb, abajo * s); o.C.Children.Add(tb);
            o.Partes.Add(new Rect(Math.Round(dx) + 1, arriba - tapaAlto, tapaAncho - 2, tapaAlto));
            o.Partes.Add(new Rect(Math.Round(dx) + 1, abajo, tapaAncho - 2, tapaAlto));
        }
        // A veces una galleta en medio del hueco.
        if (rnd.Next(100) < 30)
        {
            o.Galleta = Arte.Imagen(Arte.Objeto(Arte.OGalleta), U); o.Galleta.IsHitTestVisible = false;
            Canvas.SetLeft(o.Galleta, (AnchoCol / 2 - 8) * s); Canvas.SetTop(o.Galleta, (centro - 8) * s);
            o.C.Children.Add(o.Galleta);
        }
        // Ráfaga: rayitas que suben o bajan antes de la columna; empuja todo el rato que vas por ahí.
        if (n >= 13 && !mueve && !tope && rnd.Next(100) < 35)   // nunca justo tras una nube: serían dos sustos seguidos
        {
            o.Viento = rnd.Next(2) == 0 ? -0.08 : 0.08; Vientos++;
            for (int i = 0; i < 8; i++)
            {
                var b = new Border { Width = s, Height = (6 + rnd.Next(5)) * s, Background = Brushes.White, Opacity = 0.5, IsHitTestVisible = false };
                Canvas.SetLeft(b, Math.Round(-ZonaViento + 2 + rnd.NextDouble() * (ZonaViento - 8)) * s);
                o.C.Children.Add(b); o.Rayas.Add(b); o.RayasY.Add(Techo + rnd.NextDouble() * (Piso - 8 - Techo));
            }
        }
        juego.Children.Insert(juego.Children.IndexOf(yo), o.C);
        cols.Add(o);
        // Nube de tormenta en el claro que sigue: por arriba siempre se pasa; por abajo, solo si no está cayendo su rayo.
        if (n >= 19 && o.Viento == 0 && centro <= 92 && rnd.Next(100) < 35) { NuevaNube(o.X + AnchoCol + 24, Math.Min(114, centro + 22 + rnd.Next(10))); proxima += 30; }
    }

    void NuevaNube(double x, double nubeY)
    {
        var o = new Col { X = x, Ancho = 32, Nube = true, NubeY = nubeY, Pasada = true, Ciclo = rnd.Next(AvisoRayo), C = new Canvas { IsHitTestVisible = false } };
        o.Partes.Add(new Rect(2, nubeY + 2, 28, 10));
        // El rayo: zigzag del fondo de la nube hasta el piso, con un brillo morado alrededor.
        var puntos = new PointCollection();
        double yy = nubeY + 12; bool lado = false;
        puntos.Add(new Point(16 * s, yy * s));
        while (yy < Piso) { yy = Math.Min(Piso, yy + 9); lado = !lado; puntos.Add(new Point((16 + (yy >= Piso ? 0 : lado ? 3 : -3)) * s, yy * s)); }
        var rayo = new Canvas { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        rayo.Children.Add(new System.Windows.Shapes.Polyline { Points = puntos, Stroke = new SolidColorBrush(Arte.Hex("8F7BFF")), StrokeThickness = 4 * s, Opacity = 0.6, StrokeLineJoin = PenLineJoin.Miter });
        rayo.Children.Add(new System.Windows.Shapes.Polyline { Points = puntos, Stroke = new SolidColorBrush(Arte.Hex("FFF6A0")), StrokeThickness = 2 * s, StrokeLineJoin = PenLineJoin.Miter });
        // Aviso: el mismo camino, delgadito y tenue, antes de que caiga.
        var aviso = new System.Windows.Shapes.Polyline { Points = puntos, Stroke = new SolidColorBrush(Arte.Hex("FFF6A0")), StrokeThickness = s * 0.6, Opacity = 0.45, IsHitTestVisible = false, Visibility = Visibility.Collapsed, StrokeDashArray = new DoubleCollection { 2, 2 } };
        o.C.Children.Add(aviso); o.C.Children.Add(rayo);
        o.NubeImg = new Image { Source = ArteJuegos.Nube(), Width = 32 * s, Height = 14 * s, Stretch = Stretch.Fill, IsHitTestVisible = false };
        Arte.Escalar(o.NubeImg); Canvas.SetTop(o.NubeImg, nubeY * s);
        o.C.Children.Add(o.NubeImg);
        o.Rayo = rayo; o.Aviso = aviso;
        juego.Children.Insert(juego.Children.IndexOf(yo), o.C);
        cols.Add(o); Nubes++;
        topeNube = nubeY;
    }

    void Cuerpo(Canvas c, double top, double alto)
    {
        if (alto <= 0) return;
        var r = new System.Windows.Shapes.Rectangle { Width = AnchoCol * s, Height = alto * s, Fill = cuerpo, Stroke = new SolidColorBrush(Arte.K), StrokeThickness = s, IsHitTestVisible = false };
        RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.NearestNeighbor);
        Canvas.SetLeft(r, 0); Canvas.SetTop(r, top * s);
        c.Children.Add(r);
    }

    // ---------------------------------------------------------------- juego
    void Esperar()
    {
        enJuego = false; perdio = false;
        aviso.Text = "ESPACIO o CLIC para volar";
        ((FrameworkElement)aviso.Parent).Visibility = Visibility.Visible;
    }

    public void Tocar()
    {
        // Tras caer espera un momento, para que no vuelva a empezar sin querer.
        if (!enJuego) { if (!perdio || t >= tPerdio + 12) { Empezar(); pedido = true; } return; }
        pedido = true;
    }

    public void Empezar()
    {
        foreach (var o in cols) juego.Children.Remove(o.C);
        cols.Clear();
        y = 70; vy = 0; dist = 0; puntos = 0; columnas = 0; proxima = 70; vel = 1.7; ultimoCentro = 80;
        creadas = 0; topeNube = 0; avisoRecord = false; bannerHasta = 0; enSuelo = false;
        banner.Visibility = Visibility.Collapsed;
        foreach (var st in estrellas) st.Visibility = Visibility.Collapsed;
        enJuego = true; perdio = false; pedido = false; aviso.Text = "";
        ((FrameworkElement)aviso.Parent).Visibility = Visibility.Collapsed;
        vuelos++;
    }

    void Perder()
    {
        var a = Caja();
        UltimoChoque = string.Format("{0}: caja ({1:0.0}-{2:0.0}), vy {3:0.0}, columna {4}", choqueCon, a.Top, a.Bottom, vy, columnas + 1);
        Col antes = null;
        foreach (var o in cols)
        {
            double arr, aba;
            if (o.X + o.Ancho + 4 <= a.Left) { antes = o; continue; }
            Hueco(o, a, out arr, out aba);
            UltimoChoque += string.Format(", {0} {1:0.0}-{2:0.0} en x {3:0.0}{4}", o.Nube ? "nube, libre" : o.Mueve ? "hueco que se mueve" : "hueco", arr, aba, o.X, o.Viento != 0 ? ", viento " + o.Viento : "");
            if (antes != null) { Hueco(antes, a, out arr, out aba); UltimoChoque += string.Format("; antes {0} {1:0.0}-{2:0.0}{3}", antes.Nube ? "nube" : antes.Mueve ? "móvil" : "columna", arr, aba, antes.Viento != 0 ? ", viento " + antes.Viento : ""); }
            break;
        }
        enJuego = false; perdio = true; tPerdio = t; Muertes++; vy = Math.Min(vy, 0) - 2;
        mejorSesion = Math.Max(mejorSesion, puntos); totalSesion += puntos;
        bool record = puntos > Ajustes.RecordVuelo;
        if (record) { Ajustes.RecordVuelo = puntos; Ajustes.Guardar(); }
        txtRecord.Text = "REC " + Ajustes.RecordVuelo.ToString("00000");
        banner.Visibility = Visibility.Collapsed;
        aviso.Text = (record ? "¡RÉCORD! " : "¡Ay! ") + puntos + " puntos\nESPACIO para otra · ESC para salir";
        ((FrameworkElement)aviso.Parent).Visibility = Visibility.Visible;
        // El golpe: destello, chispas, la ventana tiembla y le dan vueltas estrellitas. Al llegar al piso, polvo.
        destelloHasta = t + 2; enSuelo = false;
        Soltar(8, PX + 6, y, -1, -1.2, 1.8, 0.2, 16, "FFE45C", 2);
        Soltar(4, PX + 6, y, -1, -1.2, 1.8, 0.2, 14, "FFFFFF", 2);
        Sacudir();
    }

    void Sacudir()
    {
        if (!IsLoaded || Mascota.Midiendo || double.IsNaN(Left) || double.IsNaN(Top)) return;
        if (sacudir == 0) { baseLeft = Left; baseTop = Top; }
        sacudir = 10; Sacudidas++;
    }

    // Si sales a medio vuelo, ese intento también cuenta (puntos, récord y efecto en ánimo y energía).
    public void Contar()
    {
        if (!enJuego) return;
        mejorSesion = Math.Max(mejorSesion, puntos); totalSesion += puntos;
        if (puntos > Ajustes.RecordVuelo) { Ajustes.RecordVuelo = puntos; Ajustes.Guardar(); }
        enJuego = false;
    }

    public void Paso()
    {
        t++;
        if (t % 60 == 0) Win.RecogerBasura();   // cada ~2 s
        if (sacudir > 0)
        {
            sacudir--;
            double d = sacudir == 0 ? 0 : Math.Ceiling(sacudir / 3.0) * (sacudir % 2 == 0 ? 1 : -1);
            Left = baseLeft + d; Top = baseTop + (sacudir % 3 == 1 ? d * 0.5 : 0);
        }
        if (enJuego)
        {
            vel = Math.Min(2.8, 1.7 + dist / 4000.0);
            dist += vel;
            if (Auto) Piloto();
            if (pedido) { vy = Aleteo; pedido = false; Bocanada(); }
            vy = Math.Min(CaidaMax, vy + Gravedad + VientoEn(Caja()));
            y += vy;
            if (y < Techo) { y = Techo; if (vy < 0) vy = 0; }
            var c = Caja();
            for (int i = cols.Count - 1; i >= 0; i--)
            {
                var o = cols[i];
                o.X -= vel;
                if (o.Mueve) { o.Dy = o.Amp * Math.Sin(o.Fase + t * Ola); o.Centro = o.Base + o.Dy; }
                if (o.Viento != 0)
                    for (int k = 0; k < o.Rayas.Count; k++)
                    {
                        double ry = o.RayasY[k] + (o.Viento < 0 ? -3 : 3);
                        if (ry < Techo) ry = Piso - 10; else if (ry > Piso - 10) ry = Techo;
                        o.RayasY[k] = ry;
                    }
                if (o.Nube) Tormenta(o);
                if (!o.Pasada && o.X + o.Ancho < c.X) { o.Pasada = true; puntos++; columnas++; Pasadas++; }
                if (o.Galleta != null && c.IntersectsWith(new Rect(o.X + AnchoCol / 2 - 6, o.Centro - 6, 12, 12)))
                {
                    o.C.Children.Remove(o.Galleta); o.Galleta = null; puntos += 5; Galletas++;
                    Soltar(7, o.X + AnchoCol / 2, o.Centro, -vel * 0.3, -1, 1.6, 0.12, 16, "FFE45C", 2);
                    Soltar(3, o.X + AnchoCol / 2, o.Centro, -vel * 0.3, -1, 1.6, 0.12, 14, "FFFFFF", 2);
                    Flotar("+5", o.X + AnchoCol / 2, o.Centro - 10); Chispazos++;
                }
                if (o.X < -40) { juego.Children.Remove(o.C); cols.RemoveAt(i); }
            }
            proxima -= vel;
            if (proxima <= 0) { proxima = 104 + rnd.Next(25); NuevaCol(); }
            // Pasaste tu récord: aviso arriba y el REC sube contigo.
            if (!avisoRecord && Ajustes.RecordVuelo > 0 && puntos > Ajustes.RecordVuelo)
            {
                avisoRecord = true; AvisosRecord++; bannerHasta = t + 50; banner.Visibility = Visibility.Visible;
                Soltar(6, AnchoJ / 2, 10, 0, -0.5, 1.4, 0.1, 18, "FFE45C", 2);
            }
            if (bannerHasta > 0 && t >= bannerHasta) { bannerHasta = 0; banner.Visibility = Visibility.Collapsed; }
            if (Choca()) Perder();
        }
        else if (perdio)
        {
            // Cae al suelo, aturdida; al llegar levanta polvo.
            vy = Math.Min(CaidaMax, vy + Gravedad);
            y = Math.Min(Piso - 12, y + vy);
            if (y >= Piso - 12 && !enSuelo) { enSuelo = true; Polvos++; Soltar(7, PX, Piso - 2, 0, -0.9, 1.4, 0.09, 18, Orilla[tema], 2.5); }
            foreach (var o in cols) if (o.Nube) Tormenta(o);
            if (Seguir && t >= tPerdio + 40) Empezar();
        }
        else
        {
            y = 70 + Math.Sin(t / 6.0) * 3;
            if (Seguir && t > 20) { Empezar(); pedido = true; }
        }
        MoverChispas();
        // Relámpagos de la tormenta.
        if (tema == 3 && --proxDestello <= 0) { destelloHasta = t + 4; proxDestello = 150 + rnd.Next(250); }
        Dibujar();
    }

    // La nube: un rato quieta, luego avisa (parpadea y se ve por dónde caerá) y luego cae el rayo hasta el piso.
    void Tormenta(Col o)
    {
        o.Ciclo = RayoFijo ? RayoDesde : (o.Ciclo + 1) % CicloRayo;
        bool avisa = o.Ciclo >= AvisoRayo && o.Ciclo < RayoDesde, cae = o.Ciclo >= RayoDesde;
        if (cae && !o.RayoActivo) { Rayos++; if (destelloHasta < t) destelloHasta = t + 1; }
        o.RayoActivo = cae;
        var va = avisa ? Visibility.Visible : Visibility.Collapsed;
        if (o.Aviso.Visibility != va) o.Aviso.Visibility = va;
        var vr = cae ? Visibility.Visible : Visibility.Collapsed;
        if (o.Rayo.Visibility != vr) o.Rayo.Visibility = vr;
        double op = avisa && (o.Ciclo / 2) % 2 == 0 ? 0.6 : 1;
        if (o.NubeImg.Opacity != op) o.NubeImg.Opacity = op;
    }

    double VientoEn(Rect a)
    {
        foreach (var o in cols) if (o.Viento != 0 && a.Right > o.X - ZonaViento && a.Left < o.X + AnchoCol + 8) return o.Viento;
        return 0;
    }

    // ---------------------------------------------------------------- efectos
    Brush Pincel(string col)
    {
        Brush b;
        if (!pinceles.TryGetValue(col, out b)) { b = new SolidColorBrush(Arte.Hex(col)); b.Freeze(); pinceles[col] = b; }
        return b;
    }

    void Soltar(int n, double x, double yy, double vx, double vyy, double dispersion, double peso, int vida, string col, double lado)
    {
        for (int i = 0; i < n; i++)
        {
            Chispa ch = null;
            foreach (var c in chispas) if (c.Vida <= 0) { ch = c; break; }
            if (ch == null)
            {
                if (chispas.Count >= MaxChispas) { ch = chispas[0]; foreach (var c in chispas) if (c.Vida < ch.Vida) ch = c; }
                else { ch = new Chispa { E = new Border { IsHitTestVisible = false } }; juego.Children.Insert(juego.Children.IndexOf(destello), ch.E); chispas.Add(ch); }
            }
            ch.X = x; ch.Y = yy;
            ch.Vx = vx + (rnd.NextDouble() * 2 - 1) * dispersion; ch.Vy = vyy + (rnd.NextDouble() * 2 - 1) * dispersion;
            ch.Peso = peso; ch.Vida = ch.Max = vida + rnd.Next(4);
            double l = (lado + (i % 3 == 0 ? 1 : 0)) * s;
            ch.E.Width = ch.E.Height = l; ch.E.Background = Pincel(col); ch.E.Visibility = Visibility.Visible;
        }
    }

    // Al aletear: tres bocanadas de aire que se quedan atrás.
    void Bocanada()
    {
        Bocanadas++;
        Soltar(3, PX - 10, y + 5, -vel * 0.6, 0.5, 0.45, -0.01, 11, "F4F4FF", 2);
    }

    void Flotar(string texto, double x, double yy)
    {
        flotante.Text = texto; flotX = x; flotY = yy; flotVida = 26;
        flotanteCaja.Visibility = Visibility.Visible;
    }

    void MoverChispas()
    {
        foreach (var ch in chispas)
        {
            if (ch.Vida <= 0) continue;
            ch.Vida--; ch.Vy += ch.Peso; ch.X += ch.Vx; ch.Y += ch.Vy;
            if (ch.Y > Piso - 1) { ch.Y = Piso - 1; ch.Vy = -ch.Vy * 0.3; ch.Vx *= 0.7; }
            if (ch.Vida <= 0) ch.E.Visibility = Visibility.Collapsed;
        }
        if (flotVida > 0) { flotVida--; flotY -= 0.7; if (flotVida == 0) flotanteCaja.Visibility = Visibility.Collapsed; }
    }

    // Caja de choque de la voladora (en píxeles del juego), un poco más chica que su dibujo para ser justos.
    Rect Caja()
    {
        var c = Carrera.Contorno((BitmapSource)yo.Source);
        return new Rect(PX - 16 + c.X + 3, y - 16 + c.Y + 5, Math.Max(4, c.Width - 6), Math.Max(4, c.Height - 10));
    }

    // Para el piloto: la caja que abarca todos los cuadros de vuelo (al aletear cambia el dibujo, y con él su caja).
    Rect envolvente = Rect.Empty;
    Rect CajaPiloto()
    {
        if (envolvente.IsEmpty)
        {
            int t0 = t;
            foreach (int que in new[] { 0, 1, 3 })
                for (t = 0; t < 8; t++)
                {
                    var c = Carrera.Contorno(Cuadro(que));
                    var r = new Rect(c.X + 3, c.Y + 5, Math.Max(4, c.Width - 6), Math.Max(4, c.Height - 10));
                    envolvente = envolvente.IsEmpty ? r : Rect.Union(envolvente, r);
                }
            t = t0;
        }
        return new Rect(PX - 16 + envolvente.X, y - 16 + envolvente.Y, envolvente.Width, envolvente.Height);
    }

    bool Choca()
    {
        var a = Caja();
        if (a.Bottom >= Piso) { choqueCon = "suelo"; return true; }
        foreach (var o in cols)
        {
            double dy = o.Mueve ? o.Dy : 0;
            foreach (var p in o.Partes)
                if (a.Left < o.X + p.Right && o.X + p.Left < a.Right && a.Top < p.Bottom + dy && p.Top + dy < a.Bottom) { choqueCon = o.Nube ? "nube" : "columna"; return true; }
            if (o.RayoActivo && a.Left < o.X + 19 && o.X + 13 < a.Right && a.Bottom > o.NubeY + 12) { choqueCon = "rayo"; return true; }
        }
        return false;
    }

    // Lo que queda libre en un obstáculo mientras lo cruzas: el hueco (si se mueve, lo que sobra en todo el rato que
    // tardas en pasarlo) o, en la nube, de su orilla de arriba para arriba (por abajo puede caer el rayo).
    void Hueco(Col o, Rect a, out double arriba, out double abajo)
    {
        if (o.Nube) { arriba = Math.Max(Techo - 4, o.NubeY - 62); abajo = o.NubeY; return; }
        if (!o.Mueve) { arriba = o.Centro - o.Hueco / 2; abajo = o.Centro + o.Hueco / 2; return; }
        double v = Math.Max(0.5, vel);
        int desde = (int)Math.Max(0, (o.X - a.Right) / v), hasta = (int)Math.Ceiling(Math.Max(0, o.X + o.Ancho - a.Left) / v) + 1;
        double cMax = double.MinValue, cMin = double.MaxValue;
        for (int k = desde; k <= hasta; k++) { double c = o.Base + o.Amp * Math.Sin(o.Fase + (t + k) * Ola); cMax = Math.Max(cMax, c); cMin = Math.Min(cMin, c); }
        arriba = cMax - o.Hueco / 2; abajo = cMin + o.Hueco / 2;
    }

    // Jugador automático: aletea un momento antes de que su panza pase de la altura justa, para que el brinco quede a la
    // mitad del hueco que viene (y, si ya está cerca, también del siguiente). Cuenta las ráfagas, que alargan o acortan
    // el brinco; si los dos huecos no caben juntos, se pega al lado del primero que queda más cerca del segundo.
    void Piloto()
    {
        var a = CajaPiloto();
        Col sig = null;
        foreach (var o in cols) if (o.X + o.Ancho + 4 > a.Left) { sig = o; break; }
        double viento = VientoEn(a);
        if (sig == null) { if (vy >= 0 && a.Bottom + vy + Gravedad + viento >= AltoJ / 2 + 10) pedido = true; return; }
        double horizonte = a.Right + vel * 24;
        double vMin = Math.Min(0, viento);
        foreach (var o in cols) if (o.X + o.Ancho + 4 > a.Left && o.Viento < 0 && o.X - ZonaViento < horizonte) vMin = Math.Min(vMin, o.Viento);
        double subida = Aleteo * Aleteo / (2 * (Gravedad + vMin));
        double arriba = double.MinValue, abajo = double.MaxValue, sigCentro = double.NaN; int cuantos = 0;
        foreach (var o in cols)
        {
            if (o.X + o.Ancho + 4 <= a.Left) continue;
            if (cuantos > 0 && o.X > horizonte) break;
            double ar, ab; Hueco(o, a, out ar, out ab);
            if (cuantos > 0 && Math.Min(abajo, ab) - Math.Max(arriba, ar) < a.Height + subida + 10) { sigCentro = (ar + ab) / 2; break; }
            arriba = Math.Max(arriba, ar); abajo = Math.Min(abajo, ab); cuantos++;
        }
        const double vTipica = 4.4, vMax = 6.5;
        double fondo;
        if (double.IsNaN(sigCentro)) fondo = Math.Min(abajo - 2, (arriba + a.Height + subida + vTipica + abajo - 2) / 2);
        else if (sigCentro > (arriba + abajo) / 2) fondo = abajo - 2;                              // lo que sigue va más abajo
        else fondo = Math.Min(abajo - 2, arriba + a.Height + subida + vMax + 2);                   // lo que sigue va más arriba
        if (vy >= 0 && a.Bottom + Math.Min(CaidaMax, vy + Gravedad + viento) >= fondo) pedido = true;
    }

    void Dibujar()
    {
        int que = perdio ? 4 : !enJuego ? 7 : vy < 0 ? 1 : vy < 3 ? 0 : 3;
        var b = Cuadro(que);
        if (!ReferenceEquals(yo.Source, b)) yo.Source = b;
        Canvas.SetLeft(yo, (PX - 16) * s); Canvas.SetTop(yo, Math.Round(y - 16) * s);
        foreach (var o in cols)
        {
            Canvas.SetLeft(o.C, Math.Round(o.X) * s);
            if (o.Mueve) Canvas.SetTop(o.C, Math.Round(o.Dy) * s);
            for (int k = 0; k < o.Rayas.Count; k++) Canvas.SetTop(o.Rayas[k], Math.Round(o.RayasY[k]) * s);
        }
        if (enJuego)
        {
            Canvas.SetLeft(lejos, -Math.Round((dist * 0.3) % AnchoJ) * s);
            Canvas.SetLeft(techo, -Math.Round((dist * 0.5) % AnchoJ) * s);
        }
        // Estrellitas de mareo sobre su cabeza mientras cae.
        double cabeza = y - 16 + Carrera.Contorno(b).Y - 2;
        for (int i = 0; i < estrellas.Count; i++)
        {
            var st = estrellas[i];
            var vis = perdio ? Visibility.Visible : Visibility.Collapsed;
            if (st.Visibility != vis) st.Visibility = vis;
            if (!perdio) continue;
            double ang = t * 0.3 + i * 2 * Math.PI / 3;
            Canvas.SetLeft(st, (PX + Math.Cos(ang) * 9 - 4) * s); Canvas.SetTop(st, (cabeza + Math.Sin(ang) * 2 - 4) * s);
        }
        foreach (var ch in chispas)
        {
            if (ch.Vida <= 0) continue;
            Canvas.SetLeft(ch.E, Math.Round(ch.X) * s - ch.E.Width / 2); Canvas.SetTop(ch.E, Math.Round(ch.Y) * s - ch.E.Height / 2);
            double op = Math.Min(1, ch.Vida / (ch.Max * 0.5));
            if (ch.E.Opacity != op) ch.E.Opacity = op;
        }
        if (flotVida > 0)
        {
            flotanteCaja.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(flotanteCaja, flotX * s - flotanteCaja.DesiredSize.Width / 2); Canvas.SetTop(flotanteCaja, flotY * s - flotanteCaja.DesiredSize.Height / 2);
            flotanteCaja.Opacity = Math.Min(1, flotVida / 8.0);
        }
        double opd = t <= destelloHasta ? 0.15 * (destelloHasta - t + 1) : 0;
        if (destello.Opacity != opd) destello.Opacity = opd;
        string pts = puntos.ToString("00000");
        if (txtPuntos.Text != pts) txtPuntos.Text = pts;
        string rec = "REC " + Math.Max(Ajustes.RecordVuelo, enJuego ? puntos : 0).ToString("00000");
        if (txtRecord.Text != rec) txtRecord.Text = rec;
    }

    // Foto del juego (para las pruebas).
    public FrameworkElement Juego { get { return juego; } }

    // Para las pruebas: una nube justo enfrente y tu mascota a la altura de su rayo.
    public void NubeDePrueba() { NuevaNube(PX + 10, 50); proxima = 9999; y = 100; vy = 0; }
}
