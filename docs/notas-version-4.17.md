# Pixbeast 4.17

Versión de correcciones: tu partida queda todavía más protegida, gracias a una segunda auditoría externa de la 4.16. No cambia cómo se juega.

## Tu partida, más segura

- **Un archivo de partida cortado** (por ejemplo, por un apagón a media escritura) ya no se acepta como bueno: se usa el respaldo completo más reciente. Si no hay ninguno, se rescata lo que traiga el archivo cortado.
- **El primer guardado ya no pisa el respaldo** si ya existe uno: el siguiente respaldo sale a las 6 horas.
- **Si todo está dañado y no se puede apartar una copia**, Pixbeast prueba con otro nombre; si tampoco puede, no escribe encima de tu partida.
- **Guardar reintenta** unas veces si Windows (por ejemplo, el antivirus) tiene el archivo ocupado un momento.
- **Liberar o sacar una mascota de la reserva** ahora te avisa si no se pudo, en vez de hacer como que sí.

## Otras correcciones

- El desinstalador y el instalador solo quitan los accesos del menú Inicio que apuntan a su propia carpeta: si tienes otra copia de Pixbeast, sus accesos se quedan.
- Si caen muchos errores seguidos, Pixbeast guarda y se cierra en vez de quedarse a medias.
- Las capturas del README ya muestran el estilo HD.

## Para quien programa

- `--prueba-datos` comprueba también archivos cortados y la copia de lo dañado con otro nombre (18 comprobaciones).
- `--prueba-muelle` cuenta como falla un choque o una carrera que no termina, y `--prueba-equipo`/`--prueba-datos` se niegan a correr si hay respaldos de una partida.
- `empaquetar.ps1` revisa que cada sprite se pueda abrir y que cada criatura tenga su hoja HD.

Incluye todo lo de la 4.16: el estilo HD con todo el detalle de los dibujos originales.

## Descarga

Baja `Pixbeast-4.17.zip` (abajo, en *Assets*). **Si ya tienes Pixbeast:** descomprime el zip en la misma carpeta y corre `instalar_mascota.ps1`. Tu partida se conserva.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-4.17.zip -Algorithm SHA256).Hash
```

Compárala con la huella al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
