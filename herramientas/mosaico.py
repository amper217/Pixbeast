# Mosaico de las 17 hojas de pelea de una especie, para revisar de un vistazo lo que hizo Codex.
# Uso (desde la carpeta de Pixbeast): python herramientas/mosaico.py <carpeta_salida> brasa_3_dracoryx [otra_especie ...]
# Deja <carpeta_salida>/mos_<especie>.png.
import sys
from PIL import Image, ImageDraw
hojas=["vuelo","combate","combate2","correr","punos","patadas","agarre","recibir","danio","defensa","remate","aereo","elemento","bordes","llaves","esquivas","emociones"]
for esp in sys.argv[2:]:
    m=Image.new("RGBA",(4*320,5*170),(200,200,210,255)); d=ImageDraw.Draw(m)
    for k,h in enumerate(hojas):
        try: im=Image.open(f"arte/{esp}_{h}.png").convert("RGBA").resize((320,160),Image.NEAREST)
        except Exception as e: continue
        x=(k%4)*320; y=(k//4)*170
        m.alpha_composite(im,(x,y+10)); d.text((x+2,y),h,fill=(0,0,0,255))
    m.save(f"{sys.argv[1]}/mos_{esp}.png")
