"""Puts pictures side by side. uv run --with pillow python Tools/sheet.py <out.jpg> <columns> <pictures...>"""
import sys
from PIL import Image
out, cols, *names = sys.argv[1:]; cols = int(cols); ims = [Image.open(n).convert('RGB') for n in names]; w = 2000//cols; h = int(w*ims[0].height/ims[0].width); o = Image.new('RGB', (w*cols, h*-(-len(ims)//cols)))
for i, m in enumerate(ims): o.paste(m.resize((w, h)), (i % cols*w, i//cols*h))
o.save(out, quality=90)
