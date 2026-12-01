"""Convierte los borradores de Codex (arte/borradores/*.png, de cualquier tamaño y con miles de colores)
en hojas listas para preparar_arte.py: 1024x512, 4x2 celdas, cada sprite en una cuadrícula de 32x32 escalada x8,
transparencia binaria y la paleta de la hoja base de la especie (arte/<especie>.png, máximo 12 colores).

El generador de imágenes no puede entregar ese formato exacto; este script lo hace. Reglas:
- Una escala común para las 8 poses de la hoja (el cuadro más grande cabe en 30x30), así no cambian de tamaño.
- Cada píxel final toma el color que más se repite en su bloque, si el bloque está al menos medio lleno.
- Cada color se cambia por el más parecido de la paleta de la especie.
- Si la hoja final ya existe en arte/, no la toca (usa --forzar para rehacerla).

Uso (desde la carpeta de Pixbeast):  python herramientas/normalizar_borradores.py [--forzar] [nombre.png ...]
"""
import os
import sys
from collections import Counter
from PIL import Image

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ARTE = os.path.join(BASE, "arte")
BORRADORES = os.path.join(ARTE, "borradores")
LADO, ESCALA, MAXIMO = 32, 8, 30


def paleta(especie):
    """Los colores opacos más usados de la hoja base de la especie (máximo 12)."""
    ruta = os.path.join(ARTE, especie + ".png")
    if not os.path.exists(ruta):
        return None
    im = Image.open(ruta).convert("RGBA")
    datos = im.get_flattened_data() if hasattr(im, "get_flattened_data") else im.getdata()
    c = Counter(p[:3] for p in datos if p[3] >= 128)
    return [col for col, _ in c.most_common(12)]


def cercano(col, pal):
    return min(pal, key=lambda p: (p[0] - col[0]) ** 2 + (p[1] - col[1]) ** 2 + (p[2] - col[2]) ** 2)


def celdas(im):
    w, h = im.size
    cw, ch = w / 4.0, h / 2.0
    for i in range(8):
        x0, y0 = int(round((i % 4) * cw)), int(round((i // 4) * ch))
        x1, y1 = int(round((i % 4 + 1) * cw)), int(round((i // 4 + 1) * ch))
        yield im.crop((x0, y0, x1, y1))


def recuadro(celda):
    """Recuadro de lo opaco (alfa >= 128), sin contar motas sueltas de menos de 0.3% del área."""
    a = celda.split()[3].point(lambda v: 255 if v >= 128 else 0)
    return a.getbbox()


def pixelar(celda, bbox, paso, pal):
    """Reduce lo que hay en bbox a bloques de 'paso' píxeles: color mayoritario de cada bloque."""
    x0, y0, x1, y1 = bbox
    w = max(1, int(round((x1 - x0) / paso)))
    h = max(1, int(round((y1 - y0) / paso)))
    src = celda.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    o = out.load()
    for ty in range(h):
        for tx in range(w):
            bx0, by0 = x0 + int(tx * paso), y0 + int(ty * paso)
            bx1, by1 = min(x1, x0 + int((tx + 1) * paso)), min(y1, y0 + int((ty + 1) * paso))
            cuenta, total = Counter(), 0
            for y in range(by0, max(by0 + 1, by1)):
                for x in range(bx0, max(bx0 + 1, bx1)):
                    p = src[x, y]
                    total += 1
                    if p[3] >= 128:
                        cuenta[(p[0] // 8 * 8, p[1] // 8 * 8, p[2] // 8 * 8)] += 1
            if total and sum(cuenta.values()) * 2 >= total:
                col = cuenta.most_common(1)[0][0]
                o[tx, ty] = cercano(col, pal) + (255,) if pal else col + (255,)
    return out


def normalizar(ruta_borrador, destino):
    nombre = os.path.basename(ruta_borrador)[:-4]
    partes = nombre.split("_")
    especie = "_".join(partes[:3])
    pal = paleta(especie)
    im = Image.open(ruta_borrador).convert("RGBA")
    cs = list(celdas(im))
    cajas = [recuadro(c) for c in cs]
    mayor = max([max(b[2] - b[0], b[3] - b[1]) for b in cajas if b] or [1])
    paso = mayor / float(MAXIMO)          # píxeles del borrador por píxel de la hoja final
    hoja = Image.new("RGBA", (LADO * 4, LADO * 2), (0, 0, 0, 0))
    for i, (c, b) in enumerate(zip(cs, cajas)):
        if not b:
            continue
        s = pixelar(c, b, paso, pal)
        # Centrado a lo ancho y con los pies a 1 píxel del borde de abajo de la celda.
        x = (i % 4) * LADO + (LADO - s.size[0]) // 2
        y = (i // 4) * LADO + LADO - 1 - s.size[1]
        hoja.paste(s, (x, max((i // 4) * LADO, y)), s)
    hoja.resize((LADO * 4 * ESCALA, LADO * 2 * ESCALA), Image.NEAREST).save(destino)
    return especie, pal is not None, round(paso, 2)


def main():
    forzar = "--forzar" in sys.argv
    pedidos = [a for a in sys.argv[1:] if not a.startswith("--")]
    if not os.path.isdir(BORRADORES):
        print("No hay carpeta arte/borradores/.")
        return
    nombres = pedidos or sorted(f for f in os.listdir(BORRADORES) if f.endswith(".png"))
    for f in nombres:
        destino = os.path.join(ARTE, f)
        if os.path.exists(destino) and not forzar:
            print("ya existe, no la toco:", f)
            continue
        especie, con_paleta, paso = normalizar(os.path.join(BORRADORES, f), destino)
        print("lista: %s (paleta de %s: %s, %.2f px por pixel)" % (f, especie, "si" if con_paleta else "NO, sin hoja base", paso))


if __name__ == "__main__":
    main()
