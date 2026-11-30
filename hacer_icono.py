# Crea mascota.ico (16 a 256 px) a partir del cuadro de reposo de un sprite, sin difuminar los píxeles.
import os, sys
from PIL import Image

BASE = os.path.dirname(os.path.abspath(__file__))
especie = sys.argv[1] if len(sys.argv) > 1 else "brasa_2_brasito"
hoja = Image.open(os.path.join(BASE, "sprites", especie + ".png")).convert("RGBA")
cuadro = hoja.crop((0, 0, 32, 32))
cuadro = cuadro.crop(cuadro.getbbox())
lado = max(cuadro.size) + 2
base = Image.new("RGBA", (lado, lado), (0, 0, 0, 0))
base.paste(cuadro, ((lado - cuadro.size[0]) // 2, (lado - cuadro.size[1]) // 2))

def tamano(n):
    f = n // lado
    if n / lado >= 3 or (f >= 1 and n / lado - f > 0.5):   # grande: llenar con vecino más cercano
        return base.resize((n, n), Image.NEAREST)
    if f >= 1:   # escala entera: píxeles nítidos
        g = base.resize((lado * f, lado * f), Image.NEAREST)
        out = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        out.paste(g, ((n - g.size[0]) // 2, (n - g.size[1]) // 2))
        return out
    return base.resize((n, n), Image.LANCZOS)

tamanos = [16, 24, 32, 48, 64, 128, 256]
imgs = [tamano(n) for n in tamanos]
imgs[-1].save(os.path.join(BASE, "mascota.ico"), sizes=[(n, n) for n in tamanos], append_images=imgs[:-1])
imgs[-1].save(os.path.join(BASE, "vista_icono.png"))
print("lado", lado, "->", tamanos)
