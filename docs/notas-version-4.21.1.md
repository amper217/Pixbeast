# Pixbeast 4.21.1

**Arreglo: las peleas largas ya no suben la memoria.** En el estilo HD, cada pose nueva de una pelea en el escritorio guardaba su imagen y la hoja completa de la que salió, y no soltaba nada hasta el final. Una pelea de dos minutos llegaba a 45–50 MB, y varios minutos seguidos, a unos 60 MB.

Ahora, a media pelea, suelta cada pocos segundos las imágenes que lleva un rato sin usar. Con las mismas tres peleas seguidas (unos 5 minutos), la memoria se queda entre 28 y 37 MB, con un máximo de 40 MB. Antes subía sin parar hasta 60 MB. La pelea se ve igual.

## Descarga

- **Si ya tienes Pixbeast con "Actualizar solo" encendido**, esta versión se instala sola.
- **Si no:** baja **`Pixbeast-Setup.exe`** (abajo, en *Assets*) y dale **Instalar**. Tu mascota se conserva.

El zip (`Pixbeast-4.21.1.zip` y su firma `.zip.sig`) sigue disponible para la actualización automática y para quien prefiera instalar a mano.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-Setup.exe -Algorithm SHA256).Hash
```

Compárala con las huellas al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
