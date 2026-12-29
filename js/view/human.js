// Personnages : un squelette commun, un seul maillage par personnage. Adam a une tête sculptée à part.
import * as THREE from 'three';
import { Kit } from './kit.js';
import { MAT } from './materials.js';
const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t;
const gs = (x, y, cx, cy, sx, sy = sx) => Math.exp(-(((x - cx) / sx) ** 2) - (((y - cy) / sy) ** 2));
export const B = { root: 0, hips: 1, chest: 2, head: 3, armL: 4, foreL: 5, armR: 6, foreR: 7, legL: 8, shinL: 9, legR: 10, shinR: 11 };
const BIND = [[0, 0, 0, -1], [0, .94, 0, 0], [0, 1.1, 0, 1], [0, 1.5, 0, 2], [.205, 1.41, 0, 2], [.225, 1.13, 0, 4], [-.205, 1.41, 0, 2], [-.225, 1.13, 0, 6], [.1, .92, 0, 1], [.105, .5, 0, 8], [-.1, .92, 0, 1], [-.105, .5, 0, 10]];
const HU = .131, HY = 1.655;                      // unité et centre de la tête

// Sphère unité -> crâne. fine = relief du visage (nez, orbites, pommettes)
function deform(x, y, z, fine = 1, o = {}) {
  const f = ss(-.05, .55, z), jaw = o.jaw ?? 1; let X = x * (.79 - .15 * ss(-.35, -1, y)), Y = y, Z = z * .9;
  const k = ss(-.15, -.7, y) * (1 - ss(-.8, -1, y)); X *= 1 + .065 * k * jaw; Z += .1 * ss(-.3, -.85, y) * f; if (y < -.55) Y = -.55 + (y + .55) * .95; Z -= .05 * ss(.3, .9, y) * f;
  if (fine && z > 0) {
    const a = Math.abs(x); Z += .055 * gs(a, y, .44, -.14, .2, .16) * f; X += Math.sign(x) * .03 * gs(a, y, .55, -.16, .2, .18);
    Z -= .1 * gs(a, y, .33, .1, .15, .085) * f; Z += .035 * gs(a, y, .3, .3, .24, .07) * f;
    const nw = mix(.075, .125, ss(.15, -.16, y)), na = .27 * ss(.3, -.13, y) * (1 - ss(-.17, -.29, y)); Z += na * Math.exp(-((x / nw) ** 2)) * f; Z += .085 * gs(a, y, .135, -.185, .055, .055) * f;
    Z += .035 * gs(x, y, 0, -.44, .3, .09) * f; Z -= .03 * gs(x, y, 0, -.6, .2, .05) * f; Z += .05 * gs(x, y, 0, -.8, .22, .13) * f; Z -= .02 * gs(a, y, .37, -.36, .05, .1) * f;
  }
  return [X, Y, Z];
}
const P0 = (x, y, z, fine, o) => { const l = Math.hypot(x, y, z); return deform(x / l, y / l, z / l, fine, o); };
function surf(x, y, fine = 1) {                    // point et normale du visage aux coordonnées (x, y) de la sphère
  const z = q => Math.sqrt(Math.max(0, 1 - q[0] ** 2 - q[1] ** 2)), e = .012, a = deform(x, y, z([x, y]), fine), b = deform(x + e, y, z([x + e, y]), fine), c = deform(x, y + e, z([x, y + e]), fine);
  const n = new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]).cross(new THREE.Vector3(c[0] - a[0], c[1] - a[1], c[2] - a[2])).normalize(); return { p: new THREE.Vector3(...a), n };
}
function headGeo(ws, hs, colorAt, fine, o) {
  const g = new THREE.SphereGeometry(1, ws, hs), p = g.attributes.position, c = new Float32Array(p.count * 3);
  for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), q = deform(x, y, z, fine, o), k = colorAt(x, y, z); p.setXYZ(i, ...q); c.set([k.r, k.g, k.b], i * 3); }
  g.setAttribute('color', new THREE.BufferAttribute(c, 3)); g.computeVertexNormals();
  const n = g.attributes.normal, W = ws + 1; for (let j = 0; j <= hs; j++) { const a = j * W, b = a + ws, v = [n.getX(a) + n.getX(b), n.getY(a) + n.getY(b), n.getZ(a) + n.getZ(b)], l = Math.hypot(...v) || 1; for (const i of [a, b]) n.setXYZ(i, v[0] / l, v[1] / l, v[2] / l); } return g;
}
const C = c => new THREE.Color(c), _a = new THREE.Vector3(), _b = new THREE.Vector3(), _up = new THREE.Vector3(0, 1, 0), _q = new THREE.Quaternion(), _e = new THREE.Euler();
function hair(k, p, dir, len, r, col) { const d = dir.clone().normalize(), m = p.clone().addScaledVector(d, len / 2); _q.setFromUnitVectors(_up, d); _e.setFromQuaternion(_q, 'YXZ'); k.cyl(0.0001, r, len, m.x, m.y, m.z, col, { seg: 3, rx: _e.x, ry: _e.y, rz: _e.z }); }
let seed = 7; const R = () => (seed = (seed * 16807) % 2147483647) / 2147483647, rr = (a, b) => a + R() * (b - a);

