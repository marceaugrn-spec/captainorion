"""Extrait du corps de base MakeHuman (données CC0, domaine public) ce dont l'atelier a besoin.
   python3 -I extraire-corps.py <dossier makehuman/makehuman/data> <sortie corps.bin>
   À refaire seulement pour ajouter un réglage : le résultat est rangé dans le dépôt."""
import json, struct, sys, zlib
from array import array
D, OUT = sys.argv[1], sys.argv[2]; NV = 14992                       # corps, repères d'articulations, yeux, cils
V, VT, F, g = [], [], {}, None
for l in open(D + '/3dobjs/base.obj'):
    if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
    elif l.startswith('g '): g = l.split()[1]
    elif l.startswith('f '): F.setdefault(g, []).append([int(x.split('/')[0]) - 1 for x in l.split()[1:]])
R = json.load(open(D + '/rigs/default.mhskel')); W = json.load(open(D + '/rigs/default_weights.mhw'))['weights']
os_ = list(R['bones']); noms = {n: i for i, n in enumerate(os_)}
poids = [[] for _ in range(NV)]
for n, l in W.items():
    for v, w in l:
        if v < NV: poids[v].append((w, noms[n]))
SI, SW = array('B'), array('B')
for p in poids:
    p = sorted(p, reverse=True)[:4]; t = sum(w for w, _ in p) or 1
    for k in range(4): SI.append(p[k][1] if k < len(p) else 0); SW.append(round(p[k][0] / t * 255) if k < len(p) else 0)
cibles = []
for s in ('male', 'female'):
    for e in ('caucasian', 'african', 'asian'):
        for a in ('young', 'old'): cibles.append((f'{e}-{s}-{a}', f'macrodetails/{e}-{s}-{a}'))
    for a in ('young', 'old'):
        for m in ('minmuscle', 'averagemuscle', 'maxmuscle'):
            for w in ('minweight', 'averageweight', 'maxweight'):
                if m != 'averagemuscle' and w != 'averageweight': continue
                cibles.append((f'universel-{s}-{a}-{m}-{w}', f'macrodetails/universal-{s}-{a}-{m}-{w}'))
    cibles.append((f'ideal-{s}', f'macrodetails/proportions/{s}-young-averagemuscle-averageweight-idealproportions'))
L = lambda d, s: [(x, f'{d}/{x}') for x in s.split()]
cibles += L('head', 'head-oval head-round head-square head-rectangular head-triangular head-invertedtriangular head-diamond head-fat-decr head-fat-incr head-scale-depth-decr head-scale-depth-incr head-scale-horiz-decr head-scale-horiz-incr head-scale-vert-decr head-scale-vert-incr head-age-decr head-age-incr')
cibles += L('forehead', 'forehead-nubian-decr forehead-nubian-incr forehead-scale-vert-decr forehead-scale-vert-incr forehead-temple-decr forehead-temple-incr forehead-trans-backward forehead-trans-forward')
cibles += L('eyebrows', 'eyebrows-angle-down eyebrows-angle-up eyebrows-trans-backward eyebrows-trans-down eyebrows-trans-forward eyebrows-trans-up')
for c in ('l', 'r'):
    cibles += L('eyes', ' '.join(f'{c}-eye-{x}' for x in 'bag-decr bag-incr corner1-down corner1-up corner2-down corner2-up epicanthus-in eyefold-down eyefold-up eyefold-convex eyefold-concave height1-decr height1-incr height2-decr height2-incr height3-decr height3-incr scale-decr scale-incr trans-in trans-out trans-up trans-down'.split()))
    cibles += L('ears', ' '.join(f'{c}-ear-{x}' for x in 'scale-decr scale-incr wing-decr wing-incr lobe-incr rot-backward'.split()))
    cibles += L('cheek', ' '.join(f'{c}-cheek-{x}' for x in 'bones-decr bones-incr inner-decr inner-incr volume-decr volume-incr trans-up trans-down'.split()))
