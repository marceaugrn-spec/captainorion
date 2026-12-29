#!/usr/bin/env python3
"""Fabrique les textures du jeu (calculées, sauf celles de Scans/ : photographies CC0 préparées par scans.py).
Pour chaque matière : _c couleur, _n relief (normal map OpenGL), _m masque (R = occlusion, V = brillance, B = part teintée par le modèle).
Usage : python3 textures.py [dossier] [matière…]"""
import sys, os, math, shutil, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image, ImageDraw, ImageFilter
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '../Assets/Motel/Art/Textures~')
N = 1024

# ---------- bruits qui se répètent sans couture ----------
def rng(s): return np.random.default_rng(s)
def bruit(s, f0=4, f1=256, pente=1.0, ax=1.0, ay=1.0, n=N):
    """Bruit filtré : fréquences entre f0 et f1, énergie en 1/f^pente, étiré par ax (horizontal) et ay (vertical)."""
    fx = np.fft.fftfreq(n) * n * ax; fy = np.fft.fftfreq(n) * n * ay; F = np.hypot(*np.meshgrid(fx, fy)); m = (F >= f0 * .5) & (F <= f1 * 2)
    a = np.zeros_like(F); a[m] = F[m] ** -pente * np.exp(-(F[m] / f1) ** 2) * (1 - np.exp(-(F[m] / f0) ** 4)); z = np.fft.ifft2(np.fft.fft2(rng(s).standard_normal((n, n))) * a).real
    return (z - z.mean()) / (z.std() + 1e-9)
def n01(z, k=2.2): return np.clip(z / (2 * k) + .5, 0, 1)
def ech(img, x, y):
    """Lecture bilinéaire répétée de img aux positions x, y (pixels)."""
    n = img.shape[0]; x = np.mod(x, n); y = np.mod(y, n); x0 = np.floor(x).astype(int) % n; y0 = np.floor(y).astype(int) % n; x1 = (x0 + 1) % n; y1 = (y0 + 1) % n; fx = x - np.floor(x); fy = y - np.floor(y)
    if img.ndim == 3: fx = fx[..., None]; fy = fy[..., None]
    return (img[y0, x0] * (1 - fx) + img[y0, x1] * fx) * (1 - fy) + (img[y1, x0] * (1 - fx) + img[y1, x1] * fx) * fy
def cellules(pts, n=N, etire=(1, 1), k=2):
    """Voronoï répété : renvoie les k distances et l'indice de la cellule la plus proche."""
    from scipy.spatial import cKDTree
    P = np.concatenate([pts + [dx, dy] for dx in (-n, 0, n) for dy in (-n, 0, n)]) * etire; t = cKDTree(P); Y, X = np.mgrid[0:n, 0:n]; d, i = t.query(np.stack([X.ravel() * etire[0], Y.ravel() * etire[1]], 1), k=k, workers=1)
    return [d[:, j].reshape(n, n) for j in range(k)], (i[:, 0] % len(pts)).reshape(n, n), (i[:, 1] % len(pts)).reshape(n, n)
def lisse(a, b, x): t = np.clip((x - a) / (b - a + 1e-9), 0, 1); return t * t * (3 - 2 * t)
def flou(z, r): f = np.fft.fftfreq(z.shape[0]) * 2 * np.pi; G = np.exp(-.5 * (f[:, None] ** 2 + f[None, :] ** 2) * r * r); return np.fft.ifft2(np.fft.fft2(z) * G).real
def cavite(h, r=10, k=1.0): return np.clip(1 - np.clip(flou(h, r) - h, 0, None) * k, 0, 1)
def hexc(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)]) / 255.
def rampe(t, *cols):
    """Dégradé de couleurs : cols = (position, '#rrggbb')…"""
    p = [c[0] for c in cols]; C = np.array([hexc(c[1]) for c in cols]); return np.stack([np.interp(t, p, C[:, i]) for i in range(3)], -1)
