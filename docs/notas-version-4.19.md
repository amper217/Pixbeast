# Pixbeast 4.19

**Actualización automática, opcional y segura.** En **Ajustes > Actualizar solo** (viene apagada):

- Una vez al día le pregunta a GitHub si hay una versión nueva de Pixbeast.
- Si la hay, la instala sola cuando tu mascota no está peleando ni corriendo, y se reinicia. Al volver te dice a qué versión se actualizó.
- **Solo instala versiones firmadas por el autor.** Cada zip trae su firma digital (`.zip.sig`), hecha con una llave que solo tiene el autor. Pixbeast revisa la firma antes de abrir el zip: si no coincide, no instala nada.
- Tu partida no se toca, y la versión anterior queda como `Pixbeast_anterior.exe`.

Desde esta versión, las siguientes se pueden instalar solas. **Esta 4.19 se instala a mano una vez**, como siempre.

Incluye todo lo de la 4.18: cortar peleas y carreras con clic derecho.

## Descarga

Baja `Pixbeast-4.19.zip` (abajo, en *Assets*). **Si ya tienes Pixbeast:** descomprime el zip en la misma carpeta y corre `instalar_mascota.ps1`. Tu partida se conserva.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-4.19.zip -Algorithm SHA256).Hash
```

Compárala con la huella al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
