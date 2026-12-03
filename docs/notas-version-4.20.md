# Pixbeast 4.20

**Instalador de un clic.** Ahora Pixbeast se instala como cualquier programa:

1. Baja **`Pixbeast-Setup.exe`** (abajo, en *Assets*).
2. Doble clic y **Instalar**. Listo.

- Se instala en tu usuario: no pide permisos de administrador.
- Crea el acceso del menú Inicio y, si quieres, se abre sola al prender la computadora.
- Aparece en **Configuración > Aplicaciones**, desde donde se desinstala. Al desinstalar te pregunta si también quieres borrar tu mascota.
- Si ya tenías Pixbeast, el instalador la actualiza en su misma carpeta y tu mascota se conserva.
- Si Windows dice "Windows protegió tu PC": **Más información** > **Ejecutar de todas formas** (el programa no tiene firma digital de pago).

**Si tienes la 4.19 con "Actualizar solo" encendido**, esta versión se instala sola.

El zip (`Pixbeast-4.20.zip` y su firma `.zip.sig`) sigue disponible para la actualización automática y para quien prefiera instalar a mano.

## Verificar la descarga

```powershell
(Get-FileHash .\Pixbeast-Setup.exe -Algorithm SHA256).Hash
```

Compárala con las huellas al final de estas notas. Descarga Pixbeast solo desde github.com/amper217/Pixbeast.
