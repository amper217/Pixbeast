# Cómo crear criaturas para Pixbeast

Esta guía sirve para agregar criaturas nuevas o rehacer las que ya existen.
Abajo están los prompts de las hojas principales del juego: criaturas, efectos de ataque, fondos de batalla e íconos.
Las hojas extra que también viven en `arte\` (por ejemplo `*_reposo`, `*_acciones`, `*_correr`, `*_vuelo`, `*_combate`, `carrera.png`, objetos y proyectiles) no tienen prompt en esta guía.

## Requisitos

- **Un generador de imágenes:** Codex o ChatGPT con generador de imágenes (OpenAI). Así se hizo todo el arte actual.
- **Python 3 con Pillow** (`pip install pillow`) para correr `preparar_arte.py`. Python debe estar en el PATH con el comando `python`, porque así lo llama `compilar.ps1`.
- **Windows de 64 bits con .NET Framework 4** para compilar con `compilar.ps1`. Usa el compilador `csc.exe` que ya trae Windows, en `Microsoft.NET\Framework64\v4.0.30319`.

## El flujo completo

1. **Genera la hoja.** Copia el prompt completo (todo el bloque de código) y pégalo tal cual en el generador.
2. **Guárdala en `arte\`** con el nombre exacto del título, por ejemplo `brasa_2_brasito.png`.
   El tamaño también debe ser exacto: 1024×512 para criaturas e íconos, 1024×1024 para efectos y arenas.
   Si el generador te da otro tamaño, escálala a ese tamaño con "vecino más cercano" (nearest neighbor), sin suavizado.
3. **Prepara los sprites y compila.** Desde la carpeta del proyecto:

   ```
   powershell -ExecutionPolicy Bypass -File .\compilar.ps1 -Sprites
   ```

   Esto corre `preparar_arte.py`, regenera `sprites\`, compila `Pixbeast_nueva.exe` y deja vistas previas en `vista\`.
4. **Arma su versión HD** (el estilo que el juego usa por defecto). Guarda también la imagen original, tal como salió del generador y antes de escalarla, en una carpeta aparte con el mismo nombre (por ejemplo `originales\brasa_2_brasito.png`), y corre:

   ```
   python herramientas\preparar_hd.py --extra originales brasa_2_brasito
   ```

   Esto escribe su hoja de 64×64 por cuadro en `sprites_hd\`. Sin el original, usa la de `sprites\` al doble y en HD se verá igual que en Pixel. Para rehacer una hoja HD que ya existe, agrega `--forzar`.
5. **Si es una especie nueva**, agrégala en `Mascota.cs` (ver "Especies nuevas" más abajo).

Las hojas que todavía no existan no rompen nada: el juego sigue usando los sprites que ya están en `sprites\`.

### Qué hace `preparar_arte.py`

Lee cada `.png` de `arte\` y escribe su versión en tamaño real en `sprites\`:

- **Deshace el escalado.** Cada píxel del arte es un bloque de 8×8. El script toma el color del centro de cada bloque, sin mezclar colores. Una hoja de 1024×512 queda en 128×64.
- **Quita el fondo.** Se vuelve transparente todo píxel con alfa menor a 128 y todo color magenta o casi magenta (rojo y azul mayores a 235, verde menor a 40; por ejemplo `#FF00FF`). Otros colores de fondo no se quitan: pide siempre fondo transparente o magenta.
- **Arma la tira de la criatura.** Corta los 8 cuadros de 32×32 (4 columnas × 2 filas), baja cada uno para que los pies queden en la misma línea y los pone en una tira de 256×64.
- **Efectos, íconos y objetos** (`efectos_*`, `*_efectos`, `iconos`, `objetos`…) se guardan tal cual, ya reducidos. `carrera.png` además se limpia de rayas sueltas arriba de cada celda.
- **Arenas:** `arenas.png` usa bloques de 4×4 y se corta en 4 fondos de 128×128 (`arena_brasa`, `arena_marea`, `arena_bosque`, `arena_tormenta`).
- **Revisa la cuadrícula.** Imprime una línea por hoja con su "uniformidad": revisa uno de cada 3 bloques en cada eje y da el porcentaje de esos bloques que son de un solo color por dentro. Si sale baja, la cuadrícula salió chueca o los píxeles borrosos. El script no la corrige: vuelve a generar esa hoja.
- **Hoja de contacto.** Con `-Sprites` también crea `vista_codex.png` (todas las criaturas juntas, al doble), que termina en `vista\`.

Las hojas extra de una criatura (por ejemplo `brasa_2_brasito_reposo.png` o `_acciones.png`) siguen el mismo formato de 8 cuadros. Si faltan, el juego usa los cuadros de siempre.

### Especies nuevas

Las especies viven en el constructor `static Especie()` de `Mascota.cs`. Cada línea evolutiva es una llamada a `Agregar` con exactamente 8 formas, en este orden:

huevo, bebé, niño, adulto bueno, adulto malo, perfecto bueno, perfecto malo, definitivo.

Cada forma se escribe `"nombre_de_archivo|Nombre visible"`, por ejemplo `"brasa_2_brasito|Brasito"`. El nombre de archivo es el mismo de la hoja en `arte\`, sin `.png`.

- **Rehacer una criatura:** genera su hoja con el mismo nombre de archivo y vuelve a correr `compilar.ps1 -Sprites`. No hay que tocar código.
- **Cambiar una criatura por otra:** cambia su entrada en `Agregar` y genera la hoja con el nombre nuevo.
- **Una línea nueva completa** (una quinta línea, además de brasa, marea, bosque y tormenta) es un cambio de código más grande. Hoy el juego asume 4 líneas en varios lugares:
  - En `Mascota.cs`: su nombre en `Lineas`, sus 4 ataques en `ataques`, su elemento en `Elemento`, su lugar en `Ventaja`, su ícono en `Insignia()` (hoy manda a la insignia de tormenta cualquier línea que no conozca) y sus proyectiles en `Elem.De()`.
  - `NuevoHuevo` elige la línea con `Especie.Lineas[new Random().Next(4)]`. Ese 4 está fijo: hay que cambiarlo por `Especie.Lineas.Length` o la línea nueva nunca saldrá de un huevo.
  - Su hoja `efectos_<línea>.png`.
  - Su arena: `preparar_arte.py` siempre corta `arenas.png` en 4 paneles con nombres fijos (`brasa`, `marea`, `bosque`, `tormenta`). Una arena nueva pide cambiar ese script y el prompt de arenas.
  - La hoja de contacto (`vista_codex.png`) solo incluye sprites cuyo nombre empieza con `b`, `m` o `t`. Si tu línea empieza con otra letra, ajusta esa condición en `preparar_arte.py`.

  Buscar `"brasa"` en `Mascota.cs` ayuda a encontrar casi todos estos lugares, pero no `NuevoHuevo` ni `Insignia()` en su rama final.

## Reglas de diseño

- **Solo criaturas originales.** No copies personajes, nombres ni un estilo reconocible de juegos o series existentes (por ejemplo Pokémon o Digimon). Los prompts ya lo piden; si el resultado se parece demasiado a algo conocido, genéralo de nuevo.
- **Respeta el formato del prompt:** cuadrícula de 32×32, bloques de 8×8, contorno oscuro de 1 píxel, máximo 12 colores planos, vista de lado mirando a la derecha y pies en la misma línea.
- **Ocho cuadros en el mismo orden:** quieto A, quieto B, caminar A, caminar B, preparar ataque, atacar, recibir daño y dormir. En los huevos, los cuadros van de quieto a cascarón roto.
- **Mismo personaje en todos los cuadros.** Si cambia entre cuadros, pídele en el mismo chat: *"same character, keep it identical in all 8 frames, only change the pose"*.
- Al reducirse a 32×32, los sprites pesan muy poco y no suben la memoria del juego.

## Registros y licencias

- **Registros:** los datos de cada generación (prompts usados, verificaciones) se guardan en `arte\registros\`.
- **Licencias:** el código es MIT (`LICENSE`). El arte (`arte\`, `sprites\` y `mascota.ico`) es CC BY 4.0 (`LICENSE-ARTE.md`). Se generó con el generador de imágenes de ChatGPT/Codex (OpenAI) a partir de los prompts de esta guía. Si aportas arte nuevo, queda bajo la misma licencia CC BY 4.0.

## Árbol de evolución

Cada línea: Huevo → Bebé (1 min) → Niño (1 h) → Adulto (12 h: bueno o malo según los cuidados) → Perfecto (48 h + 10 victorias) → **Definitivo** (72 h + 25 victorias, solo desde la rama buena).

El huevo de cada mascota nueva sale al azar entre las 4 líneas.

## Los prompts

Cada bloque de código es un prompt completo. El título dice el nombre exacto del archivo.

## LÍNEA BRASA (fuego)

### 1. `brasa_0_huevo.png` — Huevo Brasa (Huevo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). A warm amber egg with dark charcoal speckles and a thin glowing orange crack pattern. Frames: idle A, idle B (tilted left), wobble right, wobble left, crack starting, bigger crack with light leaking, top shell popping off, empty broken shell halves.  Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, the egg centered in each cell at the same size, frames in reading order.
```

