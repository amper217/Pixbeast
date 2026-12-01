# Quita Pixbeast del inicio de Windows y del menú Inicio.
# No borra la carpeta ni las partidas: si la quieres de vuelta, corre instalar_mascota.ps1.
$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot

# Cierra solo las copias que corren desde esta carpeta: primero les pide cerrarse (guardan la partida)
# y solo si no responden en 15 s las cierra a la fuerza.
$mias = @(Get-Process Pixbeast, Pixbeast_nueva, DeskPet, DeskPet_nueva, Mascota -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and ((Split-Path $_.Path) -eq $dir) })
if ($mias) {
    $avisada = $false
    try { $e = [System.Threading.EventWaitHandle]::OpenExisting('Local\MascotaPixelCerrar'); [void]$e.Set(); $e.Dispose(); $avisada = $true } catch { }
    foreach ($p in $mias) {
        if ($avisada -and $p.WaitForExit(15000)) { continue }
        if (-not $p.HasExited) { "cerrando a la fuerza: $($p.Name) (pid $($p.Id))"; Stop-Process -Id $p.Id -Force }
    }
}

# Solo quita los accesos que apuntan a ESTA carpeta (o a una que ya no existe): si tienes otra copia
# de Pixbeast en otro lado, sus accesos se quedan.
$ws = New-Object -ComObject WScript.Shell
function Get-Destino($ruta) {
    $tmp = $null
    try {
        if ([IO.Path]::GetExtension($ruta) -ne '.lnk') { $tmp = Join-Path $env:TEMP ("pixbeast_" + [guid]::NewGuid() + ".lnk"); Copy-Item $ruta $tmp; $ruta = $tmp }
        return $ws.CreateShortcut($ruta).TargetPath
    } catch { return $null } finally { if ($tmp) { Remove-Item $tmp -ErrorAction SilentlyContinue } }
}
foreach ($carpeta in [Environment]::GetFolderPath('Startup'), [Environment]::GetFolderPath('Programs')) {
    # DeskPet y Mascota son sus nombres de antes; .desactivado es el acceso con "Iniciar con Windows" apagado.
    foreach ($nombre in 'Pixbeast.lnk', 'Pixbeast.lnk.desactivado', 'DeskPet.lnk', 'DeskPet.lnk.desactivado', 'Mascota.lnk') {
        $lnk = Join-Path $carpeta $nombre
        if (-not (Test-Path $lnk)) { continue }
        $destino = Get-Destino $lnk
        $suyo = (-not $destino) -or ((Split-Path $destino) -eq $dir) -or (-not (Test-Path (Split-Path $destino)))
        if ($suyo) { Remove-Item $lnk; "quitado: $lnk" } else { "se queda (es de otra copia en $(Split-Path $destino)): $lnk" }
    }
}
Write-Host "`nListo. La carpeta de Pixbeast y tus partidas siguen ahí." -ForegroundColor Cyan
