param([int]$Segundos = 150, [string[]]$Variantes = @('A', 'B', 'C', 'D'))
# Corre variantes de Pixbeast_nueva.exe en carpetas aparte (--medir) y muestrea su memoria cada 10 s.
# Uso: powershell -ExecutionPolicy Bypass -File herramientas/medir.ps1 -Segundos 120 -Variantes A,B
#   A normal | B sin-recoger | C con gcConcurrent=false | D sin-bandeja | E carrera en tierra | F en el aire
#   G tierra sin-recoger | P una pelea entre dos salvajes (--pelea-sola; se ve en pantalla)
#   R juega sola a la resortera | V vuela sola (las ventanas de los juegos van casi invisibles y no atrapan clics)
# Las carpetas medir_X quedan junto a este script (no van a git). Usa una copia de tu mascota.txt.
$Variantes = @($Variantes | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
$limite = (Get-Date).AddSeconds($Segundos + 120)
$base = Split-Path $MyInvocation.MyCommand.Path
$src = Split-Path $base   # la carpeta de Pixbeast
$args_ = @{ A = @(); B = @('sin-recoger'); C = @(); D = @('sin-bandeja'); E = @('tierra'); F = @('aire'); G = @('tierra', 'sin-recoger'); P = @(); R = @('resortera'); V = @('vuelo') }
# Solo se aceptan las variantes de la lista: el nombre arma una carpeta que luego se borra, así que nada de '..' ni rutas.
foreach ($v in $Variantes) {
    if (-not ($v -match '^[A-Za-z]$' -and $args_.ContainsKey($v))) { throw "Variante desconocida: '$v'. Usa una de: $(($args_.Keys | Sort-Object) -join ', ')" }
}
$procs = @{}
foreach ($v in $Variantes) {
    $d = [IO.Path]::GetFullPath((Join-Path $base "medir_$v"))
    if ((Split-Path $d) -ne $base) { throw "Ruta inesperada: $d" }   # se borra solo una carpeta medir_X junto a este script
    if (Test-Path $d) { Remove-Item $d -Recurse -Force }
    New-Item -ItemType Directory $d | Out-Null
    Copy-Item "$src\Pixbeast_nueva.exe" $d
    Copy-Item "$src\sprites" $d -Recurse
    Copy-Item "$src\mascota.ico" $d
    Copy-Item "$src\mascota.txt" $d
    Set-Content "$d\ajustes.txt" "peleas=no`ncorrer=no`ntamano=4" -Encoding UTF8
    if ($v -eq 'C') { Set-Content "$d\Pixbeast_nueva.exe.config" '<?xml version="1.0" encoding="utf-8"?><configuration><runtime><gcConcurrent enabled="false"/></runtime></configuration>' -Encoding UTF8 }
    $a = @('--medir', "$Segundos") + $args_[$v]
    if ($v -eq 'P') { $a = @('--pelea-sola', 'brasa_3_dracoryx', 'tormenta_3_truenox') }
    $procs[$v] = Start-Process "$d\Pixbeast_nueva.exe" -ArgumentList $a -WorkingDirectory $d -PassThru
}
$filas = @{}
foreach ($v in $Variantes) { $filas[$v] = @() }
$t0 = Get-Date
while ($true) {
    Start-Sleep -Seconds 10
    $vivos = 0
    foreach ($v in $Variantes) {
        $p = $procs[$v]
        if ($null -eq $p -or $p.HasExited) { continue }
        $vivos++
        $p.Refresh()
        $w = Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)" -ErrorAction SilentlyContinue
        $c = Get-CimInstance Win32_PerfRawData_NETFramework_NETCLRMemory -Filter "ProcessID=$($p.Id)" -ErrorAction SilentlyContinue
        if ($w) {
            $filas[$v] += [pscustomobject]@{
                s = [int]((Get-Date) - $t0).TotalSeconds; priv = [math]::Round($w.WorkingSetPrivate / 1MB, 1)
                ws = [math]::Round($p.WorkingSet64 / 1MB, 1); commit = [math]::Round($p.PrivateMemorySize64 / 1MB, 1)
                gen0 = $(if ($c) { $c.NumberGen0Collections } else { -1 }); cpu = [math]::Round($p.TotalProcessorTime.TotalSeconds, 2)
                hilos = $p.Threads.Count
            }
        }
    }
    if ($vivos -eq 0) { break }
    if ((Get-Date) -gt $limite) { foreach ($v in $Variantes) { if ($procs[$v] -and -not $procs[$v].HasExited) { $procs[$v].Kill() } }; break }
}
foreach ($v in $Variantes) {
    $f = $filas[$v]
    if (-not $f) { "$v sin datos"; continue }
    $ult = $f[-1]
    "{0} ({1}): privado " -f $v, ($args_[$v] -join ' ') + (($f | ForEach-Object { $_.priv }) -join ' ') + " MB"
    "    máx privado {0} MB, commit {1} MB, ws {2} MB, GC gen0 {3}, CPU {4} s en {5} s, hilos {6}" -f ($f.priv | Measure-Object -Maximum).Maximum, $ult.commit, $ult.ws, $ult.gen0, $ult.cpu, $ult.s, $ult.hilos
}