### 2. `brasa_1_pixi.png` — Pixi (Bebé)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A tiny round mint-green blob with two small pointed ear nubs, huge sparkly eyes and pink blush, about 14 pixels tall inside the 32 grid. Its attack is a little hop-bump. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 3. `brasa_2_brasito.png` — Brasito (Niño)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A small upright ember salamander, body orange with dark coal-like plates along its back that glow at the seams, cream belly, round head, glowing yellow cheek vents that puff sparks. Short stubby tail with NO flame on it. Attack: it spits a small ember. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 4. `brasa_3_dracoryx.png` — Dracoryx (buen cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A proud bipedal young dragon, royal blue scales, pale blue chest plates, small navy bat wings folded on its back, two short golden horns curving backward, confident eyes. Attack: rears up and breathes a short cone of blue fire. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 5. `brasa_3_grumbo.png` — Grumbo (mal cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A grumpy purple slime monster that grew from neglect: droopy body with a dribbling bottom edge, lazy half-closed eyes, wide frown, a few bubbles floating inside its translucent body. Attack: belly-flops and splashes sludge. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 6. `brasa_4_aurodrake.png` — Aurodrake (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A majestic golden armored dragon, gold scales, cream chest, large crimson wing membranes spread, cyan crystal horns like a crown, a glowing sun emblem on its chest. Attack: wings flare and it fires a golden beam. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 7. `brasa_4_espectro.png` — Espectro (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A blue-grey ghost beast with a wavy tattered lower body that floats above the baseline, big empty white eyes, a wide toothy grin, cyan wisps orbiting it. Attack: lunges with a cold spectral bite. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 8. `brasa_5_solarion.png` — Solarion (definitivo) (Definitivo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: The ultimate form: a radiant sun-knight dragon standing tall, white and gold armor plates, flowing flame-like mane made of solid pixel shapes, a halo ring of small floating sun shards behind its head, piercing amber eyes. Attack: raises a blade-like tail and slashes a crescent of light. Fill most of the 32x32 grid. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```


