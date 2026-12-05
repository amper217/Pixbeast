# Convierte las hojas de Codex (arte\*.png, bloques de 8x8 px) a sprites de tamaño real en sprites\.
# Criaturas: 256x64 (8 cuadros de 32x32, pies alineados abajo). Efectos: 128x128. Arenas: 4 de 128x128. Íconos: 128x64.
import os, sys
from PIL import Image

BASE = os.path.dirname(os.path.abspath(__file__))
ARTE, OUT = os.path.join(BASE, "arte"), os.path.join(BASE, "sprites")
os.makedirs(OUT, exist_ok=True)

def fondo(px):
    r, g, b, a = px
    if a < 128: return True
    if r > 235 and g < 40 and b > 235: return True      # magenta
    return False

def muestrear(img, bloque):
    """Toma el color del centro de cada bloque: deshace el escalado sin mezclar colores."""
    img = img.convert("RGBA")
    w, h = img.size[0] // bloque, img.size[1] // bloque
    src = img.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    o = out.load()
    for y in range(h):
        for x in range(w):
            p = src[x * bloque + bloque // 2, y * bloque + bloque // 2]
            o[x, y] = (0, 0, 0, 0) if fondo(p) else (p[0], p[1], p[2], 255)
    return out

def uniformidad(img, bloque):
    """% de bloques cuyo color es igual en todo el bloque (para detectar desalineación)."""
    img = img.convert("RGBA"); src = img.load(); ok = tot = 0
    for by in range(0, img.size[1] - bloque + 1, bloque * 3):
        for bx in range(0, img.size[0] - bloque + 1, bloque * 3):
            c = src[bx + 1, by + 1]; tot += 1
            if all(src[bx + i, by + j] == c for i in range(1, bloque - 1) for j in range(1, bloque - 1)): ok += 1
    return ok * 100 // max(tot, 1)

def alinear_abajo(cuadro):
    bb = cuadro.getbbox()
    if not bb: return cuadro
    n = Image.new("RGBA", cuadro.size, (0, 0, 0, 0))
    n.paste(cuadro, (0, cuadro.size[1] - bb[3]))
    return n

def limpiar_celdas(img, lado):
    """Borra rayas sueltas arriba de cada celda: deja solo el bloque de filas de abajo (el objeto)."""
    px = img.load()
    for cy in range(0, img.size[1], lado):
        for cx in range(0, img.size[0], lado):
            filas = [y for y in range(lado) if any(px[cx + x, cy + y][3] for x in range(lado))]
            if not filas: continue
            # Desde abajo hacia arriba, el objeto termina en el primer hueco de 2 filas vacías o más.
            corte = filas[0]
            for a, b in zip(filas[::-1][1:], filas[::-1][:-1]):
                if b - a > 2: corte = b; break
            for y in range(filas[0], corte):
                for x in range(lado): px[cx + x, cy + y] = (0, 0, 0, 0)

informe = []
for nombre in sorted(os.listdir(ARTE)):
    if not nombre.endswith(".png"): continue
    ruta = os.path.join(ARTE, nombre); img = Image.open(ruta)
    base = nombre[:-4]
    if base == "arenas":
        s = muestrear(img, 4)      # 256x256: 4 paneles de 128
        for i, el in enumerate(["brasa", "marea", "bosque", "tormenta"]):
            s.crop(((i % 2) * 128, (i // 2) * 128, (i % 2) * 128 + 128, (i // 2) * 128 + 128)).save(os.path.join(OUT, "arena_" + el + ".png"))
        informe.append("%s ok uniformidad %d%%" % (nombre, uniformidad(img, 4)))
        continue
    s = muestrear(img, 8)
    if base == "carrera": limpiar_celdas(s, 32)
    # Hojas de objetos y efectos: se guardan tal cual (16x16 en 8x4, o 32x32 en 4x2).
    # <especie>_efectos.png (por ejemplo brasa_4_aurodrake_efectos) también.
    if base.startswith("efectos_") or base.endswith("_efectos") or base in ("iconos", "objetos", "objetos2", "proyectiles", "golpes_efectos", "combate_efectos2",
                                               "rayos_efectos", "hojas_efectos", "objetos_pesados", "carrera", "resortera", "resortera2", "vuelo"):
        s.save(os.path.join(OUT, base + ".png"))
    else:
        hoja = Image.new("RGBA", (256, 64), (0, 0, 0, 0))
        for i in range(8):
            c = s.crop(((i % 4) * 32, (i // 4) * 32, (i % 4) * 32 + 32, (i // 4) * 32 + 32))
            hoja.paste(alinear_abajo(c), (i * 32, 0))
        hoja.save(os.path.join(OUT, base + ".png"))
    informe.append("%s %dx%d uniformidad %d%%" % (nombre, s.size[0], s.size[1], uniformidad(img, 8)))

print("\n".join(informe))

# Hoja de contacto para revisar (x3).
if len(sys.argv) > 1:
    hojas = sorted(f for f in os.listdir(OUT) if f[0] in "bmt" and "_" in f and not f.startswith("arena"))
    cont = Image.new("RGBA", (256 * 2 * 2 + 20, (len(hojas) + 1) // 2 * 64 * 2 + 10), (43, 58, 85, 255))
    for i, f in enumerate(hojas):
        h = Image.open(os.path.join(OUT, f)).resize((512, 128), Image.NEAREST)
        cont.paste(h, ((i % 2) * 522, (i // 2) * 128 + 5), h)
    cont.save(os.path.join(BASE, "vista_codex.png"))
