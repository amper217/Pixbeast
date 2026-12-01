"""Arma sprites_hd/: las hojas de criatura con el doble de detalle (64x64 por cuadro), sacadas de las imágenes
originales de Codex (1774x887, mucho más detalladas que las hojas de 32x32 de sprites/).

Cada cuadro HD ocupa exactamente el doble del lugar que su cuadro de sprites/ (mismo encuadre, mismos pies),
así que el juego puede cambiar entre uno y otro sin mover nada. Si una hoja no tiene original, se usa la de
sprites/ al doble (vecino más cercano).

Dónde busca los originales (no van en el repositorio):
- arte/registros/*.json y *.jsonl: rutas "~\\.codex\\generated_images\\..." de cada hoja generada.
- arte/borradores/: los borradores de las hojas de pelea (ver herramientas/normalizar_borradores.py).
- --extra CARPETA: más originales con el nombre de la hoja (por ejemplo aurodrake_originales/).

Uso (desde la carpeta de Pixbeast):  python herramientas/preparar_hd.py [--extra CARPETA] [--forzar] [hoja ...]
"""
import glob
import json
import os
import sys
from collections import Counter
from PIL import Image

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ARTE, SPR, HD = (os.path.join(BASE, d) for d in ("arte", "sprites", "sprites_hd"))
CASA = os.path.expanduser("~")


def ruta(s):
    return s.replace("~", CASA).replace("\\", "/") if s else None


def originales(extras):
    src = {}
    for f in sorted(glob.glob(os.path.join(ARTE, "registros", "*.json*"))):
        try:
            if f.endswith(".jsonl"):
                items = [json.loads(l) for l in open(f, encoding="utf-8") if l.strip()]
            else:
                d = json.load(open(f, encoding="utf-8"))
                items = d if isinstance(d, list) else (d.get("assets") or d.get("files") or [])
        except Exception:
            continue
        for x in items:
            if not isinstance(x, dict):
                continue
            dest = (x.get("destination") or x.get("path") or x.get("name") or "").replace("\\", "/")
            n = dest.split("/")[-1].replace(".png", "")
            s = ruta(x.get("corrected_source") or x.get("source") or x.get("generator_source"))
            if n and s and os.path.exists(s) and (n not in src or not f.endswith(".jsonl")):
                src[n] = s
    for carpeta in extras + [os.path.join(ARTE, "borradores")]:
        for f in glob.glob(os.path.join(carpeta, "*.png")):
            src[os.path.basename(f)[:-4]] = f
    return src


def es_criatura(nombre):
    p = nombre.split("_")
    return len(p) >= 3 and p[0] in ("brasa", "marea", "bosque", "tormenta") and p[1].isdigit() and not nombre.endswith("_efectos")


def caja(im, umbral=128):
    return im.split()[3].point(lambda v: 255 if v >= umbral else 0).getbbox()


def reducir(celda, bbox, ancho, alto):
    """Lleva lo que hay en bbox a ancho x alto: cada píxel toma el color que más se repite en su bloque."""
    x0, y0, x1, y1 = bbox
    pw, ph = (x1 - x0) / float(ancho), (y1 - y0) / float(alto)
    src = celda.load()
    out = Image.new("RGBA", (ancho, alto), (0, 0, 0, 0))
    o = out.load()
    for ty in range(alto):
        for tx in range(ancho):
            bx0, by0 = x0 + int(tx * pw), y0 + int(ty * ph)
            bx1, by1 = max(bx0 + 1, x0 + int((tx + 1) * pw)), max(by0 + 1, y0 + int((ty + 1) * ph))
            cuenta, total = Counter(), 0
            for y in range(by0, min(by1, y1)):
                for x in range(bx0, min(bx1, x1)):
                    p = src[x, y]
                    total += 1
                    if p[3] >= 128:
                        cuenta[(p[0] >> 3 << 3, p[1] >> 3 << 3, p[2] >> 3 << 3)] += 1
            if total and sum(cuenta.values()) * 2 >= total:
                o[tx, ty] = cuenta.most_common(1)[0][0] + (255,)
    return out


def hoja_hd(nombre, original):
    s32 = Image.open(os.path.join(SPR, nombre + ".png")).convert("RGBA")
    hoja = Image.new("RGBA", (s32.size[0] * 2, s32.size[1] * 2), (0, 0, 0, 0))
    if original is None:
        return s32.resize(hoja.size, Image.NEAREST), "sin original"
    org = Image.open(original).convert("RGBA")
    w, h = org.size
    cw, ch = w / 4.0, h / 2.0
    for i in range(min(8, s32.size[0] // 32)):
        b32 = caja(s32.crop((i * 32, 0, i * 32 + 32, 32)), 1)
        if not b32:
            continue
        celda = org.crop((int(round((i % 4) * cw)), int(round((i // 4) * ch)), int(round((i % 4 + 1) * cw)), int(round((i // 4 + 1) * ch))))
        bo = caja(celda)
        if not bo:
            continue
        x0, y0, x1, y1 = b32
        c = reducir(celda, bo, (x1 - x0) * 2, (y1 - y0) * 2)
        hoja.paste(c, (i * 64 + x0 * 2, y0 * 2), c)
    # Paleta común de la hoja: hasta 32 colores (las orillas de Codex traen muchos tonos casi iguales).
    alfa = hoja.split()[3]
    rgb = hoja.convert("RGB").quantize(32, method=Image.Quantize.MEDIANCUT).convert("RGB")
    rgb.putalpha(alfa)
    return rgb, "ok"


def main():
    forzar = "--forzar" in sys.argv
    extras, pedidos, args = [], [], sys.argv[1:]
    while args:
        a = args.pop(0)
        if a == "--extra" and args: extras.append(args.pop(0))
        elif not a.startswith("--"): pedidos.append(a)
    os.makedirs(HD, exist_ok=True)
    src = originales(extras)
    nombres = pedidos or sorted(f[:-4] for f in os.listdir(SPR) if f.endswith(".png") and es_criatura(f[:-4]))
    sin = []
    for n in nombres:
        destino = os.path.join(HD, n + ".png")
        if os.path.exists(destino) and not forzar:
            continue
        hoja, estado = hoja_hd(n, src.get(n))
        hoja.save(destino, optimize=True)
        if estado != "ok": sin.append(n)
    print("listas %d hojas HD en sprites_hd/; sin original (al doble): %s" % (len(nombres), ", ".join(sin) or "ninguna"))


if __name__ == "__main__":
    main()