// --- Adam : visage sculpté à part, parka bleu nuit à col de fourrure, calot à liseré ---
function adamHead(k) {
  seed = 11; const skin = C('#d69c78'), red = C('#c9745a'), dark = C('#2a1c15'), shade = C('#b57f60'), t = new THREE.Color();
  const col = (x, y, z) => {
    const a = Math.abs(x); t.copy(skin); if (z > 0) { t.lerp(red, .5 * gs(x, y, 0, -.13, .17, .13) + .3 * gs(a, y, .45, -.12, .2, .16)); t.lerp(shade, .45 * gs(a, y, .34, .06, .13, .06)); t.lerp(C('#b98a68'), .35 * ss(-.4, -.8, y) * ss(.75, .3, a)); }
    const h = ss(-.12, .24, y + (z < -.25 ? .28 : 0)) * ss(.36, .12, z); t.lerp(dark, h * .94); return t;
  };
  const base = new THREE.Matrix4().makeTranslation(0, HY, 0).scale(new THREE.Vector3(HU, HU, HU)); k.base = base; k.bone = B.head;
  k.geo(headGeo(104, 80, col, 1), 0, 0, 0);
  for (const s of [-1, 1]) {                        // oreilles, légèrement décollées
    k.sph(.075, .2, .13, s * .82, .0, -.08, '#d1906f', { seg: 14, ry: s * .5, rz: -s * .14 }); k.sph(.04, .13, .075, s * .865, .01, -.03, '#b06a50', { seg: 10, ry: s * .5, rz: -s * .14 }); k.sph(.05, .06, .05, s * .79, -.17, -.03, '#d69c78', { seg: 8 });
  }
  // lèvres : sourire fermé
  const lip = (y0, th, c, up) => { const g = new THREE.BufferGeometry(), v = [], ix = [], N = 22, M = 5; for (let i = 0; i <= N; i++) { const u = i / N * 2 - 1, x = u * .345, yb = y0 + .066 * u * u - (up ? .012 * Math.exp(-((u / .12) ** 2)) : 0), h = th * Math.pow(1 - u * u, .62) + .002; for (let j = 0; j <= M; j++) { const q = j / M, s = surf(x, yb + (up ? h * q : -h * q)); s.p.addScaledVector(s.n, .034 * Math.sin(Math.PI * Math.min(.95, q + .12)) * Math.pow(1 - u * u, .4) + .004); v.push(s.p.x, s.p.y, s.p.z); if (i && j) { const a = (i - 1) * (M + 1) + j - 1, b = a + M + 1; up ? ix.push(a, b, b + 1, a, b + 1, a + 1) : ix.push(a, b + 1, b, a, a + 1, b + 1); } } } g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setIndex(ix); g.computeVertexNormals(); k.geo(g, 0, 0, 0, c); };
  lip(-.425, .05, '#bd7263', 1); lip(-.432, .075, '#c77c6c', 0);
  k.tube(Array.from({ length: 13 }, (_, i) => { const u = i / 6 - 1, s = surf(u * .375, -.428 + .074 * u * u); return s.p.addScaledVector(s.n, .012).toArray(); }), .008, '#6d342c', { n: 30, seg: 4 });
  // moustache fine châtain clair
  const br = ['#7a5437', '#8d6443', '#6b482f', '#9c7350'];
  for (let i = 0; i < 520; i++) { const sd = R() < .5 ? -1 : 1, u = Math.pow(R(), .85), x = sd * (.025 + u * .3), y = -.325 - u * u * .055 + rr(-.03, .02) * (1.05 - u * .55), s = surf(x, y); hair(k, s.p.addScaledVector(s.n, .004), new THREE.Vector3(sd * (.35 + u * .35), -1, .1).addScaledVector(s.n, .12), rr(.035, .06), .0068, br[i % 4]); }
  // barbiche dense au menton
  const go = ['#7d5334', '#8f6341', '#6a4429', '#a27449'];
  for (let i = 0; i < 1500; i++) { const a = rr(-1, 1), y = -.665 - Math.pow(R(), .85) * .32, w = .46 * Math.sqrt(1 - ((y + .82) / .3) ** 2 * .7), x = a * w; if (x * x + y * y > .985) continue; const s = surf(x, y); hair(k, s.p, new THREE.Vector3(x * .5 + rr(-.2, .2), -1, .28).addScaledVector(s.n, .35), rr(.045, .085) * (1 - Math.abs(a) * .3), .0095, go[i % 4]); }
  for (let i = 0; i < 260; i++) { const a = rr(-Math.PI, 0), x = Math.sin(a) * rr(.1, .34), z = rr(.3, .62), q = P0(x, -.95, z, 1), v = new THREE.Vector3(...q); hair(k, v, new THREE.Vector3(x * .4, -1, .2), rr(.045, .08), .0095, go[i % 4]); const w = new THREE.Vector3(...P0(-x, -.95, z, 1)); hair(k, w, new THREE.Vector3(-x * .4, -1, .2), rr(.045, .08), .0095, go[(i + 1) % 4]); }
  // sourcils épais et foncés
  for (const sd of [-1, 1]) for (let i = 0; i < 300; i++) { const u = R(), x = sd * (.15 + u * .44), y = .262 + .05 * Math.sin(u * 2.5) - .035 * u + rr(-.036, .034) * (1.08 - u * .75), s = surf(x, y); hair(k, s.p.addScaledVector(s.n, .003), new THREE.Vector3(sd * (.8 + u * .6), .5 - u * .95, 0).addScaledVector(s.n, .14), rr(.055, .085), .0082, i % 3 ? '#2b1c14' : '#3a271b'); }
  for (const [x, y, r] of [[-.5, -.5, .015], [-.4, -.6, .012], [.27, -.1, .01], [-.05, .45, .011]]) { const s = surf(x, y); k.sph(r, r, r * .6, s.p.x, s.p.y, s.p.z, '#6b3f2c', { seg: 6 }); }
  for (const sd of [-1, 1]) { const s = surf(sd * .068, -.262); k.sph(.032, .014, .03, s.p.x, s.p.y + .012, s.p.z - .012, '#5a2c20', { seg: 8 }); }
  // cheveux courts sur les côtés
  for (let i = 0; i < 900; i++) { const a = rr(.42, 1) * Math.PI * (R() < .5 ? 1 : -1), y = rr(-.05, .42), c = Math.sqrt(1 - y * y), x = Math.sin(a) * c, z = Math.cos(a) * c; if (z > .22 || (z > -.25 && y < .06)) continue; const v = new THREE.Vector3(...P0(x, y, z, 1)); hair(k, v, new THREE.Vector3(x, -.9, z * .8 - .2), rr(.04, .07), .012, i % 3 ? '#241812' : '#33231a'); }
  calot(k); k.base = null;
}
function calot(k) {
  const navy = '#171d36', pipe = '#e9e4d4';
  const pt = (a, t, off = 0) => { const sa = Math.sin(a), ca = Math.cos(a), by = .53 - .16 * (1 - ca) * .5, ty = 1.24 + .1 * ca * ca - .05 * (1 - ca) * .5, bx = .845 * sa, bz = .93 * ca - .02, tx = .035 * sa, tz = .8 * ca - .03, e = Math.pow(t, 1.35), bulge = .11 * Math.sin(Math.PI * t) * Math.abs(sa); return [mix(bx, tx, e) + Math.sign(sa) * bulge + off * sa, mix(by, ty, t) + (1 - Math.abs(ca)) * -.03 * t, mix(bz, tz, e) + off * ca]; };
  const shell = (N, M, top, off, col, y0 = 0) => { const v = [], ix = []; for (let i = 0; i <= N; i++) { const a = i / N * Math.PI * 2 - Math.PI, tt = top(a); for (let j = 0; j <= M; j++) { v.push(...pt(a, y0 + (tt - y0) * j / M, off)); if (i && j) { const p = (i - 1) * (M + 1) + j - 1, q = p + M + 1; ix.push(p, q, q + 1, p, q + 1, p + 1); } } } const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setIndex(ix); g.computeVertexNormals(); k.geo(g, 0, 0, 0, col); };
  shell(56, 10, () => 1, 0, navy); { const v = [], ix = [], N = 56; for (let i = 0; i <= N; i++) { const a = i / N * Math.PI * 2 - Math.PI, o = pt(a, 0, .036), n = pt(a, .02, -.16); v.push(...o, ...n); if (i) { const q = i * 2; ix.push(q - 2, q - 1, q + 1, q - 2, q + 1, q); } } const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setIndex(ix); g.computeVertexNormals(); k.geo(g, 0, 0, 0, '#10152a'); }
  const fl = a => .6 - .3 * Math.exp(-((a / .75) ** 2)) - .05 * Math.exp(-(((Math.abs(a) - Math.PI) / .6) ** 2)); shell(72, 6, fl, .035, '#1b2240');
  const cr = (f, a0, a1, n) => k.tube(Array.from({ length: n }, (_, i) => { const a = mix(a0, a1, i / (n - 1)); return pt(a, f(a), .046); }), .017, pipe, { n: n * 3, seg: 6 });
  cr(a => a < -.1 ? fl(a) : mix(fl(-.1), .015, ss(-.1, .95, a)), -Math.PI, .95, 26); cr(fl, .12, Math.PI, 18);
  // flocon de laiton
  const p = pt(-.62, .3, .058), fk = new Kit(); for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3, x = Math.sin(a), y = Math.cos(a); fk.box(.02, .2, .022, x * .05, y * .05, 0, '#e2b85a', { rz: -a, sy: .5 }); for (const q of [-1, 1]) fk.box(.014, .045, .02, x * .074 + Math.sin(a + q * .9) * .018, y * .074 + Math.cos(a + q * .9) * .018, 0, '#e2b85a', { rz: -a - q * .9 }); } k.geo(fk.build(), ...p, null, { ry: -.62, rx: -.24, ord: 'YXZ' });
}
function limb(k, b1, b2, x, y0, y1, y2, r0, r1, r2, c1, c2, x2 = x) {
  const seg = 16; k.bone = b1; k.sph(r0 * 1.06, r0 * 1.06, r0 * 1.06, x, y0, 0, c1, { seg }); k.cyl(r0, r1, y0 - y1, (x + x2) / 2, (y0 + y1) / 2, 0, c1, { seg, rz: Math.atan2(x2 - x, y0 - y1) }); k.sph(r1, r1, r1, x2, y1, 0, c1, { seg }); k.bone = b2; k.sph(r1, r1, r1, x2, y1, 0, c2, { seg }); k.cyl(r1, r2, y1 - y2, x2, (y1 + y2) / 2, 0, c2, { seg });
}
function hand(k, b, x, s, skin) { k.bone = b; k.cyl(.032, .03, .05, x, .885, .002, skin, { seg: 10 }); k.rbox(.046, .1, .08, x, .835, .005, skin, .02); for (let i = 0; i < 4; i++) { k.cyl(.0115, .0125, .055, x - s * .002, .768, -.024 + i * .0195, skin, { seg: 7, rz: s * .08 }); k.sph(.0115, .012, .0115, x - s * .005, .741, -.024 + i * .0195, skin, { seg: 7 }); } k.cyl(.012, .015, .06, x - s * .008, .825, .052, skin, { seg: 7, rx: -.5 }); k.sph(.012, .013, .012, x - s * .008, .8, .068, skin, { seg: 7 }); }
const skirt = (y0, y1) => v => { const t = ss(y0, y1, v.y), l = ss(-.09, .09, v.x), low = Math.min(.94, t * 1.05); return [B.hips, 1 - low, B.legL, low * l, B.legR, low * (1 - l)]; };
function torso(k, o) {                              // buste + pans du vêtement ; o.len = bas du vêtement
  const c = o.top, f = o.sex === 'f' ? .93 : 1; k.bone = B.chest; k.lathe([[.155 * f, 0], [.17 * f, .1], [.19 * f, .22], [.2 * f, .29], [.196 * f, .33], [.165, .375], [.105, .42], [.062, .45]], 0, 1.04, 0, c, { sz: .68, seg: 24 });
  for (const s of [-1, 1]) k.sph(.09, .062, .078, .15 * f * s, 1.39, 0, c, { seg: 18, rz: -s * .32 }); k.cyl(.058, .066, .12, 0, 1.51, -.004, o.skin, { seg: 12 });
  k.skin = skirt(.93, .72); const L = o.len ?? .82, w = o.flare ?? 1; k.lathe([[.17 * w + .03, L - 1.06], [.178 * w + .018, (L - 1.06) * .6], [.184, -.12], [.17 * f, -.02], [.168 * f, .03], [.16 * f, .06]], 0, 1.06, 0, c, { sz: .74, seg: 20 }); k.skin = null;
}
const fluff = {}, fluffG = (q, S) => fluff[q + S] || (fluff[q + S] = (() => { // bourrelet de fourrure : tore ébouriffé
  const g = new THREE.TorusGeometry(1, q, 9, S), p = g.attributes.position, N = 8, c = new THREE.Vector3(), v = new THREE.Vector3(); for (let j = 0; j < 10; j++) for (let i = 0; i <= S; i++) { const n = j * (S + 1) + i, a = i / S * Math.PI * 2, h = Math.sin((i % S) * 12.9 + (j % 9) * 78.2) * 43758.5, e = 1 + ((h - Math.floor(h)) - .45) * .34; c.set(Math.cos(a), Math.sin(a), 0); v.fromBufferAttribute(p, n).sub(c).multiplyScalar(e).add(c); p.setXYZ(n, v.x, v.y, v.z); } g.computeVertexNormals(); return g; })());
