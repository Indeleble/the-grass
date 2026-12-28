# SPIKE — NO PARA PRODUCCIÓN / Une capturas por encuadre para compararlas / 2026-12-28
import sys
from PIL import Image, ImageDraw
folder, out, cams, variants = sys.argv[1], sys.argv[2], sys.argv[3].split(','), sys.argv[4].split(',')
w, h = 960, 540
sheet = Image.new('RGB', (w * len(variants), h * len(cams)))
for r, cam in enumerate(cams):
    for c, v in enumerate(variants):
        im = Image.open(f'{folder}/{cam}-{v}.png').convert('RGB').resize((w, h), Image.LANCZOS)
        ImageDraw.Draw(im).text((8, 8), f'{cam} | {v}', fill='white', stroke_width=2, stroke_fill='black', font_size=22)
        sheet.paste(im, (c * w, r * h))
sheet.save(out, quality=88)
