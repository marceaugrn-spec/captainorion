#!/usr/bin/env python3
"""Matières photographiées (PBR) de Poly Haven, licence CC0 : couleur, relief, occlusion et rugosité mesurés sur de vraies surfaces.
Chacune est redressée, accordée à la teinte moyenne attendue par les modèles, puis rangée dans Scans/ (gardé dans le dépôt : l'usine n'a pas besoin du site).
Usage : python3 scans.py <dossier de téléchargement> [matière…]      puis textures.py les reprend à la place des matières calculées."""
import sys, os, subprocess, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
import textures as T
ICI = os.path.dirname(os.path.abspath(__file__)); SCANS = os.path.join(ICI, 'Scans'); N = 1024
# matière : (scan, quarts de tour, saturation gardée, contraste, relief, uniformisation des grandes taches, brillance moyenne ou None, moyenne voulue ou None = celle de la matière calculée)
S = {
    'bardage': ('blue_painted_planks', 1, 0, .9, 1, .5, .34, (.84, .83, .81)), 'lambris': ('wood_floor_worn', 1, .55, .95, 1.1, .5, .36, (.80, .72, .62)), 'bois': ('oak_wood_planks', 1, .5, 1.25, 1.2, .4, .3, (.80, .71, .60)),
    'pin': ('wood_planks', 1, .8, 1.05, 1.2, .3, .38, (.74, .60, .44)), 'plancher': ('wood_floor', 0, .9, 1.25, 1.2, .3, .42, (.47, .36, .27)), 'bardeaux': ('roof_slates_02', 0, .8, 1, 1.2, .3, None, None), 'ecorce': ('pine_bark', 0, .3, 1, 1.2, .4, None, None),
    'pierre': ('stone_wall', 0, .3, 1.1, 1.3, .5, None, (.56, .56, .57)), 'platre': ('painted_plaster_wall', 0, .3, .8, 1.2, .8, None, None), 'ardoise': ('stone_tiles_02', 0, .8, 1.1, 1.3, .4, .36, (.40, .42, .45)), 'gres': ('floor_tiles_04', 0, .5, 1, 1, .3, None, None),
    'roche': ('rock_face_03', 0, .22, 1.2, 1.4, .5, None, (.44, .45, .47)), 'beton': ('concrete_floor_02', 0, .3, .8, 1, .6, None, None), 'tassee': ('snow_field_aerial', 0, .3, .48, 1.3, .3, .42, (.83, .87, .92)), 'cuir': ('leather_white', 0, .2, 1, 1.4, .8, None, None), 'fourrure': ('curly_teddy_natural', 0, .3, 1, 1.2, .5, None, None),
}
def prendre(dl, scan, carte):
    f = os.path.join(dl, f'{scan}_{carte}.jpg')
    if not os.path.exists(f):
        for q in {'diff': ('diff', 'diffuse', 'col', 'color', 'col_1', 'coll1')}.get(carte, (carte,)):   # le nom de la carte de couleur varie d'un scan à l'autre
            if subprocess.run(['curl', '-sSf', '-m', '90', '--retry', '2', '-A', 'texture-fetch/1.0', '-o', f + '.tmp', f'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/{scan}/{scan}_{q}_2k.jpg'], capture_output=True).returncode == 0: os.replace(f + '.tmp', f); break
        else: raise SystemExit(f'introuvable : {scan} {carte}')
    return np.asarray(Image.open(f).convert('RGB').resize((N, N), Image.LANCZOS)).astype(np.float32) / 255
def moyenne(k):
    f = os.path.join(T.OUT, k + '_c.jpg'); return np.asarray(Image.open(f).convert('RGB').resize((64, 64), Image.BOX)).astype(float).mean((0, 1)) / 255
def etaler(v, r): return np.stack([T.flou(v[..., i].astype(float), r) for i in range(v.shape[-1])], -1)
def convertir(a):
    dl, k = a; scan, tours, sat, con, rel, uni, bri, but = S[k]; c, n, m = (prendre(dl, scan, q) for q in ('diff', 'nor_gl', 'arm')); teinte = np.ones((N, N)); ao, brill = m[..., 0], 1 - m[..., 1]; brut = c.copy()
    lum = c @ np.array([.3, .59, .11]); large = T.flou(lum.astype(float), 90)[..., None]; c = c * (1 - uni + uni * lum.mean() / np.clip(large, .02, None)); lum = (c @ np.array([.3, .59, .11]))[..., None]
    but = np.array(but if but else moyenne(k)); c = lum + (c - lum) * sat; c = c * (but / c.mean((0, 1))); c = but + (c - but) * con
    if k == 'bardage':          # là où la peinture a sauté, on voit le bois gris : la couleur du modèle ne s'y pose pas
        teinte = T.lisse(-.005, .05, T.flou((brut[..., 2] - brut[..., 0]).astype(float), 1.2)); l = (brut @ np.array([.3, .59, .11]))[..., None]; peint = l / max(1e-3, float((l[..., 0] * teinte).sum() / teinte.sum())); w = teinte[..., None]; c = np.clip(but * (1 + (peint - 1) * con), 0, 1) * w + np.clip(np.array([.50, .45, .40]) * (l / .33), 0, 1) * (1 - w)
    if bri is not None: brill = bri + (brill - brill.mean()) * .9
    v = n * 2 - 1; v[..., :2] *= rel; v /= np.linalg.norm(v, axis=-1, keepdims=True); r = [np.rot90(q, tours) for q in (c, v, ao, brill, teinte)]; c, v, ao, brill, teinte = r
    for _ in range(tours): v = np.stack([-v[..., 1], v[..., 0], v[..., 2]], -1)
    os.makedirs(SCANS, exist_ok=True); im = lambda q: Image.fromarray((np.clip(q, 0, 1) * 255 + .5).astype(np.uint8))
    im(c).save(f'{SCANS}/{k}_c.jpg', quality=88, subsampling=0); im(v * .5 + .5).save(f'{SCANS}/{k}_n.jpg', quality=90, subsampling=0); im(np.stack([ao, brill, teinte], -1)).resize((N // 2,) * 2, Image.LANCZOS).save(f'{SCANS}/{k}_m.jpg', quality=88, subsampling=0); return k
if __name__ == '__main__':
    dl = sys.argv[1]; os.makedirs(dl, exist_ok=True); T.OUT = os.path.join(ICI, '../Assets/Motel/Art/Textures~')
    with ProcessPoolExecutor(4) as ex:
        for k in ex.map(convertir, [(dl, k) for k in (sys.argv[2:] or S)]): print('  ', k, flush=True)
    open(os.path.join(SCANS, 'LICENCE.txt'), 'w').write('Matières tirées de Poly Haven (polyhaven.com), licence CC0 1.0 (domaine public) :\n' + ''.join(f'{k} : {v[0]}\n' for k, v in S.items()))
