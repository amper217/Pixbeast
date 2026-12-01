# Pone Pixbeast en el inicio de Windows y en el menú Inicio,
# instala Pixbeast_nueva.exe si hay una recién compilada (guarda la anterior como Pixbeast_anterior.exe) y la abre.
$ErrorActionPreference = 'Stop'   # ante cualquier error se detiene en vez de seguir a medias
$dir = $PSScriptRoot   # la carpeta donde está este script
$exe = "$dir\Pixbeast.exe"
$nueva = "$dir\Pixbeast_nueva.exe"
$anterior = "$dir\Pixbeast_anterior.exe"
$inicio = [Environment]::GetFolderPath('Startup')

# Primero se revisa que haya qué instalar: si no, no se cierra ni se mueve nada.
if (-not (Test-Path $nueva) -and -not (Test-Path $exe)) {
    throw "No encontré Pixbeast.exe ni Pixbeast_nueva.exe en $dir. Descomprime otra vez el zip de Pixbeast en esta carpeta, o compila con compilar.ps1."
}

# Cierra solo las copias que corren desde ESTA carpeta. Primero les pide cerrarse (así guardan la partida);
# solo si no responden en 15 s las cierra a la fuerza. Las versiones viejas (DeskPet) no entienden el aviso:
# esas se cierran directo (guardan cada minuto).
function Close-Pixbeast($carpeta) {
    $mias = @(Get-Process Pixbeast, Pixbeast_nueva, DeskPet, DeskPet_nueva, Mascota -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and ((Split-Path $_.Path) -eq $carpeta) })
    $otras = @(Get-Process Pixbeast, Pixbeast_nueva, DeskPet -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and ((Split-Path $_.Path) -ne $carpeta) })
    foreach ($p in $otras) { Write-Warning "Hay otra copia abierta desde $(Split-Path $p.Path). Ciérrala desde su ícono junto al reloj (Apagar) y vuelve a correr este script." }
    if (-not $mias) { return }
    $avisada = $false
    try { $e = [System.Threading.EventWaitHandle]::OpenExisting('Local\MascotaPixelCerrar'); [void]$e.Set(); $e.Dispose(); $avisada = $true } catch { }
    foreach ($p in $mias) {
        if ($avisada -and $p.WaitForExit(15000)) { continue }
        if (-not $p.HasExited) { "cerrando a la fuerza: $($p.Name) (pid $($p.Id))"; Stop-Process -Id $p.Id -Force; [void]$p.WaitForExit(5000) }
    }
}
Close-Pixbeast $dir

# Antes se llamó Mascota.exe y luego DeskPet.exe: el exe viejo queda como versión anterior y se quitan sus accesos.
# Si tenías apagado "Iniciar con Windows" (acceso .desactivado), se respeta.
$sinInicio = (Test-Path "$inicio\DeskPet.lnk.desactivado") -or (Test-Path "$inicio\Pixbeast.lnk.desactivado")
try {
    foreach ($viejo in 'Mascota.exe', 'DeskPet.exe') {
        if (Test-Path "$dir\$viejo") { Move-Item "$dir\$viejo" $anterior -Force }
    }
    if (Test-Path $nueva) {
        if (Test-Path $exe) { Copy-Item $exe $anterior -Force }
        Move-Item $nueva $exe -Force
        "instalada la versión $((Get-Item $exe).VersionInfo.FileVersion) (la anterior quedó en Pixbeast_anterior.exe)"
    }
}
catch {
    # Si la sustitución falló a medias, se regresa la versión anterior para no quedarte sin Pixbeast.
    if (-not (Test-Path $exe) -and (Test-Path $anterior)) { Copy-Item $anterior $exe -Force }
    throw "No pude instalar la versión nueva: $($_.Exception.Message). Tu partida no se tocó."
}

$ws = New-Object -ComObject WScript.Shell
# Lee a dónde apunta un acceso (también los .lnk.desactivado).
function Get-Destino($ruta) {
    $tmp = $null
    try {
        if ([IO.Path]::GetExtension($ruta) -ne '.lnk') { $tmp = Join-Path $env:TEMP ("pixbeast_" + [guid]::NewGuid() + ".lnk"); Copy-Item $ruta $tmp; $ruta = $tmp }
        return $ws.CreateShortcut($ruta).TargetPath
    } catch { return $null } finally { if ($tmp) { Remove-Item $tmp -ErrorAction SilentlyContinue } }
}
foreach ($carpeta in $inicio, [Environment]::GetFolderPath('Programs')) {
    # Los accesos viejos solo se quitan si apuntan a esta carpeta (o a una que ya no existe).
    foreach ($nombre in 'Mascota.lnk', 'DeskPet.lnk', 'DeskPet.lnk.desactivado', 'Pixbeast.lnk.desactivado') {
        $viejo = Join-Path $carpeta $nombre
        if (-not (Test-Path $viejo)) { continue }
        $destino = Get-Destino $viejo
        if ((-not $destino) -or ((Split-Path $destino) -eq $dir) -or (-not (Test-Path (Split-Path $destino)))) { Remove-Item $viejo }
    }
    $lnk = $ws.CreateShortcut((Join-Path $carpeta 'Pixbeast.lnk'))
    $lnk.TargetPath = $exe
    $lnk.WorkingDirectory = $dir
    $lnk.Description = 'Abre Pixbeast, o la hace aparecer si está oculta'
    $lnk.Save()
}
if ($sinInicio) { Move-Item "$inicio\Pixbeast.lnk" "$inicio\Pixbeast.lnk.desactivado" -Force }
Start-Process $exe -WorkingDirectory $dir
"en inicio de Windows: $(Test-Path "$inicio\Pixbeast.lnk")$(if ($sinInicio) { ' (lo tenías apagado; se prende desde su menú)' })"
"en menú Inicio:       $(Test-Path (Join-Path ([Environment]::GetFolderPath('Programs')) 'Pixbeast.lnk'))"
Write-Host "`nListo. Si alguna vez la ocultas, busca 'Pixbeast' en Inicio y ábrela: aparece al momento." -ForegroundColor Cyan
