# PROTOTIPO - NO PARA PRODUCCION. Hoja de capturas: una fila por encuadre, una columna por modo.
# python hoja.py <carpeta> <salida.jpg> <encuadres,...> <modos,...> [recorte x0,y0,x1,y1 en fracciones]
import sys
from PIL import Image, ImageDraw, ImageFont
carpeta, salida, vistas, modos = sys.argv[1], sys.argv[2], sys.argv[3].split(','), sys.argv[4].split(',')
r = [float(v) for v in sys.argv[5].split(',')] if len(sys.argv) > 5 else [0, 0, 1, 1]
nombres = {'0': 'hoy', '1': 'A literal', '2': 'A con direccion'}
ancho = 960
filas = []
for v in vistas:
    fila = []
    for m in modos:
        im = Image.open(f'{carpeta}/{v}-modo{m}.png').convert('RGB')
        im = im.crop((int(r[0]*im.width), int(r[1]*im.height), int(r[2]*im.width), int(r[3]*im.height)))
        im = im.resize((ancho, im.height * ancho // im.width), Image.LANCZOS)
        ImageDraw.Draw(im).text((10, 8), f'{v} | {nombres[m]}', fill='white', stroke_width=3, stroke_fill='black', font=ImageFont.load_default(26))
        fila.append(im)
    filas.append(fila)
alto = filas[0][0].height
hoja = Image.new('RGB', (ancho * len(modos), alto * len(vistas)))
for f, fila in enumerate(filas):
    for c, im in enumerate(fila):
        hoja.paste(im, (c * ancho, f * alto))
hoja.save(salida, quality=88)