## LÍNEA MAREA (agua)

### 9. `marea_0_huevo.png` — Huevo Marea (Huevo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). A glossy sea-blue egg with white wave stripes and tiny bubble dots. Frames: idle A, idle B (tilted), wobble right, wobble left, crack starting, water dripping from the crack, top shell popping off with a splash, empty broken shell halves. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, the egg centered in each cell at the same size, frames in reading order.
```

### 10. `marea_1_gotin.png` — Gotín (Bebé)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A tiny teardrop-shaped water baby with a curled droplet tip on top, translucent light-blue body with a white shine highlight, dot eyes and a happy little mouth. Attack: a tiny bounce that sprays a droplet. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 11. `marea_2_aletin.png` — Aletín (Niño)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A little river newt-fish hybrid standing on two short legs, teal body, frilly fin crest running from head to tail, big round eyes, cream belly. Attack: shoots a short water squirt from its mouth. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 12. `marea_3_coralix.png` — Corálix (buen cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: An elegant sea-serpent standing in an S curve, deep teal scales, pink coral branches growing from its head like antlers, a fan-shaped tail fin, white belly scales. Attack: whips a spiraling water jet. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 13. `marea_3_lodazal.png` — Lodazal (mal cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A squat swamp toad-like brute with murky green-brown skin covered in moss patches, heavy-lidded eyes, a puffed throat sac, little reeds sticking out of its back. Attack: spits a blob of mud. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 14. `marea_4_abisaurio.png` — Abisaurio (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A deep-sea armored leviathan on four legs, navy blue body with glowing cyan bioluminescent spots in a pattern, an angler-like glowing lure hanging over its head, plated jaw. Attack: the lure flashes and it fires a pressurized beam. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 15. `marea_4_neblina.png` — Neblina (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A floating mist jellyfish spirit, pale lavender translucent bell, long ribbon tentacles made of fog shapes, sleepy calm eyes, tiny stars inside its bell. Attack: tentacles whip out with a freezing mist. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 16. `marea_5_marenova.png` — Marenova (definitivo) (Definitivo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: The ultimate water form: a regal tidal dragon-whale standing upright, sapphire and white body, a crown of curling wave crests, flowing fins like a cape, a glowing pearl in its chest. Attack: summons a crashing wave in front of it. Fill most of the 32x32 grid. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```


