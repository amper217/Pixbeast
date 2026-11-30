param([int]$Segundos = 150)
# Observa la ventana principal de la Pixbeast que está corriendo y el tamaño guardado en ajustes.txt; anota cada cambio.
# Sirve para diagnosticar "no cambia de tamaño": muestra si la ventana sí cambia en Windows.
# Uso: powershell -ExecutionPolicy Bypass -File herramientas/vigilar_tamano.ps1 -Segundos 120  (y cambia el tamaño desde el ícono)
$dir = Split-Path (Split-Path $MyInvocation.MyCommand.Path)   # la carpeta de Pixbeast
Add-Type @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class VenT {
  public delegate bool Cb(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(Cb cb, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
'@
$p = Get-Process Pixbeast
$antes = ''
$fin = (Get-Date).AddSeconds($Segundos)
"vigilando Pixbeast (pid $($p.Id)) $Segundos s"
while ((Get-Date) -lt $fin) {
    $script:txt = ''
    $cb = [VenT+Cb]{ param($h, $l)
        $pid2 = 0; [void][VenT]::GetWindowThreadProcessId($h, [ref]$pid2)
        if ($pid2 -eq $p.Id) {
            $sb = New-Object System.Text.StringBuilder 64; [void][VenT]::GetWindowText($h, $sb, 64)
            if ($sb.ToString() -eq 'Pixbeast') {
                $r = New-Object VenT+RECT; [void][VenT]::GetWindowRect($h, [ref]$r)
                $script:txt = "ventana {0}x{1} visible={2}" -f ($r.R - $r.L), ($r.B - $r.T), [VenT]::IsWindowVisible($h)
            }
        }
        $true }
    [void][VenT]::EnumWindows($cb, [IntPtr]::Zero)
    $tam = (Get-Content "$dir\ajustes.txt" | Select-String '^tamano=').Line
    $ahora = "$script:txt | $tam"
    if ($ahora -ne $antes) { "{0:HH:mm:ss}  {1}" -f (Get-Date), $ahora; $antes = $ahora }
    Start-Sleep -Milliseconds 500
}
"fin"
Get-Content "$dir\log.txt" -Encoding UTF8 -Tail 5
