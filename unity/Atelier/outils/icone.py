"""Icône de l'application : portrait d'Adam photographié au banc, posé sur un ciel d'aurore.
   python3 icone.py <avec.png> <sans.png>   (deux photos identiques, avec puis sans Adam)"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets'); N = 1024
a, b = [np.asarray(Image.open(p).convert('RGB').resize((N * 2, N * 2), Image.LANCZOS), float) / 255 for p in sys.argv[1:3]]
d = np.abs(a - b).max(2); m = Image.fromarray((np.clip((d - .02) / .05, 0, 1) * 255).astype('uint8')).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(1.6))
al = np.asarray(m, float) / 255
y, x = np.mgrid[0:N * 2, 0:N * 2] / (N * 2.); mel = lambda p, q, t: p + (q - p) * t[..., None]; c = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
f = mel(c('#071430'), c('#1d5a86'), np.clip(y / .78, 0, 1) ** 1.3)
for k, (h, am, fr, ph, co, fo) in enumerate([(.36, .07, 5.2, .4, '#35e6a4', .95), (.26, .05, 7.4, 2.2, '#3fb7e8', .6), (.47, .05, 4.1, 4.0, '#7a6bf0', .5)]):
    l = h + am * np.sin(x * fr + ph) + am * .4 * np.sin(x * fr * 2.7 + ph * 2); t = l - y; r = np.where(t > 0, np.exp(-t / .16), np.exp(t / .018)) * (.78 + .22 * np.sin(x * 46 + 3 * np.sin(x * 11 + k))) * fo; f += c(co) * r[..., None]
g = np.random.default_rng(4)
def cretes(pts, ombre, clair, s):
    global f; g = np.random.default_rng(s); X = x[0]; l = np.interp(X, *zip(*pts)) + sum(.012 / 1.8 ** i * np.interp(X * 9 * 2 ** i, np.arange(400), g.random(400) - .5) for i in range(5)); k = np.clip((y - l[None]) * N * 2 / 2.5, 0, 1)
    pente = np.gradient(np.interp(X, *zip(*pts))); face = np.clip(.5 + pente[None] * 900 + .25 * np.sin(x * 40 + y * 55), 0, 1); q = mel(c(clair), c(ombre), face); f = f * (1 - k[..., None]) + mel(q, c('#cfe3f1'), np.clip((y - l[None]) / .3, 0, 1)) * k[..., None]
cretes([(0, .66), (.1, .55), (.17, .6), (.27, .47), (.42, .68), (.6, .66), (.74, .5), (.83, .59), (.92, .53), (1, .62)], '#3f77a8', '#a9cde6', 7); cretes([(0, .74), (.2, .79), (.45, .85), (.7, .8), (1, .72)], '#c4dcec', '#eef6fc', 11)
f = np.clip(f, 0, 1); o = f * (1 - al[..., None]) + a * al[..., None]; im = Image.fromarray((np.clip(o, 0, 1) * 255).astype('uint8')); fl = Image.new('L', im.size, 0); D = ImageDraw.Draw(fl)
for _ in range(70): r = g.uniform(2, 9) ** 1.05; X, Y = g.uniform(0, N * 2, 2); D.ellipse((X - r, Y - r, X + r, Y + r), fill=int(g.uniform(120, 240)))
im.paste((255, 255, 255), (0, 0), fl.filter(ImageFilter.GaussianBlur(1.5))); im = im.resize((N, N), Image.LANCZOS)
im.save(os.path.join(R, 'Motel/Interface/Icone.png'))
for t in (180, 192, 512): im.resize((t, t), Image.LANCZOS).save(os.path.join(R, f'WebGLTemplates/Motel/icone-{t}.png'), optimize=True)