def normale(h, force):
    """h en « pixels de hauteur » ; repère OpenGL (vert vers le haut)."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * force; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * force; l = np.sqrt(dx * dx + dy * dy + 1); return np.stack([-dx / l, dy / l, 1 / l], -1) * .5 + .5
def ecrire(nom, c, h, force, ao, brill, teinte=1.0, taille=None):
    os.makedirs(OUT, exist_ok=True); n = c.shape[0]; full = lambda v: np.broadcast_to(np.asarray(v, float), (n, n))
    im = [Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)) for a in (c, normale(h, force), np.stack([full(ao), full(brill), full(teinte)], -1))]
    for i, s, q in zip(im, 'cnm', (90, 93, 88)):
        if taille and s != 'x': i = i.resize((taille, taille), Image.LANCZOS)
        if s == 'm': i = i.resize((i.width // 2,) * 2, Image.LANCZOS)
        i.save(os.path.join(OUT, f'{nom}_{s}.jpg'), quality=q, subsampling=0)

# ---------- bois ----------
def fil(s, dens=26, noeuds=5, n=N):
    """Fil du bois vertical : veines, fibres et nœuds. Renvoie (veine 0..1, fibre, carte des nœuds)."""
    Y, X = np.mgrid[0:n, 0:n].astype(float); r = rng(s); w = bruit(s, 1, 12, 1.6, 1, 4.5) * 15 + bruit(s + 1, 6, 40, 1.2, 1, 7) * 3; K = np.zeros((n, n)); D = np.zeros((n, n))
    for _ in range(noeuds):
        cx, cy, q = r.random() * n, r.random() * n, 7 + r.random() * 9; dx = (X - cx + n / 2) % n - n / 2; dy = (Y - cy + n / 2) % n - n / 2; g = np.exp(-(dx / (q * 3.4)) ** 2 - (dy / (q * 6)) ** 2); D += np.sign(dx) * g * q * 1.7; d = np.hypot(dx, dy / 1.5); K = np.maximum(K, lisse(q, q * .62, d) * (.75 + .25 * np.sin(d * 1.3)))
    ph = (X + w - D) * dens / n * 2 * np.pi; v = .5 + .5 * np.sin(ph + 1.4 * bruit(s + 2, 2, 20, 1.2, 1, 6)); v = v ** 1.8; f = bruit(s + 3, 30, 420, .35, 1, 26); return v * (1 - K * .5), f, K
def planches(s, nb, jeu=4, biseau=5, noeuds=7, joints=0, dens=30, decal=True):
    """Planches verticales : veine, fibre, nœuds, hauteur, indice et bord."""
    v, f, K = fil(s, dens, noeuds); Y, X = np.mgrid[0:N, 0:N]; r = rng(s + 9); b = N / nb; i = (X / b).astype(int) % nb; u = X - i * b; off = r.integers(0, N, nb); vx = r.integers(0, N, nb)
    if decal: yy = (Y + off[i]) % N; xx = (X + vx[i]) % N; v, f, K = v[yy, xx], f[yy, xx], K[yy, xx]
    e = np.minimum(u, b - u); idx = i
    if joints: # bouts de planches décalés
        L = N / joints; q = (Y + off[i]) % N; j = (q / L).astype(int); w = q - j * L; e = np.minimum(e, np.minimum(w, L - w) + jeu * .4); idx = i * joints + j
    bord = lisse(jeu * .5, jeu * .5 + biseau, e); ton = r.random(nb * max(1, joints))[idx]; bomb = -((u / b - .5) * 2) ** 2 * r.uniform(-.2, 1, nb)[i]; return v, f, K, bord, ton, bomb, idx
def mat_bardage():
    """Bardage peint, un peu usé par le froid (la teinte vient du modèle)."""
    nb = 9; v, f, K, bord, ton, bomb, idx = planches(11, nb, 6, 7, 6); Y, X = np.mgrid[0:N, 0:N]; b = N / nb; u = X % b
    use = bruit(21, 3, 60, 1.1, 1, 2.2) * .7 + f * .35 + v * .5 - bord * .55 + K * .6; ecaille = lisse(1.35, 1.6, use + bruit(22, 60, 300, .4) * .22)
    p = .86 + .06 * (ton - .5) * 2 + .022 * f + .03 * bruit(23, 2, 14, 1.2); peint = np.stack([p, p * .992, p * .98], -1); nu = rampe(v * .7 + n01(f) * .3, (0, '#8d857b'), (.5, '#756c61'), (1, '#544a40')); c = peint * (1 - ecaille[..., None]) + nu * ecaille[..., None]
    clou = np.zeros((N, N))
    for q in (.28, .72):
        for z in (.18, .68): d = np.hypot(u - b * q, ((Y / N - z) * N)); clou = np.maximum(clou, lisse(4.4, 3.2, d))
    c = c * (.42 + .58 * bord[..., None]) * (1 - clou[..., None] * .4); h = bord * 7 + bomb * 2.2 + f * .22 + v * .55 - ecaille * .8 - clou * 1.6
    ecrire('bardage', c, h, .62, cavite(h, 9, .1) * (.3 + .7 * bord), .28 - ecaille * .16 + .05 * (1 - v), 1 - ecaille * .9)
def mat_bois(nom, s, nb, cols, brill, joints=0, jeu=3, vernis=.0, dens=26, noeuds=8):
    v, f, K, bord, ton, bomb, idx = planches(s, nb, jeu, 4, noeuds, joints, dens); t = np.clip(v * .55 + n01(f) * .3 + (ton - .5) * .38 + .12 * n01(bruit(s + 5, 2, 12, 1.2)), 0, 1); c = rampe(t, *cols); c = c * (1 - K[..., None] * np.array([.45, .58, .68])) * (.34 + .66 * bord[..., None]); h = bord * 5 + bomb * .9 + f * .2 - v * .4 + K * .5
    ecrire(nom, c, h, .5, .35 + .65 * bord, brill + vernis * (1 - v * .4) + .03 * f, 1)
def mat_rondins():
    """Surface d'un rondin écorcé : fil horizontal, fentes de séchage."""
    v, f, K = fil(41, 12, 9); fente = lisse(1.75, 2.3, bruit(43, 5, 70, .8, 1, 15) + .25 * f); t = np.clip(v * .5 + n01(f) * .35 + .3 * n01(bruit(44, 1, 6, 1)), 0, 1); c = rampe(t, (0, '#f2dcb8'), (.45, '#d9b483'), (.8, '#b98a58'), (1, '#8e6239')); c *= (1 - K[..., None] * np.array([.4, .52, .6])) * (1 - fente[..., None] * .72); h = f * .35 + v * .8 - fente * 6 + K * 1.4
    c, h, ao = c.transpose(1, 0, 2), h.T, (1 - fente * .7).T; ecrire('rondins', c, h, .5, ao, .22, 1)
