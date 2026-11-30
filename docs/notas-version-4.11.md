# Pixbeast 4.11

Primera versión pública. **Pixbeast antes se llamaba DeskPet**: es la misma mascota, con nombre nuevo.

Pixbeast es una criatura en pixel art que vive sobre la barra de tareas de Windows. Nace de un huevo que eliges, evoluciona según cómo la cuides y pelea batallas por turnos.

## Descarga

Baja `Pixbeast-4.11.zip` (abajo, en *Assets*) y lee el `LEEME.txt` que viene dentro. En corto:

1. Descomprime el zip en una carpeta fija, por ejemplo `Documentos\Pixbeast`.
2. Clic derecho en `instalar_mascota.ps1` > **Ejecutar con PowerShell**.
3. Si Windows avisa con SmartScreen, da clic en **Más información** > **Ejecutar de todas formas**. El `.exe` no tiene firma digital.

Requisitos: Windows 10 u 11. .NET Framework 4.x ya viene con Windows.

**Si ya usabas DeskPet:** copia lo que viene dentro de la carpeta `Pixbeast` del zip a tu carpeta de DeskPet (donde está tu `mascota.txt`) y corre ahí `instalar_mascota.ps1`. Tu partida se conserva: el instalador guarda `DeskPet.exe` como `Pixbeast_anterior.exe` y cambia los accesos de Inicio al nombre nuevo.

## Novedades de esta versión

- **Nuevo nombre:** Pixbeast. El programa, los accesos del menú Inicio y el inicio de Windows ya usan el nombre nuevo.
- **Deslizadores en el menú del reloj:** el ícono junto al reloj ahora tiene un deslizador de **Tamaño** (Chica, Normal, Grande, Grande+ y Gigante) y otro de **Transparencia** (de 0 a 70 %). Los cambios se ven al momento, también en una pelea en curso.
- **El ícono del reloj muestra tu especie:** ya no es siempre Brasito. Se actualiza por sí sola cuando tu mascota nace, evoluciona o cambias de mascota del equipo.

## Lo que ya trae

- **Crianza:** hambre, ánimo, energía, popós, enfermedades y sueño de 11 pm a 7 am. Si llevas 15 minutos sin tocar la PC, se echa una siesta y no sufre.
- **4 líneas y 32 formas:** Brasa (fuego), Marea (agua), Bosque (planta) y Tormenta (electricidad). Cada línea tiene rama buena y rama oscura, y una forma Definitiva.
- **Batallas por turnos:** 16 ataques (4 por elemento), un set de hasta 4 que tú armas y ventaja elemental.
- **Peleas en el escritorio:** a veces llega volando una criatura salvaje y pelean por toda la pantalla, con combos, agarres, proyectiles y daño que se ve.
- **Carrera:** minijuego de correr y brincar obstáculos, con récord. Además, a ratos corre sola en el muelle o vuela entre las nubes.
- **Colección:** equipo con hasta 8 mascotas en reserva y un álbum de las 32 formas.
- **Juega contigo:** la puedes cargar, le das mimos con el mouse, te mira, baila, persigue mariposas y te dice frases de ánimo.
- **Ligera:** pensada para no pasar de 50 MB de RAM. Se esconde sola cuando un juego o video está en pantalla completa.

## Licencias

- Código: [MIT](https://github.com/amper217/Pixbeast/blob/main/LICENSE).
- Arte (`arte\`, `sprites\` y `mascota.ico`): [CC BY 4.0](https://github.com/amper217/Pixbeast/blob/main/LICENSE-ARTE.md). Las criaturas son diseños originales del proyecto; las imágenes se generaron con el generador de imágenes de ChatGPT/Codex (OpenAI) a partir de los prompts de [prompts_codex.md](https://github.com/amper217/Pixbeast/blob/main/prompts_codex.md).