const fur = (k, R, r, x, y, z, c, o = {}) => k.geo(fluffG(+(r / R).toFixed(2), o.seg || 30), x, y, z, c, { ...o, sx: o.sx ?? R, sy: o.sy ?? R, sz: R });
const boot = (k, b, x, c, f, sole = '#22242a') => { k.bone = b; k.cyl(.068, .06, .2, x, .2, .0, c, { seg: 12 }); k.sph(.066, .066, .135, x, .068, .045, c, { seg: 11 }); k.rbox(.115, .032, .27, x, .016, .04, sole, .012); if (f) fur(k, .066, .03, x, .305, 0, f[0], { rx: Math.PI / 2, seg: 16 }); for (const [y, z] of [[.155, .068], [.195, .064], [.235, .064]]) k.box(.056, .009, .01, x, y, z, '#d9c9a8'); };
const mitt = (k, b, x, s, c, cuff) => { k.bone = b; k.cyl(.05, .046, .06, x, .895, 0, cuff, { seg: 10 }); k.rbox(.058, .135, .094, x, .815, .005, c, .028); k.sph(.019, .034, .021, x - s * .012, .835, .058, c, { seg: 8, rx: -.45 }); };
const foot = (k, b, x, c, slip) => { k.bone = b; k.sph(.052, .05, .13, x, .05, .045, c, { seg: 10 }); if (slip) k.sph(.03, .025, .05, x, .058, .16, c, { seg: 8, rx: -.25 }); k.rbox(.095, .025, .25, x, .013, .035, '#3a261a', .01); };