def mat_bardeaux():
    """Tavaillons de cèdre grisés."""
    Y, X = np.mgrid[0:N, 0:N].astype(float); r = rng(51); R = 8; H = N / R; row = (Y / H).astype(int); w = Y - row * H; c = np.zeros((N, N, 3)); h = np.zeros((N, N)); bord = np.ones((N, N)); v, f, K = fil(52, 40, 0)
    for j in range(R):
        ed = [0];
        while ed[-1] < N - 60: ed.append(ed[-1] + r.uniform(58, 118))
        ed[-1] = N; ed = np.array(ed); m = row == j; k = np.searchsorted(ed, X[m], 'right') - 1; k = np.clip(k, 0, len(ed) - 2); a, b = ed[k], ed[k + 1]; to = r.random(len(ed))[k]; long = r.uniform(-9, 5, len(ed))[k]; e = np.minimum(X[m] - a, b - X[m]); u = w[m] / H; bas = np.clip(((H + long - 6) - w[m]) / 5, 0, 1); t = np.clip(.45 * v[m] + .3 * n01(f[m]) + (to - .5) * .6 + .18, 0, 1)
        c[m] = rampe(t, (0, '#a39a8d'), (.4, '#857a6c'), (.75, '#665a4c'), (1, '#4b4036')) * (.62 + .38 * lisse(1, 5, e))[:, None] * (.5 + .5 * bas)[:, None]; h[m] = u * 9 * bas + lisse(0, 4, e) * 3 + to * 2.4 + f[m] * .5 - v[m] * .7; bord[m] = lisse(0, 7, e) * bas * lisse(0, 22, w[m] + 5)
    ecrire('bardeaux', c, h, .55, .3 + .7 * bord, .16, 1)
def mat_ecorce():
    """Écorce d'épicéa : écailles et fissures."""
    r = rng(61); P = np.stack([r.random(900) * N, r.random(900) * N], 1); w = bruit(62, 3, 30, 1.1) * 9; (d0, d1), i, _ = cellules(P, N, (1, .42)); g = lisse(0, 9, d1 - d0 + bruit(63, 20, 160, .6) * 2.2); t = np.clip(r.random(900)[i] * .5 + n01(bruit(64, 10, 260, .6)) * .5, 0, 1); c = rampe(t, (0, '#8c7a6b'), (.5, '#6d594b'), (1, '#4a3a30')) * (.38 + .62 * g[..., None]); lich = lisse(1.0, 1.7, bruit(65, 4, 50, 1)); c = c * (1 - lich[..., None] * .45) + np.array([.50, .53, .46]) * lich[..., None] * .45; h = g * 9 + r.random(900)[i] * 4 + bruit(66, 30, 300, .5) * .7
    ecrire('ecorce', c, h, .6, .3 + .7 * g, .1, 1)

