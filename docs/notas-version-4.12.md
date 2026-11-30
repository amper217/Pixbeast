# Pixbeast 4.12

Versión de correcciones: protege mejor tu partida y arregla varios casos raros que encontró una auditoría externa del código de la 4.11. No cambia cómo se juega.

## Descarga

Baja `Pixbeast-4.12.zip` (abajo, en *Assets*) y lee el `LEEME.txt` que viene dentro.

**Si ya tienes Pixbeast:** apágala desde su ícono junto al reloj, descomprime el zip en la misma carpeta y corre `instalar_mascota.ps1`. Tu partida se conserva.

## Tu partida, más segura

- **Si falta `mascota.txt`**, ahora se usa el respaldo (`mascota.txt.bak`) en vez de empezar con un huevo nuevo.
- **Una partida dañada a medias ya no se acepta**: si algún dato no se entiende (o es `NaN` o infinito), se usa el respaldo bueno. Los valores solo fuera de rango (nivel negativo, fechas imposibles) se acomodan solos.
- **Dos respaldos** en vez de uno: antes de renovar `mascota.txt.bak` cada 6 horas, el anterior pasa a `mascota.txt.bak2`.
- **Si todo está dañado**, los archivos se apartan como `.dañado` antes de empezar de cero, para que puedas recuperarlos.
- **Intercambiar mascotas no pierde a ninguna** si falla el guardado: Pixbeast avisa y deja todo como estaba.
- **Si la carpeta no deja guardar**, tu mascota te avisa en pantalla.

## Otras correcciones

- Al **cerrar una batalla** a medias, los ataques pendientes se detienen (antes seguían solos).
- **Salir a media carrera** cuenta ese intento: puntos, récord y efecto en energía y ánimo.
- **Cambiar el tamaño en plena pelea** ya no deja a los luchadores con el área anterior.
- **Interrumpir un vuelo** sobre las nubes ya no deja nubes en pantalla.
- El **instalador y el desinstalador** cierran solo la Pixbeast de su carpeta y le piden cerrarse primero, así guarda la partida. El instalador se detiene ante cualquier error y regresa la versión anterior si algo falla.
- `herramientas\medir.ps1` solo acepta sus variantes conocidas, así que ya no puede borrar carpetas fuera de las suyas.
- El registro (`log.txt`) ya no deja de anotar errores nuevos después de 30: solo omite los que se repiten.

## Para quien programa

- Prueba nueva: `--prueba-datos` (partidas dañadas, respaldos, intercambio con fallo al guardar, cierres a medias).
- Todas las pruebas `--prueba-*` salen con **código 1** si alguna comprobación falla.

## Verificar la descarga

Compara la huella SHA-256 del zip en PowerShell con la que aparece al final de estas notas:

```powershell
(Get-FileHash .\Pixbeast-4.12.zip -Algorithm SHA256).Hash
```

Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
