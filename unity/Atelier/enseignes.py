# Enseignes peintes : une image par texte. Usage : python3 enseignes.py
import os, random, re
from PIL import Image, ImageDraw, ImageFont
ICI = os.path.dirname(os.path.abspath(__file__)); SORTIE = os.path.join(ICI, '..', 'Assets', 'Motel', 'Art', 'Enseignes'); POLICE = os.path.join(ICI, '..', 'Assets', 'Motel', 'Interface', 'Polices', 'OleoScript-Bold.ttf')
BOIS, CREME = '#3b2417', '#ffe7b8'
def nom(t): return re.sub(r'[^a-z0-9]+', '_', t.lower()).strip('_')
def peindre(t, fond, encre, w, h, bois=False, k=.56):
    random.seed(t); s = 2; im = Image.new('RGB', (w * s, h * s), fond); vei = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(vei)
    if bois:
        for _ in range(110):
            y = random.random() * h * s; a = int(255 * random.uniform(.05, .17)); pts = [(x, y + 7 * s * __import__('math').sin(x / (w * s) * 6.28 + y)) for x in range(0, w * s + 40, 40)]; d.line(pts, fill=(20, 10, 4, a), width=random.randint(1, 5))
    im.paste(Image.alpha_composite(im.convert('RGBA'), vei).convert('RGB')); d = ImageDraw.Draw(im); m = int(h * .06 * s); d.rectangle([m, m, w * s - m, h * s - m], outline=encre, width=max(2, int(h * .025 * s)))
    px = h * k * s
    while True:
        f = ImageFont.truetype(POLICE, int(px)); b = d.textbbox((0, 0), t, font=f, anchor='mm')
        if b[2] - b[0] <= w * s - m * 5: break
        px *= .95
    d.text((w * s / 2, h * s * .52), t, font=f, fill=encre, anchor='mm'); im.resize((w, h), Image.LANCZOS).save(os.path.join(SORTIE, nom(t) + '.png'))
os.makedirs(SORTIE, exist_ok=True)
for t, f, e, w, h, b in [('Le Motel d’Adam', BOIS, CREME, 1024, 256, 1), ('La Table d’Adam', BOIS, CREME, 1024, 256, 1), ('Motel d’Adam', BOIS, CREME, 1024, 256, 1), ('Magasin', BOIS, CREME, 1024, 256, 1), ('Station', '#a23f30', '#f4f7fa', 1024, 384, 0)]: peindre(t, f, e, w, h, b)
for c in ['101', '102', '103', '104', '105', '106', '107', '108', 'C1', 'C2', 'C3', 'C4']: peindre(c, BOIS, CREME, 256, 160, 1, .62)
print(len(os.listdir(SORTIE)), 'enseignes')