# ---------- pierre, enduits, carrelages ----------
def mat_pierre():
    """Mur de pierres de granit, joints creux."""
    r = rng(71); pts = []; R = 9
    for j in range(R):
        nb = r.integers(5, 8); x0 = r.random()
        for i in range(nb): pts.append([(i + x0 + r.uniform(-.2, .2)) / nb * N % N, (j + .5 + r.uniform(-.2, .2)) / R * N])
    P = np.array(pts); Y, X = np.mgrid[0:N, 0:N]; (d0, d1), i, _ = cellules(P, N, (.72, 1)); wx = bruit(72, 4, 60, 1.1) * 4; e = ech(d1 - d0, X + wx, Y + bruit(73, 4, 60, 1.1) * 4); g = lisse(5, 26, e); m = lisse(3, 9, e); rd = r.random((len(P), 4)); q = rd[i]; q = ech(q, X + wx, Y + 0.) if False else q
    grain = bruit(74, 60, 420, .25); mou = bruit(75, 6, 70, 1); t = np.clip(q[..., 0] * .6 + n01(mou) * .32 + n01(grain) * .18, 0, 1); c = rampe(t, (0, '#b9b6b1'), (.35, '#97989a'), (.7, '#7a7d82'), (1, '#5b5e64')); ch = (q[..., 1] > .72)[..., None]; c = np.where(ch, c * np.array([1.08, .99, .88]), c); mort = rampe(n01(bruit(76, 20, 300, .6)), (0, '#8a857d'), (1, '#6b675f')); c = c * m[..., None] + mort * (1 - m[..., None]); h = g * 15 + (q[..., 2] - .5) * 6 * m + mou * 1.1 * m + grain * .35
    ecrire('pierre', c * (.45 + .55 * lisse(0, 20, e))[..., None], h, .6, .25 + .75 * lisse(0, 22, e), .2 * m + .06 + .05 * n01(grain), 1)
def mat_platre():
    a = bruit(81, 2, 30, 1.5); b = bruit(82, 14, 160, .9, 1, 1.4); c0 = .93 + a * .012 + b * .008; ecrire('platre', np.stack([c0, c0 * .994, c0 * .985], -1), a * 1.6 + b * .7, .34, 1, .14 + .02 * b, 1)
def dalles(s, nb, cols, brill, jeu, bis, grain, force, joint, quin=False, creux=.6):
    Y, X = np.mgrid[0:N, 0:N].astype(float); b = N / nb; j = (Y / b).astype(int); xx = X + (j % 2) * b * .5 * quin; i = (xx / b).astype(int) % nb; u = xx % b; v = Y % b; e = np.minimum(np.minimum(u, b - u), np.minimum(v, b - v)); m = lisse(jeu, jeu + 2, e); g = lisse(jeu, jeu + bis, e); r = rng(s); to = r.random((nb, nb))[j, i]; q = bruit(s + 1, 3, 80, 1.1); f = bruit(s + 2, 50, 400, .3); c = rampe(np.clip(to * .45 + n01(q) * .45 + n01(f) * .1, 0, 1), *cols); c = c * m[..., None] + hexc(joint) * (1 - m[..., None]) * (.9 + .1 * n01(f)[..., None]); ti = r.uniform(-1, 1, (2, nb, nb)); h = g * 6 + grain * (q * 1.1 + f * .4) + m * (ti[0][j, i] * (u / b - .5) + ti[1][j, i] * (v / b - .5)) * 1.3
    return c, h, force, 1 - creux * (1 - g), brill * m + .08 * (1 - m) - .05 * n01(q) * grain
