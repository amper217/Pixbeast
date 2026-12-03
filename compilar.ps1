# Compila Mascota.cs a Pixbeast_nueva.exe y la revisa, SIN tocar la Pixbeast que está corriendo.
# Después, para ponerla en uso: corre instalar_mascota.ps1 desde tu PowerShell (reemplaza el .exe y la reabre).
#   .\compilar.ps1            compila y genera las vistas previas en vista\
#   .\compilar.ps1 -Sprites   antes regenera sprites\ desde arte\ (si Codex hizo imágenes nuevas)
#   .\compilar.ps1 -Prueba    además pelea una batalla automática y muestra el pico de RAM
param([switch]$Sprites, [switch]$Prueba)
$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot
$fw  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$out = "$dir\Pixbeast_nueva.exe"

if ($Sprites) {
    python "$dir\preparar_arte.py" contacto
    if ($LASTEXITCODE) { throw 'Falló preparar_arte.py' }
}
if (-not (Test-Path "$dir\mascota.ico")) { python "$dir\hacer_icono.py" }

& "$fw\csc.exe" /nologo /target:winexe /optimize+ /win32icon:"$dir\mascota.ico" /out:$out `
    /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" `
    /r:"$fw\System.IO.Compression.dll" /r:"$fw\System.IO.Compression.FileSystem.dll" `
    "$dir\Mascota.cs"
if ($LASTEXITCODE) { throw 'No compiló: revisa los errores de arriba.' }

# Vista previa del menú, la batalla, los huevos, la colección y los ataques (sin abrir ventanas).
$p = Start-Process $out -ArgumentList '--vista' -PassThru -Wait
if ($p.ExitCode) { throw "La vista previa falló (código $($p.ExitCode))" }
New-Item -ItemType Directory -Force "$dir\vista" | Out-Null
Get-ChildItem "$dir\vista_*.png" | Move-Item -Destination "$dir\vista" -Force

if ($Prueba) {
    $p = Start-Process $out -ArgumentList '--prueba' -WorkingDirectory $dir -PassThru
    if (-not $p.WaitForExit(120000)) { $p | Stop-Process -Force; throw 'La batalla de prueba no terminó' }
    Get-Content "$dir\log.txt" -Tail 1
}

$v = (Get-Item $out).VersionInfo.FileVersion
Write-Host "`nCompilada Pixbeast_nueva.exe (versión $v). Vistas en $dir\vista\" -ForegroundColor Cyan
Write-Host "Para usarla: corre instalar_mascota.ps1 desde tu PowerShell." -ForegroundColor Cyan