## LÍNEA BOSQUE (planta)

### 17. `bosque_0_huevo.png` — Huevo Bosque (Huevo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). A mossy green egg with brown bark-like patches and a tiny two-leaf sprout growing from the top. Frames: idle A, idle B (sprout sways), wobble right, wobble left, crack starting, roots poking out of the crack, top shell popping off, empty broken shell halves. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, the egg centered in each cell at the same size, frames in reading order.
```

### 18. `bosque_1_brotin.png` — Brotín (Bebé)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A tiny round seed baby, light-brown seed shell body, a single bright green sprout leaf on its head, tiny feet, sleepy smiling eyes. Attack: headbutt with its leaf. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 19. `bosque_2_hojito.png` — Hojito (Niño)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A small upright mushroom-imp: cream stem body with short arms and legs, a big red-orange cap with white spots that works like a hat, a small leaf scarf around its neck, curious eyes. Attack: throws a spinning spore ball. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 20. `bosque_3_silvacorn.png` — Silvacorn (buen cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A noble forest stag-like quadruped, moss-green fur, antlers made of living branches with small leaves and flowers, white chest tuft, calm wise eyes. Attack: lowers its antlers and launches a volley of sharp leaves. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 21. `bosque_3_espinoso.png` — Espinoso (mal cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A hunched thorny bramble creature, dark green and purple vines knotted into a body, thorns sticking out everywhere, glowing red eyes in the shadow of its head, one wilted flower. Attack: lashes out with a thorny whip vine. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 22. `bosque_4_arboreo.png` — Arbóreo (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A walking ancient tree golem, thick bark body with a face carved into the trunk, glowing green eyes, a canopy of leaves on its head with a bird nest, root-like feet. Attack: stomps and roots burst from the ground. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 23. `bosque_4_marchito.png` — Marchito (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A wilted autumn scarecrow spirit made of dry orange and brown leaves, a hollow pumpkin-like head with a carved grin, crow feathers on its shoulders. Attack: blows a gust of dead leaves. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 24. `bosque_5_gaialith.png` — Gaialith (definitivo) (Definitivo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: The ultimate plant form: a towering guardian of the forest, white stone body with veins of glowing green moss, a blooming crown of flowers, crystal leaves floating around its shoulders, serene eyes. Attack: raises its hands and a giant flower blooms into a light blast. Fill most of the 32x32 grid. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```


## LÍNEA TORMENTA (eléctrico / sombra)

