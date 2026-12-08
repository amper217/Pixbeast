# Pixbeast 4.22

**Respaldar y recuperar tu mascota.** Tu mascota no vive dentro de `Pixbeast.exe` sino en unos archivos de su carpeta, y si formateas la computadora se borran con ella. Ahora **Ajustes** tiene la sección **TU PARTIDA**:

- **Respaldar mi mascota...** guarda en un solo `.zip` tu mascota, tu equipo (la reserva) y tus récords donde tú digas: una USB, OneDrive o Google Drive. Si hay una USB conectada, el cuadro de guardar se abre ahí. Si lo dejas en el disco de Windows, te avisa que lo copies a otro lado antes de formatear.
- **Recuperar un respaldo...** abre ese `.zip`, te dice qué mascota trae y, si confirmas, Pixbeast se cierra y se vuelve a abrir con ella. La partida que tenías no se borra: queda en la carpeta `antes_de_recuperar`.
- También recupera desde el `mascota.txt` de una carpeta de Pixbeast que hayas copiado a mano.
- Solo lee archivos de una partida. Un zip con otras cosas no puede escribir fuera de la carpeta de Pixbeast, y uno con la mascota dañada se rechaza sin tocar nada.

Paso a paso, con imágenes: **`Guia_respaldo_Pixbeast.pdf`** (abajo, en *Assets*).

## Descarga

- **Si ya tienes Pixbeast con "Actualizar solo" encendido**, esta versión se instala sola.
- **Si no:** baja **`Pixbeast-Setup.exe`** (abajo, en *Assets*) y dale **Instalar**. Tu mascota se conserva.

El zip (`Pixbeast-4.22.zip` y su firma `.zip.sig`) sigue disponible para la actualización automática y para quien prefiera instalar a mano.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-Setup.exe -Algorithm SHA256).Hash
```

Compárala con las huellas al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