def mat_faience(): ecrire('faience', *dalles(91, 12, [(0, '#f6f9fa'), (.6, '#e9eff1'), (1, '#dbe4e8')], .78, 2.4, 7, .06, .2, '#c3cbce', creux=.18))
def mat_ardoise(): ecrire('ardoise', *dalles(95, 4, [(0, '#707983'), (.5, '#59626c'), (1, '#424a53')], .42, 3, 7, 1.0, .5, '#363c43', True))
def mat_gres(): ecrire('gres', *dalles(99, 5, [(0, '#d3c9b8'), (.5, '#bdb19d'), (1, '#a3967f')], .4, 3.2, 8, .5, .45, '#857c6e'))
def mat_roche():
    """Granit fracturé pour la montagne et les rochers."""
    a = bruit(101, 2, 60, 1.35); b = bruit(102, 8, 300, .85); st = bruit(103, 2, 40, 1.1, 3.2, 1); r = rng(104); P = r.random((70, 2)) * N; Y, X = np.mgrid[0:N, 0:N]; (d0, d1), i, _ = cellules(P); e = ech(d1 - d0, X + a * 18, Y + st * 18); cr = lisse(0, 7, e); pl = ech(r.random(70)[i], X + a * 18, Y + st * 18); h = a * 9 + st * 5 + b * 2.4 + cr * 7 + pl * 12; t = np.clip(.45 + st * .13 + b * .1 + (pl - .5) * .35, 0, 1); c = rampe(t, (0, '#a7a7a6'), (.4, '#85878a'), (.75, '#686b70'), (1, '#4b4f55')) * (.5 + .5 * cr[..., None]); ecrire('roche', c, h, .42, cavite(h, 14, .035) * (.45 + .55 * cr), .16 + .04 * b, 1)
def mat_beton(): a = bruit(111, 2, 60, 1.2); b = bruit(112, 40, 420, .2); c = np.clip(.6 + a * .035 + b * .02, 0, 1); ecrire('beton', np.stack([c, c * 1.005, c * 1.01], -1), a * 1.2 + b * .5, .4, 1, .16, 1)

# ---------- neige, glace, route ----------
def mat_neige():
    v = bruit(121, 2, 16, 1.4, 1, 2.2); g = bruit(122, 90, 480, .05); m = bruit(123, 14, 90, 1.0); c0 = .945 + v * .008 + m * .006 + g * .006; h = v * 5.5 + m * 1.5 + g * .42; ecrire('neige', np.stack([c0 * .982, c0 * .994, np.minimum(c0 * 1.012, 1)], -1), h, .5, cavite(h, 8, .03), np.clip(.24 + .12 * (g > 2.35), 0, 1), 1)
def mat_tassee():
    """Neige tassée sale, avec plaques de verglas et traces de pneus."""
    Y, X = np.mgrid[0:N, 0:N]; a = bruit(131, 2, 40, 1.2); g = bruit(132, 60, 420, .2); v = bruit(133, 2, 12, 1.2, 4, 1); tr = np.zeros((N, N))
    for cx in (150, 330, 640, 800): u = (X + bruit(134 + cx, 1, 4, 1.5, 1, 1)[:, :1] * 14 - cx + N / 2) % N - N / 2; p = lisse(44, 34, np.abs(u)); ch = .5 + .5 * np.sign(np.sin((Y + np.abs(u) * .8) * 2 * np.pi / 32)); tr = np.maximum(tr, p * (.45 + .55 * ch))
    gl = lisse(.7, 1.5, a + .3 * v); t = n01(a * .6 + g * .25); c = rampe(t, (0, '#cfd6dd'), (.5, '#dfe5ea'), (1, '#eef2f5')); sal = lisse(-.3, 1.6, bruit(140, 3, 50, 1.1)) * .3; c = c * (1 - sal[..., None] * np.array([.42, .38, .34])) * (1 - tr[..., None] * .13); c = c * (1 - gl[..., None] * .4) + np.array([.60, .68, .75]) * gl[..., None] * .4; h = a * 2.4 + g * .7 * (1 - gl) - tr * 3.4; ecrire('tassee', c, h, .5, 1 - tr * .25, .2 + gl * .5, 1)
def mat_glace():
    """Glace de lac : fissures blanches, bulles, zones givrées."""
    r = rng(151); Y, X = np.mgrid[0:N, 0:N]; w1, w2 = bruit(152, 2, 24, 1.3) * 16, bruit(153, 2, 24, 1.3) * 16; F = np.zeros((N, N)); L = np.zeros((N, N))
    for k, (nb, la, fo) in enumerate(((9, 3.2, 1), (34, 1.7, .7), (110, 1.0, .4))): (d0, d1), i, j = cellules(r.random((nb, 2)) * N); ac = r.random((nb, nb)); ac = np.maximum(ac, ac.T)[i, j] > (.25, .45, .6)[k]; e = ech(d1 - d0, X + w1, Y + w2); vv = ech(ac.astype(float), X + w1, Y + w2); F = np.maximum(F, lisse(la * 2.2, la * .3, e) * fo * vv); L = np.maximum(L, np.exp(-e / (la * 9)) * fo * .5 * vv)
    B = np.zeros((N, N))
    for _ in range(260): cx, cy, q = r.random() * N, r.random() * N, r.uniform(1.5, 7); a, b = int(cx), int(cy); s = 10; yy, xx = np.mgrid[b - s:b + s, a - s:a + s]; d = np.hypot(xx - cx, yy - cy); B[yy % N, xx % N] = np.maximum(B[yy % N, xx % N], lisse(q, q * .55, d) * .8)
    p = n01(bruit(154, 2, 20, 1.4)); c = rampe(p, (0, '#2f6079'), (.45, '#4d8aa4'), (.8, '#7fb2c6'), (1, '#a9cfdc')); W = np.clip(F * .9 + L * .55 + B * .55, 0, 1)[..., None]; c = c * (1 - W) + np.array([.90, .96, .98]) * W; h = -F * 1.6 + bruit(155, 3, 60, 1.2) * .5; ecrire('glace', c, h, .4, 1, np.clip(.9 - F * .4 - B * .1, 0, 1), 1)