### 25. `tormenta_0_huevo.png` — Huevo Tormenta (Huevo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). A dark violet egg with yellow lightning-bolt stripes and tiny static sparks crackling on its surface. Frames: idle A, idle B (spark flickers), wobble right, wobble left, crack starting, electricity arcing from the crack, top shell popping off with a flash, empty broken shell halves. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, the egg centered in each cell at the same size, frames in reading order.
```

### 26. `tormenta_1_chispi.png` — Chispi (Bebé)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A tiny floating ball of static, round pale-yellow fuzzy body with a single curly antenna ending in a spark, tiny wing nubs, wide happy eyes. It hovers slightly above the baseline. Attack: zaps a tiny spark. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 27. `tormenta_2_voltin.png` — Voltín (Niño)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A small upright storm owlet, dark purple feathers with yellow zigzag patterns, oversized round goggle-like eyes, tufted ears shaped like small lightning bolts, stubby talons. Attack: flaps and releases a crackling spark ring. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 28. `tormenta_3_truenox.png` — Truenox (buen cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A heroic thunder griffin standing on its hind legs, indigo feathered body, golden lightning-shaped crest, wide wings with yellow tips, strong beak, determined eyes. Attack: raises a wing and calls down a lightning bolt. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 29. `tormenta_3_estatico.png` — Estático (mal cuidado) (Adulto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A glitchy broken-TV-static creature: a boxy grey body with a screen face showing two pixel eyes, flickering color-shifted edges (drawn as solid offset pixel bands, not blur), loose cables as legs. Attack: emits a jagged static burst. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 30. `tormenta_4_tempestad.png` — Tempestad (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A storm dragon made of dark clouds, charcoal-blue cloud body with solid pixel cloud puffs, glowing yellow eyes, lightning bolts embedded like spines along its back. Attack: opens its jaws and fires a branching lightning beam. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 31. `tormenta_4_vacio.png` — Vacío (Perfecto)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: A void wraith, a deep black and purple hooded silhouette with a starfield visible inside its cloak, two piercing magenta eyes, clawed hands of shadow. Attack: tears open a small black-hole orb in front of it. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```

### 32. `tormenta_5_zenitron.png` — Zenitron (definitivo) (Definitivo)

```
16-bit pixel art sprite sheet in the style of mid-90s handheld/SNES creature-raising RPGs. Every sprite is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise, no sub-pixel detail. 1-pixel dark outline (#1B1426), limited palette of at most 12 flat colors per creature, simple 2-tone cel shading with light from the top-left. Cute, readable silhouette that still reads at 32x32. Side view facing RIGHT, feet on the same baseline in every frame. Transparent background (if transparency is not possible use solid flat magenta #FF00FF with no shadows on it). No text, no labels, no grid lines, no frame borders, no watermark. ORIGINAL character design: it must not resemble any existing franchise creature (no Pokemon, Digimon, Yo-kai, Monster Rancher, Tamagotchi characters). Character: The ultimate storm form: a celestial thunder knight-beast, silver and royal purple armor, a crown of floating electric halos, large wings made of segmented lightning shapes, a glowing yellow core in its chest. Attack: crosses its arms and releases a giant X-shaped lightning strike. Fill most of the 32x32 grid. Layout: one 1024x512 image, a 4-column x 2-row grid of 256x256 cells, one sprite centered in each cell, same size and same character in all 8 cells. Row 1: (1) idle frame A, (2) idle frame B with a slight breathing squash, (3) walk frame A with left foot forward, (4) walk frame B with right foot forward. Row 2: (5) attack wind-up leaning back, (6) attack strike lunging forward with mouth/limb extended, (7) hurt: flinching with eyes squeezed shut, (8) sleeping curled up with eyes closed.
```


## Efectos de ataque

### 33. `efectos_brasa.png` — Efectos de ataque: fuego

```
16-bit pixel art attack effect sprite sheet for a creature RPG. Four fire attack effects, one per row, each as a 4-frame animation left to right: row 1 small ember projectile flying right; row 2 cone of flame breath expanding; row 3 golden beam growing then fading; row 4 crescent light slash. Layout: one 1024x1024 image, a 4-column x 4-row grid of 256x256 cells, one effect frame centered per cell. Effects are drawn on a 32x32 pixel grid upscaled with nearest-neighbor (each art pixel an 8x8 block), max 6 flat colors, bright core and darker outline, no blur, no glow gradients. Transparent background (or flat magenta #FF00FF). No text, no characters.
```

### 34. `efectos_marea.png` — Efectos de ataque: agua

