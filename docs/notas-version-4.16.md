# Pixbeast 4.16

**Criaturas en alta definición.** Nuevo estilo **HD** (viene activado): cada criatura se dibuja con el doble de detalle (64×64 por cuadro), sacado de las imágenes originales con que se creó su arte. Se ven como en los dibujos originales: ojos, escamas, alas y flores con todo su detalle.

- **Ajustes > Estilo** cambia entre **HD**, **Suave** y **Pixel**, al momento.
- Casi no gasta más memoria: en reposo unos 8 MB y corriendo unos 10 MB (columna Memoria del Administrador de tareas).
- Para quien hace arte: `herramientas\preparar_hd.py` arma `sprites_hd\` a partir de los originales.

Incluye todo lo de la 4.15: el estilo Suave, el nombre de tu mascota y los menús cortos con Ajustes.

## Descarga

Baja `Pixbeast-4.16.zip` (abajo, en *Assets*). **Si ya tienes Pixbeast:** descomprime el zip en la misma carpeta y corre `instalar_mascota.ps1`. Tu partida se conserva.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-4.16.zip -Algorithm SHA256).Hash
```

Compárala con la huella al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