def mat_eau(): h = bruit(161, 5, 60, 1.3) * 3 + bruit(162, 12, 120, 1.1) * 1.0; c0 = np.full((N, N), .5); ecrire('eau', np.stack([c0] * 3, -1), h, .5, 1, .95, 1, 512)

# ---------- tissus, peau, poils ----------
def mat_parka():
    """Toile technique : armure fine et carreaux de renfort."""
    Y, X = np.mgrid[0:N, 0:N].astype(float); T = 2 * np.pi / N; a = np.sin(X * T * 128) * np.cos(Y * T * 64) ; b = np.sin(Y * T * 128) * np.cos(X * T * 64); w = np.maximum(a, b); g = np.maximum(lisse(3, 1, np.abs((X % 128) - 64)), lisse(3, 1, np.abs((Y % 128) - 64))); pl = bruit(171, 2, 18, 1.5, 1, 1); c0 = .9 + w * .03 + pl * .012 + bruit(172, 30, 300, .4) * .008 - g * .04; ecrire('parka', np.stack([c0] * 3, -1), w * 1.1 + g * 1.3 + pl * 2.6, .5, 1 - .12 * (w < -.2), .3, 1, 512)
def mat_tricot():
    """Maille de laine torsadée."""
    Y, X = np.mgrid[0:N, 0:N].astype(float); nx, ny = 16, 20; b, l = N / nx, N / ny; u = (X % b) / b - .5; s = np.sign(u); v = ((Y / l + np.abs(u) * 1.5) % 1) - .5; d = np.hypot((np.abs(u) - .25) / .24, v / .56); m = np.clip(1 - d ** 2, 0, 1) ** .5; fi = np.sin((v * 5 + np.abs(u) * 11) * 2 * np.pi); po = bruit(181, 80, 480, .1); c0 = .58 + .36 * m + .03 * fi * m + .03 * po; ecrire('tricot', np.stack([c0] * 3, -1), m * 10 + fi * .7 * m + po * .5, .55, .4 + .6 * m, .06, 1, 512)
def mat_jean():
    Y, X = np.mgrid[0:N, 0:N].astype(float); d = np.sin((X * 128 + Y * 64) * 2 * np.pi / N); f = bruit(191, 40, 480, .2, 1, 8); u = bruit(192, 2, 14, 1.4); c0 = .8 + d * .07 + f * .05 + u * .035; ecrire('jean', np.stack([c0] * 3, -1), d * 1.2 + f * .5, .5, 1, .12, 1, 512)
def mat_cuir():
    r = rng(201); (d0, d1), i, _ = cellules(r.random((2600, 2)) * N); g = lisse(0, 6, d1 - d0); u = bruit(202, 2, 30, 1.2); c0 = .72 + .16 * g + u * .03 + r.random(2600)[i] * .05; ecrire('cuir', np.stack([c0] * 3, -1), g * 4 + u * 1.5, .5, .6 + .4 * g, .38 + .08 * g, 1, 512)
def mat_fourrure():
    f = bruit(211, 20, 480, .35, 1, 14); m = bruit(212, 3, 24, 1, 1, 2); c0 = np.clip(.74 + f * .1 + m * .07, 0, 1); ecrire('fourrure', np.stack([c0] * 3, -1), f * 1.8 + m * 3, .6, n01(m) * .5 + .5, .1, 1, 512)
def mat_peau():
    r = rng(221); (d0, d1), i, _ = cellules(r.random((9000, 2)) * N); g = lisse(0, 4, d1 - d0); u = bruit(222, 3, 40, 1.1); c0 = .955 + u * .012; ecrire('peau', np.stack([c0, c0 * (1 - .008 * u), c0 * (1 - .008 * u)], -1), g * 1.1 + u * .5, .4, 1, .36 + .04 * u, 1, 512)