```
16-bit pixel art attack effect sprite sheet for a creature RPG. Four water attack effects, one per row, each as a 4-frame animation left to right: row 1 water droplet squirt; row 2 spiraling water jet; row 3 mud blob splat on impact; row 4 big crashing wave. Layout: one 1024x1024 image, a 4-column x 4-row grid of 256x256 cells, one effect frame centered per cell. Effects are drawn on a 32x32 pixel grid upscaled with nearest-neighbor (each art pixel an 8x8 block), max 6 flat colors, bright core and darker outline, no blur, no glow gradients. Transparent background (or flat magenta #FF00FF). No text, no characters.
```

### 35. `efectos_bosque.png` — Efectos de ataque: planta

```
16-bit pixel art attack effect sprite sheet for a creature RPG. Four plant attack effects, one per row, each as a 4-frame animation left to right: row 1 spinning spore ball; row 2 volley of sharp leaves; row 3 thorn vine whip; row 4 roots bursting from the ground. Layout: one 1024x1024 image, a 4-column x 4-row grid of 256x256 cells, one effect frame centered per cell. Effects are drawn on a 32x32 pixel grid upscaled with nearest-neighbor (each art pixel an 8x8 block), max 6 flat colors, bright core and darker outline, no blur, no glow gradients. Transparent background (or flat magenta #FF00FF). No text, no characters.
```

### 36. `efectos_tormenta.png` — Efectos de ataque: tormenta

```
16-bit pixel art attack effect sprite sheet for a creature RPG. Four storm attack effects, one per row, each as a 4-frame animation left to right: row 1 tiny spark zap; row 2 expanding spark ring; row 3 branching lightning bolt from above; row 4 black-hole orb pulling in. Layout: one 1024x1024 image, a 4-column x 4-row grid of 256x256 cells, one effect frame centered per cell. Effects are drawn on a 32x32 pixel grid upscaled with nearest-neighbor (each art pixel an 8x8 block), max 6 flat colors, bright core and darker outline, no blur, no glow gradients. Transparent background (or flat magenta #FF00FF). No text, no characters.
```


## Extras

### 37. `arenas.png` — Fondos de batalla

```
Four 16-bit pixel art battle backgrounds for a creature RPG, 2x2 grid in one 1024x1024 image (each panel 512x512, art drawn on a 128x128 pixel grid upscaled with nearest-neighbor): top-left volcanic plateau at sunset, top-right shallow coral lagoon, bottom-left mossy forest clearing, bottom-right stormy mountain peak at night. Each has a flat oval ground platform at lower-left and another at upper-right where two creatures will stand. Limited palette, flat colors, no text, no characters.
```

### 38. `iconos.png` — Íconos de la interfaz

```
A 16-bit pixel art icon sheet, one 1024x512 image, 8x4 grid of 128x128 cells, each icon drawn on a 16x16 pixel grid upscaled nearest-neighbor, 1-pixel dark outline #1B1426, flat colors, transparent background: meat on the bone, candy, ball toy, sword (battle), broom (clean), medicine bottle, moon (sleep), sun (wake), full heart, empty heart, lightning (energy), star (level up), poop pile, sick green drop, Zz bubble, exclamation bubble, trophy, scale (weight), clock (age), sad face, happy face, angry face, music note, sparkle, then 8 element badges: fire, water, leaf, lightning, and 4 more empty cells left transparent. No text.
```


## Minijuegos

Estas hojas son opcionales: si faltan, la Resortera y el Vuelo usan un arte sencillo dibujado por el propio juego. Las texturas (bloques y columnas) deben llenar la celda completa, porque el juego recorta de ellas bloques y columnas de cualquier tamaño.

### 39. `resortera.png` — Resortera: resortera, dianas y texturas de bloques