function rig(geo, mat) {
  const bones = BIND.map(() => new THREE.Bone()); BIND.forEach((b, i) => { const p = b[3] >= 0 ? BIND[b[3]] : [0, 0, 0]; bones[i].position.set(b[0] - p[0], b[1] - p[1], b[2] - p[2]); if (b[3] >= 0) bones[b[3]].add(bones[i]); });
  const m = new THREE.SkinnedMesh(geo, mat); m.add(bones[0]); bones[0].updateMatrixWorld(true); m.bind(new THREE.Skeleton(bones)); m.castShadow = true; m.receiveShadow = true; m.frustumCulled = true; m.geometry.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, .95, 0), 1.35); m.boundingSphere = m.geometry.boundingSphere; return { obj: m, bones, ph: Math.random() * 6, w: 0, mode: 'idle' };
}
export function makeAdam() {
  const k = new Kit(), navy = '#22345c', dark = '#182644', cream = ['#f1e7d4', '#e4d6bd', '#fbf4e6'], brass = '#d3a64c', skin = '#cf9470'; adamHead(k);
  torso(k, { top: navy, skin, len: .7, flare: 1.18 });
  k.bone = B.chest; k.lathe([[.168, 0], [.186, .1], [.206, .22], [.214, .3], [.19, .37]], 0, 1.035, 0, navy, { sz: .74, seg: 24 }); for (const y of [1.14, 1.25]) k.tor(.19, .0035, 0, y, 0, dark, { rx: Math.PI / 2, seg: 26, sx: .197, sy: .147 });
  // fermeture, brandebourgs, poches, ceinture
  k.box(.05, .34, .016, 0, 1.22, .152, dark, { rx: -.04 }); for (let i = 0; i < 4; i++) { const y = 1.36 - i * .085; k.cyl(.0085, .0085, .06, .012, y, .163, '#caa071', { seg: 7, rz: Math.PI / 2 }); k.tube([[-.05, y, .15], [-.02, y + .006, .164], [.03, y, .165], [.055, y, .15]], .0035, brass, { n: 8 }); }
  k.bone = B.hips; k.lathe([[.186, -.03], [.192, -.02], [.192, .02], [.184, .03]], 0, 1.04, 0, '#5a3a24', { sz: .75, seg: 24 }); k.rbox(.055, .05, .014, 0, 1.04, .146, brass, .006); for (const s of [-1, 1]) { k.rbox(.1, .11, .02, s * .105, .93, .128, dark, .01, { ry: s * .45 }); k.box(.105, .03, .024, s * .105, .985, .13, navy, { ry: s * .45 }); }
  k.skin = skirt(.93, .72); k.tor(.22, .012, 0, .712, 0, dark, { rx: Math.PI / 2, seg: 28, sx: .235, sy: .178 }); k.skin = null;
  // écharpe rouge puis col de fourrure, ouverts sous la barbiche
  k.bone = B.chest; k.tor(.076, .032, 0, 1.505, .004, '#b3322b', { rx: Math.PI / 2 + .16, seg: 22 }); k.tor(.086, .03, 0, 1.468, .01, '#a12b25', { rx: Math.PI / 2 + .2, seg: 22 }); k.rbox(.055, .2, .024, .045, 1.35, .152, '#b3322b', .01, { rz: .1, rx: -.1 }); for (let i = 0; i < 4; i++) k.box(.008, .04, .01, .032 + i * .012, 1.235, .166, '#d9584c'); for (const y of [1.29, 1.31]) k.box(.054, .008, .026, .04, y, .155, '#f1ede4');
  fur(k, .122, .043, 0, 1.444, -.024, cream[0], { rx: Math.PI / 2 + .3, seg: 30, sx: .148 }); k.sph(.13, .1, .07, 0, 1.39, -.13, navy, { seg: 14, rx: .3 });
  const tr = '#2b2f3a'; limb(k, B.legL, B.shinL, .098, .86, .5, .16, .09, .072, .062, tr, tr, .104); limb(k, B.legR, B.shinR, -.098, .86, .5, .16, .09, .072, .062, tr, tr, -.104); boot(k, B.shinL, .106, '#6b4128', cream); boot(k, B.shinR, -.106, '#6b4128', cream);
  limb(k, B.armL, B.foreL, .2, 1.385, 1.13, .91, .066, .06, .054, navy, navy, .226); limb(k, B.armR, B.foreR, -.2, 1.385, 1.13, .91, .066, .06, .054, navy, navy, -.226); for (const [b, x, s] of [[B.foreL, .226, 1], [B.foreR, -.226, -1]]) { mitt(k, b, x, s, '#b9772f', '#7a4f28'); fur(k, .05, .024, x, .925, 0, cream[0], { rx: Math.PI / 2, seg: 16 }); }
  const r = rig(k.build(), MAT.skin); r.adam = true; r.eyes = eyes(r.bones[B.head]); return r;
}
function eyes(head) {                               // globes brillants, paupières mobiles
  const g = new THREE.Group(); g.position.set(0, HY - 1.5, 0); g.scale.setScalar(HU); head.add(g); const k = new Kit(), lid = new Kit(), lids = [];
  const ball = new THREE.Group(), balls = []; for (const s of [-1, 1]) { const e = new Kit(), z = .115; e.sph(z, z, z, 0, 0, 0, '#f2ebe2', { seg: 18 }); e.sph(.062, .062, .02, 0, 0, z * .9, '#4a2c19', { seg: 16 }); e.sph(.029, .029, .012, 0, 0, z * 1.05, '#0a0605', { seg: 12 }); e.sph(.011, .011, .006, .022, .026, z * 1.1, '#ffffff', { seg: 6 }); const m = e.mesh(MAT.eye, { static: false, cast: false }); m.position.set(s * .262, .092, .7); g.add(m); balls.push(m);
    const l = new Kit(), cap = (r, a0, a1, c) => l.geo(new THREE.SphereGeometry(r, 22, 9, 0, Math.PI, a0, a1 - a0), 0, 0, 0, c, { sx: 1.12 }); cap(.129, .1, 1.2, '#c98d6e'); l.tube(Array.from({ length: 9 }, (_, i) => { const a = i / 8 * Math.PI; return [Math.cos(a) * .143 * Math.sin(1.2), .13 * Math.cos(1.2) - .002, Math.sin(a) * .134 * Math.sin(1.2)]; }), .008, '#22150f', { n: 20 });
    const lm = l.mesh(MAT.skinS, { static: false, cast: false }); lm.position.copy(m.position); g.add(lm); lids.push(lm);
    const lo = new Kit(); lo.geo(new THREE.SphereGeometry(.127, 22, 7, 0, Math.PI, 1.98, .9), 0, 0, 0, '#cb8f72', { sx: 1.1 }); const lw = lo.mesh(MAT.skinS, { static: false, cast: false }); lw.position.copy(m.position); g.add(lw); }
  return { balls, lids, t: 2, look: [0, 0] };
}
export const LOOKS = { skin: ['#e2b08c', '#d29b75', '#b97f58', '#9a6543', '#eec3a2', '#7d4f35'], hair: ['#1d1310', '#2c1c14', '#4a2f1e', '#7a5230', '#b58a4e', '#8d8d8d'], cloth: ['#b3322b', '#2f6f73', '#dba23c', '#6d4a78', '#2f5d8c', '#8a93a0', '#4d6f4a', '#cf6f3d', '#e4e8ec', '#33475b'] };
const cacheH = new Map();
export function makeHuman(o) {                      // o : {seed, sex, kind, child}
  const key = JSON.stringify(o); let geo = cacheH.get(key);
  if (!geo) {
    seed = (o.seed || 1) * 7919 % 2147483646 + 1; R(); R(); const pk = a => a[Math.floor(R() * a.length)], k = new Kit(), f = o.sex === 'f', skin = pk(LOOKS.skin), hc = pk(LOOKS.hair), sk = C(skin), hC = C(hc), t = new THREE.Color(), kind = o.kind || pk(['parka', 'parka', 'doudoune', 'doudoune', 'pull', 'manteau']);
    const uni = { reception: ['#2b4468', '#1b2436'], menage: ['#4f8b86', '#2d4f55'], cuisine: ['#f1f3f5', '#3a3f48'], service: ['#eef0f2', '#1d2433'], technique: ['#d9732f', '#33475b'], mecano: ['#3b5f8a', '#3b5f8a'], entretien: ['#dba23c', '#4b4f56'] }[kind], top = uni ? uni[0] : pk(LOOKS.cloth), bot = uni ? uni[1] : pk(['#2b3140', '#4b4f56', '#2d3542', '#5b4a3c']), acc = pk(LOOKS.cloth.filter(c => c !== top)), out = ['parka', 'doudoune', 'manteau', 'technique', 'entretien'].includes(kind), furC = pk([['#efe6d6', '#dccfb9'], ['#b59a7c', '#9a7f63'], ['#d6dbe0', '#bcc4cc']]);
    const base = new THREE.Matrix4().makeTranslation(0, HY, 0).scale(new THREE.Vector3(HU * (f ? .95 : 1), HU * .98, HU * .97)); k.base = base; k.bone = B.head; const beard = !f && R() < .55, longH = f && R() < .85, cut = f ? .3 : .42;
    const hat = kind === 'cuisine' ? 'toque' : kind === 'reception' || kind === 'service' || kind === 'menage' ? null : kind === 'mecano' ? 'bonnet' : kind === 'technique' || kind === 'entretien' ? pk(['bonnet', 'chapka']) : pk(['bonnet', 'bonnet', 'bonnet', 'chapka', 'capuche', null]);
    k.geo(headGeo(26, 20, (x, y, z) => { t.copy(sk); const a = Math.abs(x); if (z > 0) t.lerp(C('#c9503f'), .34 * gs(a, y, .45, -.12, .2, .16) + .26 * gs(x, y, 0, -.15, .15)); if (beard) t.lerp(hC, .75 * ss(-.3, -.5, y) * ss(-.2, .1, z) * (1 - .8 * gs(x, y, 0, -.43, .22, .08))); return t; }, 1, { jaw: f ? .3 : 1 }), 0, 0, 0);
    for (const s of [-1, 1]) { if (!longH && !hat) k.sph(.06, .16, .1, s * .8, 0, -.06, skin, { seg: 8 }); k.sph(.115, .075, .05, s * .27, .1, .72, '#f3ece2', { seg: 10 }); k.sph(.055, .062, .03, s * .265, .1, .76, pk(['#2b1a11', '#3f6a8a', '#4a5f45']), { seg: 8 }); k.box(.2, .035, .05, s * .29, .27, .76, hc, { rz: -s * .1 }); }
    k.sph(.17, .032, .04, 0, -.43, .76, f ? '#b04a4a' : '#a8604f', { seg: 10 });
    { const hg = headGeo(24, 18, () => hC, 0), p = hg.attributes.position; for (let i = 0; i < p.count; i++) { const y = p.getY(i), z = p.getZ(i), keep = y > cut - .35 * ss(.3, -.4, z) - (longH ? .5 * ss(.35, .0, z) : 0); if (keep) p.setXYZ(i, p.getX(i) * 1.1, y * 1.09 + .02, z * 1.1 - .02); else p.setXYZ(i, p.getX(i) * .86, y * .86, z * .84 - .03); } hg.computeVertexNormals(); k.geo(hg, 0, 0, 0); if (longH) { k.sph(.72, .9, .42, 0, -.35, -.52, hc, { seg: 14 }); } }
    if (hat === 'toque') { k.cyl(.86, .84, .5, 0, .72, -.04, '#f6f7f8', { seg: 18 }); k.sph(.98, .42, .98, 0, 1.12, -.04, '#f6f7f8', { seg: 16 }); }
    if (hat === 'bonnet') { const c = uni ? '#33475b' : acc, c2 = pk(['#f1ede4', '#f1ede4', top]); k.dome(.98, .95, 1.04, 0, .42, -.05, c, { seg: 18 }); k.tor(.92, .13, 0, .46, -.05, c2, { rx: Math.PI / 2 - .08, seg: 20, sx: .94, sy: 1 }); for (let i = 0; i < 9; i++) { const a = i * .698; k.box(.14, .14, .04, Math.sin(a) * .84, .86, Math.cos(a) * .9 - .05, c2, { ry: a, rx: -.38, rz: .785, ord: 'YXZ' }); } for (let i = 0; i < 9; i++) k.sph(.14, .13, .14, Math.sin(i * 2.4) * .13, 1.42 + Math.cos(i * 1.7) * .1, Math.cos(i * 2.4) * .13 - .05, c2, { seg: 6 }); }
    if (hat === 'chapka') { const F = furC; k.cyl(.72, .86, .62, 0, .84, -.05, pk(['#5a4030', '#33475b', '#6b2f2a']), { seg: 16 }); fur(k, .86, .27, 0, .62, -.02, F[0], { rx: Math.PI / 2 - .1, sy: .92 }); for (const s of [-1, 1]) for (let i = 0; i < 3; i++) k.sph(.15, .26, .3, s * .86, .3 - i * .25, -.08, F[i % 2], { seg: 9 }); }
    if (hat === 'capuche') { fur(k, 1.0, .2, 0, .12, .32, furC[0], { rx: -.12, sy: 1.04 }); const g = new THREE.SphereGeometry(1, 20, 14, Math.PI, Math.PI); k.geo(g, 0, .1, .22, top, { sx: 1.04, sy: 1.1, sz: 1.35 }); }
    k.base = null; const len = kind === 'manteau' ? .5 : kind === 'menage' ? .62 : kind === 'parka' ? .7 : out ? .8 : .84; torso(k, { top, skin, sex: o.sex, len, flare: kind === 'manteau' ? 1.12 : kind === 'parka' ? 1.12 : kind === 'menage' ? 1.12 : 1 }); const w = f ? .94 : 1;
    if (out) { k.bone = B.chest; k.lathe([[.166 * w, 0], [.184 * w, .1], [.204 * w, .22], [.21 * w, .3], [.18, .375]], 0, 1.035, 0, top, { sz: .73, seg: 20 }); if (kind === 'doudoune') for (let i = 0; i < 5; i++) k.tor(.19, .024, 0, 1.06 + i * .07, 0, top, { rx: Math.PI / 2, seg: 20, sx: (.172 + i * .009) * w, sy: (.125 + i * .0055) * w }); k.box(.022, .36, .014, 0, 1.22, .152, '#2b2e33'); if (kind === 'parka' || kind === 'manteau') fur(k, .108, .045, 0, 1.452, -.02, furC[0], { rx: Math.PI / 2 + .28, sx: .134 }); }
    if (kind === 'technique' || kind === 'entretien') { k.bone = B.chest; k.tor(.2, .012, 0, 1.2, 0, '#eef3f6', { rx: Math.PI / 2, seg: 22, sx: .205 * w, sy: .152 * w }); }
    if (!uni && R() < .7 || kind === 'pull') { k.bone = B.chest; k.tor(.09, .032, 0, 1.468, .004, acc, { rx: Math.PI / 2 + .16, seg: 18 }); k.rbox(.055, .2, .022, -.045, 1.35, .15, acc, .01, { rz: -.1, rx: -.1 }); } if (kind === 'pull') { k.bone = B.chest; for (let i = 0; i < 11; i++) { const a = (i - 5) * .3; k.box(.034, .034, .008, Math.sin(a) * .197 * w, 1.29, Math.cos(a) * .137 * w, '#f1ede4', { ry: a, rz: .785, ord: 'YXZ' }); k.box(.05, .012, .008, Math.sin(a) * .194 * w, 1.24, Math.cos(a) * .135 * w, '#f1ede4', { ry: a }); } }
    if (kind === 'reception' || kind === 'service') { k.bone = B.chest; k.lathe([[.174, 0], [.19, .1], [.209, .22], [.214, .3], [.182, .365]], 0, 1.035, 0, kind === 'service' ? '#8a2c2a' : '#1f3352', { sz: .72, seg: 24 }); k.box(.05, .3, .02, 0, 1.24, .148, '#eef0f2'); } if (kind === 'cuisine' || kind === 'menage') { k.skin = skirt(.93, .72); k.box(.27, .46, .02, 0, .84, .168, kind === 'cuisine' ? '#ffffff' : '#e4ecee'); k.skin = null; }
    limb(k, B.legL, B.shinL, .095, .86, .5, .14, .084, .066, .056, bot, bot, .1); limb(k, B.legR, B.shinR, -.095, .86, .5, .14, .084, .066, .056, bot, bot, -.1); if (['reception', 'service', 'cuisine', 'menage'].includes(kind)) { const sh = kind === 'menage' || kind === 'cuisine' ? '#e4e8ec' : '#22242a'; foot(k, B.shinL, .102, sh); foot(k, B.shinR, -.102, sh); } else { const sh = pk(['#5a3a26', '#33302e', '#8a5a34', '#4b4f56']), ff = f || R() < .4 ? furC : null; boot(k, B.shinL, .102, sh, ff); boot(k, B.shinR, -.102, sh, ff); }
    const aw = (f ? .9 : 1) * (out ? 1.12 : 1); limb(k, B.armL, B.foreL, .192 * w, 1.385, 1.13, .89, .058 * aw, .05 * aw, .044 * aw, top, top, .216); limb(k, B.armR, B.foreR, -.192 * w, 1.385, 1.13, .89, .058 * aw, .05 * aw, .044 * aw, top, top, -.216); for (const [b, x, s] of [[B.foreL, .216, 1], [B.foreR, -.216, -1]]) { if (out) mitt(k, b, x, s, acc, '#2b2e33'); else { k.bone = b; k.rbox(.044, .14, .078, x, .805, .005, skin, .02); } }
    geo = k.build(); cacheH.set(key, geo); if (cacheH.size > 60) cacheH.delete(cacheH.keys().next().value);
  }
  const r = rig(geo, MAT.skin); const sc = o.child ? .62 : (o.sex === 'f' ? .955 : 1) * (1 + ((o.seed || 0) % 7 - 3) * .009); r.obj.scale.setScalar(sc); return r;
}
// Animation procédurale. m : idle | walk | run | sit | sleep | carry | work | wave | desk | crouch | shovel | drive | point
const T = (b, x = 0, y = 0, z = 0) => b.rotation.set(b.rotation.x + (x - b.rotation.x) * K, b.rotation.y + (y - b.rotation.y) * K, b.rotation.z + (z - b.rotation.z) * K); let K = 1;
export function animate(h, dt, mode, speed = 0, o = {}) {
  const b = h.bones, t = h.time = (h.time || 0) + dt, mv = speed > .08; K = 1 - Math.exp(-dt * 13); h.ph += dt * (mv ? 2.6 + speed * 2.15 : 0); const s = Math.sin(h.ph), c = Math.cos(h.ph), run = ss(2.6, 4.4, speed), A = mv ? mix(Math.min(1, .35 + speed * .3) * .52, .95, run) : 0, br = Math.sin(t * 1.7) * .012;
  let hy = 0, hz = 0, hp = 0, lay = 0; const arms = (l, r, fl = -.18, fr = -.18, zl = .045, zr = -.045) => { T(b[B.armL], l, 0, zl); T(b[B.armR], r, 0, zr); T(b[B.foreL], fl); T(b[B.foreR], fr); };
  if (mode === 'sit' || mode === 'drive') { hy = o.seat !== undefined ? o.seat - .92 : -.48; T(b[B.legL], -1.5, .0, .1); T(b[B.legR], -1.5, 0, -.1); T(b[B.shinL], 1.45); T(b[B.shinR], 1.45); if (mode === 'drive') { arms(-1.05 + (o.steer || 0) * .2, -1.05 - (o.steer || 0) * .2, -.5, -.5, -.12, .12); } else arms(-.5 + br, -.5, -.75, -.75, .12, -.12); T(b[B.chest], .02 + br); }
  else if (mode === 'sleep') { lay = 1; T(b[B.legL]); T(b[B.legR], 0, 0, 0); T(b[B.shinL], .1); T(b[B.shinR], .1); arms(.05, .05, -.3, -.3, .22, -.22); T(b[B.chest], br * 2); }
  else {
    T(b[B.legL], -s * A * 1.05); T(b[B.legR], s * A * 1.05); T(b[B.shinL], mv ? Math.max(0, c) * A * 1.5 + .06 : .0); T(b[B.shinR], mv ? Math.max(0, -c) * A * 1.5 + .06 : .0); hy = mv ? Math.abs(c) * .028 * (1 + run) - .02 : br * .3; T(b[B.chest], mv ? .05 + run * .16 : br, mv ? s * .08 : Math.sin(t * .6) * .02);
    if (mode === 'crouch') { hy -= .38; T(b[B.legL], -1.25 - s * A * .4); T(b[B.legR], -.75 + s * A * .4); T(b[B.shinL], 1.7); T(b[B.shinR], 1.55); T(b[B.chest], .35); arms(-.6, -.4, -.9, -.9); }
    else if (mode === 'carry') arms(-.82 + br, -.82 + br, -.85, -.85, -.12, .12);
    else if (mode === 'work') { const w = Math.sin(t * 7); arms(-1.15 + w * .22, -1.15 - w * .22, -.55, -.55, -.05, .05); T(b[B.chest], .3 + w * .03, w * .1); }
    else if (mode === 'shovel') { const w = Math.sin(t * 4.6); arms(-.75 + w * .45, -.45 + w * .5, -.7, -.5, -.2, .1); T(b[B.chest], .38 + w * .2, .25 * w); }
    else if (mode === 'wave') { const w = Math.sin(t * 6.5); arms(.02, -.25, -.2, -.3, .1, -2.42 + w * .2); }
    else if (mode === 'salut') { const w = Math.sin(t * 5); arms(.03, -.3, -.15, -.35, .1, -2.3 + w * .16); T(b[B.chest], br); }
    else if (mode === 'hips') { T(b[B.armL], .3, 0, .72); T(b[B.armR], .3, 0, -.72); T(b[B.foreL], -.45, 0, -1.55); T(b[B.foreR], -.45, 0, 1.55); T(b[B.chest], br, Math.sin(t * .5) * .04); }
    else if (mode === 'desk') arms(-.72 + Math.sin(t * 6) * .03, -.72 - Math.sin(t * 6) * .03, -.72, -.72, .02, -.02);
    else arms(mv ? s * A * .95 : br * 2, mv ? -s * A * .95 : br * 2, mv ? -.25 - run * 1.1 : -.16, mv ? -.25 - run * 1.1 : -.16);
  }
  const hx = o.look ? o.look[1] : 0, hY = o.look ? o.look[0] : mv ? 0 : Math.sin(t * .37) * .16; T(b[B.head], hx - (mv ? .03 : 0), hY); b[B.hips].position.y += (.94 + hy - b[B.hips].position.y) * K; h.lay = (h.lay || 0) + (lay - (h.lay || 0)) * K; b[B.root].rotation.x = -h.lay * Math.PI / 2; b[B.root].position.y = h.lay * (o.bed || .62);  b[B.root].position.z = h.lay * .85;
  if (h.eyes) { const e = h.eyes; e.t -= dt; const bl = e.t < .14 ? Math.sin(Math.max(0, e.t) / .14 * Math.PI) : 0; if (e.t < 0) e.t = 1.6 + Math.random() * 3.6; for (const l of e.lids) l.rotation.x = .02 + bl * .85 + (mode === 'sleep' ? .85 : 0); for (const q of e.balls) q.rotation.set((o.eye ? o.eye[1] : 0) + .04, (o.eye ? o.eye[0] : Math.sin(t * .9) * .12), 0); }
}
