# Pone Pixbeast en el inicio de Windows y en el menú Inicio,
# instala Pixbeast_nueva.exe si hay una recién compilada (guarda la anterior como Pixbeast_anterior.exe) y la abre.
$dir = $PSScriptRoot   # la carpeta donde está este script
$exe = "$dir\Pixbeast.exe"
$inicio = [Environment]::GetFolderPath('Startup')
Get-Process Pixbeast, Pixbeast_nueva, DeskPet, DeskPet_nueva, Mascota -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep 1

# Antes se llamó Mascota.exe y luego DeskPet.exe: el exe viejo queda como versión anterior y se quitan sus accesos.
# Si tenías apagado "Iniciar con Windows" (acceso .desactivado), se respeta.
$sinInicio = (Test-Path "$inicio\DeskPet.lnk.desactivado") -or (Test-Path "$inicio\Pixbeast.lnk.desactivado")
foreach ($viejo in 'Mascota.exe', 'DeskPet.exe') {
    if (Test-Path "$dir\$viejo") { Move-Item "$dir\$viejo" "$dir\Pixbeast_anterior.exe" -Force }
}
if (Test-Path "$dir\Pixbeast_nueva.exe") {
    if (Test-Path $exe) { Copy-Item $exe "$dir\Pixbeast_anterior.exe" -Force }
    Move-Item "$dir\Pixbeast_nueva.exe" $exe -Force
    "instalada la versión $((Get-Item $exe).VersionInfo.FileVersion) (la anterior quedó en Pixbeast_anterior.exe)"
}
if (-not (Test-Path $exe)) { throw "No encontré Pixbeast.exe ni Pixbeast_nueva.exe en $dir. Descomprime otra vez el zip de Pixbeast en esta carpeta, o compila con compilar.ps1." }

$ws = New-Object -ComObject WScript.Shell
foreach ($carpeta in $inicio, [Environment]::GetFolderPath('Programs')) {
    foreach ($nombre in 'Mascota.lnk', 'DeskPet.lnk', 'DeskPet.lnk.desactivado', 'Pixbeast.lnk.desactivado') {
        $viejo = Join-Path $carpeta $nombre
        if (Test-Path $viejo) { Remove-Item $viejo }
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