```
16-bit pixel art prop sheet for a desktop creature game. One 1024x512 image, a 4-column x 2-row grid of 256x256 cells. Every item is drawn on a strict 32x32 pixel grid per cell and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise. Flat colors, at most 8 colors per item, simple 2-tone shading with light from the top-left. Transparent background (if transparency is not possible use solid flat magenta #FF00FF). No text, no labels, no grid lines, no frame borders, no watermark, no characters, no animals. Cells in reading order: 1) a sturdy wooden Y-shaped slingshot standing upright, handle base touching the bottom edge of the cell, the two fork tips near the top, centered, no elastic bands, 1-pixel dark outline #1B1426; 2) a round archery target with concentric red, white and gold rings on a small wooden easel stand, standing upright with the stand feet on the bottom edge, outline #1B1426; 3) the same archery target knocked over and cracked, lying flat on the bottom edge with a broken leg, outline #1B1426; 4) a small burst of dust puffs and wood splinters, centered, outline #1B1426; 5) seamless warm brown wood plank texture with grain lines and one small knot that fills the ENTIRE cell edge to edge, no outline, no empty border; 6) seamless grey stone brick texture that fills the ENTIRE cell edge to edge, no outline, no empty border; 7) seamless pale cyan crystal ice texture with diagonal shine streaks that fills the ENTIRE cell edge to edge, no outline, no empty border; 8) dark crack lines (#3A2A3A) branching across the cell on a transparent background, used as a damage overlay, nothing else in that cell.
```

### 40. `vuelo.png` — Vuelo: columnas de roca flotante

```
16-bit pixel art obstacle sheet for a side-scrolling flying mini-game. One 1024x512 image, a 4-column x 2-row grid of 256x256 cells. Every item is drawn on a strict 32x32 pixel grid per cell and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: no anti-aliasing, no blur, no gradients, no dithering noise. Flat colors, at most 8 colors per item, simple 2-tone shading with light from the top-left. Transparent background (if transparency is not possible use solid flat magenta #FF00FF). No text, no labels, no grid lines, no watermark, no characters, no pipes. Top row, left to right: four seamless VERTICAL textures for floating rock pillars, each one filling the ENTIRE cell edge to edge and tiling seamlessly from top to bottom, no outline, no empty border: 1) dark volcanic basalt with glowing orange lava veins; 2) teal sea rock with pink coral and white barnacles; 3) grey mossy stone with green vines; 4) dark violet storm crystal with light blue shine. Bottom row, in the same order: the matching wide rocky end cap for each pillar, spanning the full cell width, about 10 pixels tall, touching the TOP edge of the cell with transparent space below it, 1-pixel dark outline #1B1426.
```

### 41. `resortera2.png` — Resortera: barril, roca, globo, explosión y humo

La fila de arriba se dibuja en una cuadrícula de 16x16 (el juego la muestra del mismo tamaño que un bloque); la de abajo, en 32x32. El hilo del globo debe llegar a la orilla de abajo de su celda: ahí se amarra la diana.

```
16-bit pixel art prop sheet for a desktop slingshot mini-game. One 1024x512 image, a 4-column x 2-row grid of 256x256 cells. Transparent background (if transparency is not possible use solid flat magenta #FF00FF). No text, no labels, no grid lines, no frame borders, no watermark, no characters, no animals. Flat colors, at most 8 colors per item, simple 2-tone shading with light from the top-left, 1-pixel dark outline #1B1426, no anti-aliasing, no blur, no gradients, no dithering noise. TOP ROW: each item is drawn on a strict 16x16 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 16x16 square block, filling its cell: 1) a small wooden powder barrel standing upright with two dark iron hoops, a red band around the middle and a little yellow spark symbol painted on it, filling the cell; 2) a round grey boulder with a lighter top-left side and a few green moss pixels on top, almost filling the cell; 3) a round red party balloon in the upper two thirds of the cell with a white shine pixel, and its thin light grey string hanging straight down to touch the BOTTOM edge of the cell; 4) the same balloon popped: a few torn red rubber scraps scattered in the cell, no string. BOTTOM ROW: each item is drawn on a strict 32x32 pixel grid and upscaled with nearest-neighbor so each art pixel is a perfect 8x8 square block: 5) a bright cartoon explosion burst, a yellow and white core with orange and red spiky flames radiating out, centered, filling most of the cell; 6) a puffy cloud of grey-violet smoke made of three overlapping round puffs, centered; 7) empty, fully transparent; 8) empty, fully transparent.
```

---
Total: 41 hojas principales (las hojas extra no tienen prompt aquí). Puedes ir agregándolas poco a poco: las que falten en `arte\` siguen usando el sprite que ya está en `sprites\`.