def mat_metal(): f = bruit(231, 30, 480, .2, 1, 40); a = bruit(232, 2, 40, 1.2); c0 = .8 + f * .02 + a * .02; ecrire('metal', np.stack([c0] * 3, -1), f * .5 + a * .3, .4, 1, .62 + a * .05 + f * .02, 1, 512)

# ---------- branches de sapin (image découpée) ----------
def mat_uni(): f = bruit(301, 40, 480, .3); a = bruit(302, 2, 30, 1.2); c0 = .86 + f * .012 + a * .012; ecrire('uni', np.stack([c0] * 3, -1), f * .35, .25, 1, .5, 1, 512)
def rameau(s, W, H, neige):
    """Une branche d'épicéa vue de dessus, base en bas : tige, rameaux et milliers d'aiguilles, neige posée dessus."""
    r = rng(s); S = 2; im = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); ht = Image.new('L', im.size, 0); dh = ImageDraw.Draw(ht); sn = Image.new('L', im.size, 0); ds = ImageDraw.Draw(sn); cx = W * S / 2
    G = [(38, 62, 44), (46, 74, 50), (55, 86, 56), (66, 97, 62), (34, 54, 42), (78, 108, 70)]
    def aiguilles(p0, p1, L, dens, prof):
        dx, dy = p1[0] - p0[0], p1[1] - p0[1]; l = math.hypot(dx, dy) + 1e-6; a = math.atan2(dy, dx); nb = int(l / dens)
        for k in range(nb):
            t = (k + r.random()) / nb; x, y = p0[0] + dx * t, p0[1] + dy * t
            for c in (-1, 1):
                b = a + c * r.uniform(.45, 1.05); q = L * r.uniform(.7, 1.1) * (1 - .35 * t ** 3); g = G[r.integers(len(G))]; f = .75 + .5 * prof * r.random() + .12; col = tuple(int(min(255, v * f)) for v in g); d.line((x, y, x + math.cos(b) * q, y + math.sin(b) * q), fill=col + (255,), width=int(r.integers(3, 5))); dh.line((x, y, x + math.cos(b) * q, y + math.sin(b) * q), fill=int(90 + 110 * r.random()), width=4)
    bout = H * S * .035; base = H * S * .995; nb = 12; tw = []
    for k in range(nb):
        t = k / nb; y = base - (base - bout) * (.05 + t * .9); larg = W * S * .5 * (1 - t) ** .9 * min(1, .42 + 3.6 * t) + 12 * S
        for c in (-1, 1): L = larg * r.uniform(.72, 1.12); a = r.uniform(.66, .92); tw.append(((cx, y), (cx + c * L * math.cos(a), y - L * math.sin(a)), t))
    for p0, p1, t in tw:
        d.line((*p0, *p1), fill=(74, 56, 42, 255), width=3 * S); aiguilles(p0, p1, 17 * S, 1.5 * S, .5); L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); a = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
        for q in np.arange(.3, .9, 36 * S / max(L, 1)):
            x, y = p0[0] + (p1[0] - p0[0]) * q, p0[1] + (p1[1] - p0[1]) * q
            for c in (-1, 1): b = a + c * r.uniform(.6, .85); l2 = L * .3 * (1 - q) + 9 * S; aiguilles((x, y), (x + math.cos(b) * l2, y + math.sin(b) * l2), 13 * S, 1.7 * S, .8)
    aiguilles((cx, base), (cx, bout), 16 * S, 1.6 * S, 1); d.line((cx, base, cx, H * S * .3), fill=(82, 62, 46, 255), width=5 * S)
    for p0, p1, t in tw + [((cx, base), (cx, bout), .3)]:
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        for k in range(int(L / (5 * S))):
            if r.random() > neige: continue
            q = r.random() ** .8 * .95; w = r.uniform(3, 9) * S * (.75 + q * .4); x = p0[0] + (p1[0] - p0[0]) * q + r.normal() * 3 * S; y = p0[1] + (p1[1] - p0[1]) * q + r.normal() * 3 * S; ds.ellipse((x - w, y - w * .75, x + w, y + w * .75), fill=255)
    f = lambda i: np.asarray(i.resize((W, H), Image.LANCZOS)).astype(float) / 255; C = f(im); hh = f(ht.filter(ImageFilter.GaussianBlur(1.5 * S))); sm = f(sn.filter(ImageFilter.GaussianBlur(2.2 * S))); k = bruit(s + 1, 12, 200, .7)[:H, :W]; sm = lisse(.38, .62, sm + k * .07); return C, hh, sm
