# Arma el zip para un Release de GitHub, SIN publicar nada.
#   powershell -ExecutionPolicy Bypass -File .\empaquetar.ps1
# Resultado: dist\Pixbeast-<versión>.zip, con todo dentro de una carpeta "Pixbeast\".
# Lleva solo lo necesario para jugar: Pixbeast.exe, sprites\, mascota.ico, los scripts de
# instalar y desinstalar, las licencias y un LEEME.txt.
# NO lleva partidas, ajustes, log, vistas previas, arte\ ni el código.
$ErrorActionPreference = 'Stop'
$dir  = $PSScriptRoot
$dist = Join-Path $dir 'dist'

# 1. El programa: la versión recién compilada o, si no hay, la instalada.
$exe = Join-Path $dir 'Pixbeast_nueva.exe'
if (-not (Test-Path $exe)) { $exe = Join-Path $dir 'Pixbeast.exe' }
if (-not (Test-Path $exe)) { throw 'No encontré Pixbeast_nueva.exe ni Pixbeast.exe. Compila primero con compilar.ps1.' }

# 2. La versión sale del propio exe (4.11.0.0 -> 4.11; 4.11.2.0 -> 4.11.2).
$v = [version](Get-Item $exe).VersionInfo.FileVersion
$version = "$($v.Major).$($v.Minor)"
if ($v.Build -gt 0 -or $v.Revision -gt 0) { $version += ".$($v.Build)" }
if ($v.Revision -gt 0) { $version += ".$($v.Revision)" }
"Empaquetando $(Split-Path $exe -Leaf) (versión $version)"

# 3. Revisa que esté todo lo que va en el zip.
$plantilla = Join-Path $dir 'docs\LEEME_paquete.txt'
$sueltos = 'mascota.ico', 'instalar_mascota.ps1', 'desinstalar_mascota.ps1', 'LICENSE', 'LICENSE-ARTE.md'
foreach ($f in $sueltos + 'sprites') {
    if (-not (Test-Path (Join-Path $dir $f))) { throw "Falta $f en la carpeta del proyecto." }
}
# Cada sprite tiene que abrirse como imagen, y cada hoja de criatura necesita su versión HD.
Add-Type -AssemblyName System.Drawing
$malos = @()
foreach ($png in Get-ChildItem (Join-Path $dir 'sprites\*.png'), (Join-Path $dir 'sprites_hd\*.png') -ErrorAction SilentlyContinue) {
    try { $img = [System.Drawing.Image]::FromFile($png.FullName); $img.Dispose() } catch { $malos += $png.Name }
}
if ($malos) { throw "Sprites que no se pueden abrir: $($malos -join ', ')" }
$criaturas = Get-ChildItem (Join-Path $dir 'sprites\*.png') | Where-Object { $_.BaseName -match '^(brasa|marea|bosque|tormenta)_\d_' -and $_.BaseName -notmatch '_efectos$' }
$sinHd = @($criaturas | Where-Object { -not (Test-Path (Join-Path $dir "sprites_hd\$($_.Name)")) } | ForEach-Object BaseName)
if ($sinHd) { throw "Faltan en sprites_hd\ (corre herramientas\preparar_hd.py): $($sinHd -join ', ')" }
if (-not (Test-Path $plantilla)) { throw 'Falta docs\LEEME_paquete.txt (la plantilla del LEEME.txt).' }

# 4. Arma una carpeta temporal dist\Pixbeast con el contenido (se rehace cada vez).
New-Item -ItemType Directory -Force $dist | Out-Null
$carpeta = Join-Path $dist 'Pixbeast'
if (Test-Path $carpeta) { Remove-Item $carpeta -Recurse -Force }
New-Item -ItemType Directory $carpeta | Out-Null
Copy-Item $exe (Join-Path $carpeta 'Pixbeast.exe')          # se renombra a Pixbeast.exe
foreach ($f in $sueltos) { Copy-Item (Join-Path $dir $f) $carpeta }
New-Item -ItemType Directory (Join-Path $carpeta 'sprites') | Out-Null
Copy-Item (Join-Path $dir 'sprites\*.png') (Join-Path $carpeta 'sprites')   # solo los PNG
# Criaturas en alta definición (estilo HD). Si faltan, el juego usa sprites\.
if (Test-Path (Join-Path $dir 'sprites_hd')) {
    New-Item -ItemType Directory (Join-Path $carpeta 'sprites_hd') | Out-Null
    Copy-Item (Join-Path $dir 'sprites_hd\*.png') (Join-Path $carpeta 'sprites_hd')
}

# El LEEME.txt sale de la plantilla con la versión puesta. Va en UTF-8 con BOM y fin de línea
# de Windows, para que el Bloc de notas muestre bien los acentos.
$texto = [IO.File]::ReadAllText($plantilla, [Text.Encoding]::UTF8).Replace('{VERSION}', $version)
$texto = ($texto -replace "`r`n", "`n") -replace "`n", "`r`n"
[IO.File]::WriteAllText((Join-Path $carpeta 'LEEME.txt'), $texto, (New-Object Text.UTF8Encoding $true))

# 5. Comprime. Se usa ZipArchive (y no Compress-Archive) para que las rutas dentro del zip
#    lleven "/" y se abran bien en cualquier programa.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = Join-Path $dist "Pixbeast-$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
$archivo = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    foreach ($f in Get-ChildItem $carpeta -Recurse -File) {
        $nombre = 'Pixbeast/' + $f.FullName.Substring($carpeta.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archivo, $f.FullName, $nombre, 'Optimal') | Out-Null
    }
}
finally { $archivo.Dispose() }
Remove-Item $carpeta -Recurse -Force

$n  = (Get-ChildItem (Join-Path $dir 'sprites\*.png')).Count
$mb = [math]::Round((Get-Item $zip).Length / 1MB, 2)
Write-Host "`nListo: dist\Pixbeast-$version.zip ($mb MB, $n sprites)." -ForegroundColor Cyan

# Instalador de un clic: Pixbeast-Setup.exe con el zip adentro (lo que baja la gente).
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$setup = Join-Path $dist 'Pixbeast-Setup.exe'
& "$fw\csc.exe" /nologo /target:winexe /optimize+ /win32icon:"$dir\mascota.ico" /out:$setup "/resource:$zip,paquete.zip" `
    /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" `
    /r:"$fw\System.IO.Compression.dll" /r:"$fw\System.IO.Compression.FileSystem.dll" "$dir\Instalador.cs"
if ($LASTEXITCODE) { throw 'No compiló el instalador (Instalador.cs).' }
Write-Host ("Instalador: dist\Pixbeast-Setup.exe ({0:N2} MB)" -f ((Get-Item $setup).Length / 1MB)) -ForegroundColor Cyan

# Firma para la actualización automática (si la llave privada está en esta PC).
$firmar = Join-Path $dir 'herramientas\firmar_release.ps1'
$llave = if ($env:PIXBEAST_LLAVE) { $env:PIXBEAST_LLAVE } else { Join-Path $env:USERPROFILE '.pixbeast\firma_privada.xml' }
if (Test-Path $llave) {
    & $firmar -Zip $zip -Llave $llave
    Write-Host "Sube al Release los DOS archivos: Pixbeast-$version.zip y Pixbeast-$version.zip.sig" -ForegroundColor Cyan
} else {
    Write-Warning "Sin llave privada: el zip no quedó firmado y la actualización automática no lo instalará."
}
Write-Host 'No se publicó nada: súbelo tú al Release de GitHub cuando quieras.' -ForegroundColor Cyan