cibles += L('nose', 'nose-base-down nose-base-up nose-curve-concave nose-curve-convex nose-flaring-decr nose-flaring-incr nose-greek-decr nose-greek-incr nose-hump-decr nose-hump-incr nose-nostrils-width-decr nose-nostrils-width-incr nose-point-down nose-point-up nose-point-width-decr nose-point-width-incr nose-scale-depth-decr nose-scale-depth-incr nose-scale-horiz-decr nose-scale-horiz-incr nose-scale-vert-decr nose-scale-vert-incr nose-volume-decr nose-volume-incr nose-width1-decr nose-width1-incr nose-width2-decr nose-width2-incr nose-width3-decr nose-width3-incr')
cibles += L('mouth', 'mouth-angles-down mouth-angles-up mouth-cupidsbow-decr mouth-cupidsbow-incr mouth-dimples-in mouth-dimples-out mouth-laugh-lines-in mouth-laugh-lines-out mouth-lowerlip-height-decr mouth-lowerlip-height-incr mouth-lowerlip-volume-decr mouth-lowerlip-volume-incr mouth-scale-horiz-decr mouth-scale-horiz-incr mouth-scale-vert-decr mouth-scale-vert-incr mouth-trans-up mouth-trans-down mouth-upperlip-height-decr mouth-upperlip-height-incr mouth-upperlip-volume-decr mouth-upperlip-volume-incr')
cibles += L('chin', 'chin-bones-decr chin-bones-incr chin-cleft-incr chin-height-decr chin-height-incr chin-jaw-drop-decr chin-jaw-drop-incr chin-prognathism-decr chin-prominent-decr chin-prominent-incr chin-width-decr chin-width-incr')
cibles += L('neck', 'neck-double-incr neck-scale-horiz-decr neck-scale-horiz-incr neck-scale-depth-decr neck-scale-depth-incr')
cibles += [('exp-' + x, 'expression/units/caucasian/' + x) for x in 'eye-left-closure eye-right-closure eye-left-slit eye-right-slit mouth-corner-puller mouth-upward-retraction mouth-parling eyebrows-left-up eyebrows-right-up eyebrows-left-down eyebrows-right-down'.split()]
corps, tete = bytearray(), {'sommets': NV, 'os': [], 'cibles': {}, 'faces': {}}
def pose(b):
    p = len(corps); corps.extend(b)
    if len(corps) & 3: corps.extend(bytes(4 - (len(corps) & 3)))
    return p
tete['P'] = pose(array('f', [x for v in V[:NV] for x in v]).tobytes()); tete['SI'] = pose(SI.tobytes()); tete['SW'] = pose(SW.tobytes())
for k, n in (('body', 'corps'), ('helper-l-eye', 'oeilG'), ('helper-r-eye', 'oeilD'), ('helper-l-eyelashes-1', 'cilG1'), ('helper-l-eyelashes-2', 'cilG2'), ('helper-r-eyelashes-1', 'cilD1'), ('helper-r-eyelashes-2', 'cilD2')):
    q = array('H', [i for f in F[k] for i in (f if len(f) == 4 else [*f, f[2]])]); tete['faces'][n] = [pose(q.tobytes()), len(q)]
J = R['joints']
for n in os_:
    b = R['bones'][n]; tete['os'].append([n, noms.get(b['parent'], -1), J[b['head']], J[b['tail']]])
for nom, f in cibles:
    idx, d = array('H'), []
    for l in open(f'{D}/targets/{f}.target'):
        p = l.split()
        if len(p) != 4 or l[0] == '#': continue
        i, x = int(p[0]), [float(q) for q in p[1:]]
        if i < NV and max(map(abs, x)) > 4e-4: idx.append(i); d.append(x)
    m = max((abs(q) for x in d for q in x), default=1) or 1; tete['cibles'][nom] = [pose(idx.tobytes()), pose(array('h', [round(q / m * 32767) for x in d for q in x]).tobytes()), len(idx), m / 32767]
j = json.dumps(tete, separators=(',', ':')).encode(); j += b' ' * (-len(j) % 4)
open(OUT, 'wb').write(zlib.compress(struct.pack('<I', len(j)) + j + bytes(corps), 9)); print(len(cibles), 'réglages,', round((len(j) + len(corps)) / 1e6, 2), 'Mo bruts')