def mat_sapin():
    """Planche de 4 branches : deux enneigées, deux presque nues. Transparence dans un PNG à part de la couleur étalée."""
    W, H = 512, 512; A = np.zeros((N, N, 4)); h = np.zeros((N, N)); S = np.zeros((N, N))
    for k, (s, ng) in enumerate(((301, .95), (302, .8), (303, .42), (304, .2))):
        C, hh, sm = rameau(s, W - 24, H - 12, ng); y, x = (k // 2) * H + 8, (k % 2) * W + 12; A[y:y + H - 12, x:x + W - 24] = C; h[y:y + H - 12, x:x + W - 24] = hh; S[y:y + H - 12, x:x + W - 24] = sm
    a = np.maximum(A[..., 3], S); ng = rampe(n01(flou(S, 4) * 3 - 1.5), (0, '#c9d7e6'), (1, '#f3f7fb')); c = A[..., :3] * (1 - S[..., None]) + ng * S[..., None]
    # couleur étalée sous la découpe : pas de liseré sombre
    w = a[..., None]; ce = c * w; ww = w.copy()
    for q in (1.5, 4, 10, 30): b = np.stack([flou(ce[..., i], q) for i in range(3)], -1); bw = np.clip(flou(ww[..., 0], q), 1e-4, None)[..., None]; c = np.where(w > .5, c, np.where(bw > .02, b / bw, c)) if q == 1.5 else np.where((w > .5) | (done > 0), c, np.where(bw > .02, b / bw, c)); done = (bw[..., :1] > .02).astype(float) if q == 1.5 else np.maximum(done, (bw[..., :1] > .02))
    os.makedirs(OUT, exist_ok=True); Image.fromarray((np.clip(np.concatenate([c, a[..., None]], -1), 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, 'sapin_c.png'), optimize=True)
    hh = h * 5 + flou(S, 3) * 9 + S * 4; Image.fromarray((normale(hh, .7) * 255).astype(np.uint8)).save(os.path.join(OUT, 'sapin_n.jpg'), quality=92, subsampling=0); Image.fromarray((np.stack([np.clip(.55 + h * .5 + S * .3, 0, 1), .22 + .1 * S, S], -1) * 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, 'sapin_m.jpg'), quality=90)

M = {k[4:]: v for k, v in list(globals().items()) if k.startswith('mat_') and k != 'mat_bois'}
M['pin'] = lambda: mat_bois('pin', 31, 7, [(0, '#f0d3a2'), (.4, '#dcb27c'), (.75, '#c08f59'), (1, '#99683c')], .34, 2, 3, .22, 24, 10)
M['plancher'] = lambda: mat_bois('plancher', 34, 8, [(0, '#a58a6d'), (.4, '#856b51'), (.75, '#644d39'), (1, '#443224')], .3, 2, 4, .12, 28, 9)
M['bois'] = lambda: mat_bois('bois', 37, 5, [(0, '#f6e6cb'), (.45, '#e0c59e'), (.8, '#c4a077'), (1, '#9c7650')], .26, 0, 3, .1, 22, 5)
SCANS = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Scans')   # matières photographiées préparées par scans.py
for k in {f[:-6] for f in (os.listdir(SCANS) if os.path.isdir(SCANS) else []) if f.endswith('_c.jpg')}: M[k] = lambda k=k: [shutil.copyfile(f'{SCANS}/{k}_{s}.jpg', os.path.join(OUT, f'{k}_{s}.jpg')) for s in 'cnm']
def faire(k): os.makedirs(OUT, exist_ok=True); M[k](); return k
if __name__ == '__main__':
    L = sys.argv[2:] or list(M)
    with ProcessPoolExecutor(max_workers=min(4, os.cpu_count() or 2)) as ex:
        for k in ex.map(faire, L): print('  ', k, flush=True)
    import json   # couleur moyenne linéaire : sert à compenser les teintes posées sur les sommets
    moy = {}
    for k in M:
        f = os.path.join(OUT, k + '_c.jpg')
        if os.path.exists(f): a = np.asarray(Image.open(f).resize((64, 64), Image.BOX)).astype(float) / 255; moy[k] = [round(float(v), 4) for v in np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4).mean((0, 1))]
    json.dump(moy, open(os.path.join(OUT, 'moyennes.json'), 'w'), indent=0)
