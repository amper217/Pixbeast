# Corre esto desde TU PowerShell para quitar Pixbeast del inicio de Windows y del menú Inicio.
# No borra la carpeta ni las partidas: si la quieres de vuelta, corre instalar_mascota.ps1.
Get-Process Pixbeast, DeskPet, Mascota -ErrorAction SilentlyContinue | Stop-Process -Force
foreach ($carpeta in [Environment]::GetFolderPath('Startup'), [Environment]::GetFolderPath('Programs')) {
    # DeskPet y Mascota son sus nombres de antes; .desactivado es el acceso con "Iniciar con Windows" apagado.
    foreach ($nombre in 'Pixbeast.lnk', 'Pixbeast.lnk.desactivado', 'DeskPet.lnk', 'DeskPet.lnk.desactivado', 'Mascota.lnk') {
        $lnk = Join-Path $carpeta $nombre
        if (Test-Path $lnk) { Remove-Item $lnk; "quitado: $lnk" }
    }
}
Write-Host "`nListo. La carpeta de Pixbeast y tus partidas siguen ahí." -ForegroundColor Cyan
