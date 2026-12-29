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

// --- Adam : visage d'après son portrait, tenue d'hôtelier bleu nuit, calot à liseré ---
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
  // étoile zellige à huit branches, en laiton
  const p = pt(-.62, .3, .06), sh = new THREE.Shape(); for (let i = 0; i < 16; i++) { const r = i % 2 ? .062 : .1, a = i / 16 * Math.PI * 2; sh[i ? 'lineTo' : 'moveTo'](Math.sin(a) * r, Math.cos(a) * r); } k.geo(new THREE.ExtrudeGeometry(sh, { depth: .02, bevelEnabled: true, bevelSize: .008, bevelThickness: .008, bevelSegments: 1 }), ...p, '#d8ab4e', { ry: -.62, rx: -.24, ord: 'YXZ' });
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
const foot = (k, b, x, c, slip) => { k.bone = b; k.sph(.052, .05, .13, x, .05, .045, c, { seg: 10 }); if (slip) k.sph(.03, .025, .05, x, .058, .16, c, { seg: 8, rx: -.25 }); k.rbox(.095, .025, .25, x, .013, .035, '#3a261a', .01); };

function rig(geo, mat) {
  const bones = BIND.map(() => new THREE.Bone()); BIND.forEach((b, i) => { const p = b[3] >= 0 ? BIND[b[3]] : [0, 0, 0]; bones[i].position.set(b[0] - p[0], b[1] - p[1], b[2] - p[2]); if (b[3] >= 0) bones[b[3]].add(bones[i]); });
  const m = new THREE.SkinnedMesh(geo, mat); m.add(bones[0]); bones[0].updateMatrixWorld(true); m.bind(new THREE.Skeleton(bones)); m.castShadow = true; m.receiveShadow = true; m.frustumCulled = true; m.geometry.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, .95, 0), 1.35); m.boundingSphere = m.geometry.boundingSphere; return { obj: m, bones, ph: Math.random() * 6, w: 0, mode: 'idle' };
}
export function makeAdam() {
  const k = new Kit(), navy = '#1f2a4d', gold = '#d3a64c', cream = '#e6dcc6', skin = '#cf9470'; adamHead(k);
  torso(k, { top: navy, skin, len: .58, flare: 1.14 });
  // ceinture en soie puis broderies dorées : plastron, col, bas
  k.bone = B.hips; k.lathe([[.17, -.045], [.181, -.03], [.183, .03], [.172, .045]], 0, 1.045, 0, '#7e2430', { sz: .74, seg: 26 }); k.tor(.18, .004, 0, 1.075, 0, gold, { rx: Math.PI / 2, seg: 30, sy: .182, sx: .182 });
  k.bone = B.chest; for (const x of [-.018, .018]) k.tube([[x, 1.47, .068], [x, 1.42, .118], [x, 1.33, .137], [x, 1.2, .129], [x, 1.08, .113]], .0065, gold, { n: 18 }); for (let i = 0; i < 8; i++) k.sph(.0105, .0105, .008, 0, 1.44 - i * .046, .117 + .024 * Math.sin((i + 1) / 8 * 2.4), gold, { seg: 8 });
  k.tor(.069, .011, 0, 1.487, 0, navy, { rx: Math.PI / 2 + .12, seg: 22 }); k.tor(.071, .0045, 0, 1.5, 0, gold, { rx: Math.PI / 2 + .12, seg: 22 }); for (const s of [-1, 1]) k.tube([[s * .03, 1.4, .124], [s * .07, 1.36, .126], [s * .075, 1.29, .131], [s * .035, 1.25, .137]], .004, gold, { n: 14 });
  k.skin = skirt(.93, .72); k.tor(.227, .0075, 0, .588, 0, gold, { rx: Math.PI / 2, seg: 30, sy: .227, sx: .227 }); k.skin = null;
  limb(k, B.legL, B.shinL, .098, .86, .5, .1, .088, .068, .058, cream, cream, .104); limb(k, B.legR, B.shinR, -.098, .86, .5, .1, .088, .068, .058, cream, cream, -.104); foot(k, B.shinL, .106, '#c98f3b', 1); foot(k, B.shinR, -.106, '#c98f3b', 1);
  limb(k, B.armL, B.foreL, .196, 1.385, 1.13, .89, .06, .052, .044, navy, navy, .222); limb(k, B.armR, B.foreR, -.196, 1.385, 1.13, .89, .06, .052, .044, navy, navy, -.222);
  for (const [b, x] of [[B.foreL, .222], [B.foreR, -.222]]) { k.bone = b; k.tor(.048, .006, x, .893, 0, gold, { rx: Math.PI / 2 }); k.tor(.049, .004, x, .92, 0, gold, { rx: Math.PI / 2 }); } hand(k, B.foreL, .222, 1, skin); hand(k, B.foreR, -.222, -1, skin);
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
export const LOOKS = { skin: ['#e2b08c', '#d29b75', '#b97f58', '#9a6543', '#eec3a2', '#7d4f35'], hair: ['#1d1310', '#2c1c14', '#4a2f1e', '#7a5230', '#b58a4e', '#8d8d8d'], cloth: ['#b5482f', '#2f6f73', '#e0b04a', '#7b4a7a', '#3d5a8c', '#c7bba2', '#5c7f4a', '#d77f62', '#efe6d2', '#33475b'] };
const cacheH = new Map();
export function makeHuman(o) {                      // o : {seed, sex, kind}
  const key = JSON.stringify(o); let geo = cacheH.get(key);
  if (!geo) {
    seed = (o.seed || 1) * 7919 % 2147483646 + 1; R(); R(); const pk = a => a[Math.floor(R() * a.length)], k = new Kit(), f = o.sex === 'f', skin = pk(LOOKS.skin), hc = pk(LOOKS.hair), sk = C(skin), hC = C(hc), t = new THREE.Color(), kind = o.kind || pk(f ? ['robe', 'casual', 'casual', 'kaftan'] : ['casual', 'casual', 'shirt', 'djellaba']);
    const uni = { reception: ['#22395c', '#1b2436'], menage: ['#4f8b86', '#2d4f55'], cuisine: ['#f1ece2', '#3a3f48'], service: ['#f0ebe0', '#1d2433'], technique: ['#3b6aa0', '#3b6aa0'], mecano: ['#a34a2c', '#a34a2c'], entretien: ['#c98f3b', '#4f4a3d'] }[kind], top = uni ? uni[0] : pk(LOOKS.cloth), bot = uni ? uni[1] : pk(['#3b4252', '#6b5a45', '#2d3542', '#8c7b62']), hijab = f && (kind === 'kaftan' ? R() < .6 : uni ? R() < .5 : R() < .25), hatC = pk(LOOKS.cloth);
    const base = new THREE.Matrix4().makeTranslation(0, HY, 0).scale(new THREE.Vector3(HU * (f ? .95 : 1), HU * .98, HU * .97)); k.base = base; k.bone = B.head; const beard = !f && R() < .5, longH = f && !hijab, cut = f ? .3 : .42;
    k.geo(headGeo(26, 20, (x, y, z) => { t.copy(sk); const a = Math.abs(x); if (z > 0) t.lerp(C('#c2604a'), .22 * gs(a, y, .45, -.12, .2, .16) + .12 * gs(x, y, 0, -.15, .15)); if (beard) t.lerp(hC, .75 * ss(-.3, -.5, y) * ss(-.2, .1, z) * (1 - .8 * gs(x, y, 0, -.43, .22, .08))); return t; }, 1, { jaw: f ? .3 : 1 }), 0, 0, 0);
    for (const s of [-1, 1]) { if (!hijab && !longH) k.sph(.06, .16, .1, s * .8, 0, -.06, skin, { seg: 8 }); k.sph(.115, .075, .05, s * .27, .1, .72, '#f3ece2', { seg: 10 }); k.sph(.055, .062, .03, s * .265, .1, .76, '#2b1a11', { seg: 8 }); k.box(.2, .035, .05, s * .29, .27, .76, hc, { rz: -s * .1 }); }
    k.sph(.17, .032, .04, 0, -.43, .76, f ? '#b04a4a' : '#a8604f', { seg: 10 });
    if (hijab) { k.sph(.93, 1.08, 1.0, 0, .04, -.14, hatC, { seg: 20 }); k.geo(headGeo(20, 16, () => sk, 1, { jaw: .3 }), 0, -.02, .1, null, { sx: .84, sy: .84, sz: 1.0 }); for (const s of [-1, 1]) { k.sph(.1, .065, .05, s * .23, .07, .83, '#f3ece2', { seg: 8 }); k.sph(.05, .055, .03, s * .225, .07, .87, '#2b1a11', { seg: 8 }); k.box(.17, .03, .05, s * .25, .21, .87, hc); } k.sph(.13, .028, .04, 0, -.38, .87, '#b04a4a', { seg: 8 }); k.lathe([[.95, -.9], [.8, -.55], [.62, -.2]], 0, -.55, -.05, hatC, { sz: .8, seg: 16 }); }
    else { const hg = headGeo(24, 18, () => hC, 0), p = hg.attributes.position; for (let i = 0; i < p.count; i++) { const y = p.getY(i), z = p.getZ(i), keep = y > cut - .35 * ss(.3, -.4, z) - (longH ? .5 * ss(.35, .0, z) : 0); if (keep) p.setXYZ(i, p.getX(i) * 1.1, y * 1.09 + .02, z * 1.1 - .02); else p.setXYZ(i, p.getX(i) * .86, y * .86, z * .84 - .03); } hg.computeVertexNormals(); k.geo(hg, 0, 0, 0); if (longH) { k.sph(.72, .9, .42, 0, -.35, -.52, hc, { seg: 14 }); } }
    const hat = kind === 'cuisine' ? 'toque' : kind === 'reception' || (kind === 'service' && !f) ? 'tarb' : kind === 'djellaba' && R() < .6 ? 'cheche' : kind === 'entretien' ? 'paille' : !uni && !hijab && R() < .28 ? 'paille' : null;
    if (hat === 'toque') { k.cyl(.86, .84, .5, 0, .72, -.04, '#f6f2ea', { seg: 18 }); k.sph(.98, .42, .98, 0, 1.12, -.04, '#f6f2ea', { seg: 16 }); } if (hat === 'tarb' && !hijab) { k.cyl(.62, .78, .72, 0, .98, -.06, '#9c2b25', { seg: 18 }); k.cyl(.02, .02, .5, .3, 1.2, -.4, '#1a1412', { seg: 5, rx: .3 }); } if (hat === 'cheche') { k.tor(.72, .2, 0, .55, -.04, '#e8dfca', { rx: Math.PI / 2 - .12, seg: 18 }); k.sph(.75, .5, .8, 0, .7, -.05, '#e0d5bb', { seg: 14 }); } if (hat === 'paille') { k.cyl(1.55, 1.6, .05, 0, .58, -.04, '#d9bd7e', { seg: 22 }); k.cyl(.72, .84, .52, 0, .8, -.04, '#d9bd7e', { seg: 18 }); k.cyl(.85, .87, .12, 0, .64, -.04, '#8a3a2a', { seg: 18 }); }
    k.base = null; const robe = ['robe', 'kaftan', 'djellaba'].includes(kind), sl = kind === 'casual' ? skin : top; torso(k, { top, skin, sex: o.sex, len: robe ? (kind === 'robe' ? .42 : .16) : kind === 'menage' ? .62 : .8, flare: robe ? 1.25 : kind === 'menage' ? 1.15 : .98 });
    if (kind === 'reception' || kind === 'service') { k.bone = B.chest; k.lathe([[.166, 0], [.181, .1], [.199, .22], [.206, .3], [.178, .365]], 0, 1.035, 0, kind === 'service' ? '#7c2a2a' : '#1b2436', { sz: .69, seg: 18 }); k.box(.05, .3, .02, 0, 1.24, .137, '#f0ebe0'); } if (kind === 'cuisine') { k.skin = skirt(.93, .72); k.box(.3, .5, .02, 0, .82, .148, '#ffffff'); k.skin = null; } if (kind === 'kaftan' || kind === 'djellaba') { k.bone = B.chest; k.box(.03, .38, .012, 0, 1.26, .138, '#e2c06a'); }
    const lg = robe ? (kind === 'robe' ? skin : top) : bot; limb(k, B.legL, B.shinL, .095, .86, .5, .1, .082, .062, .052, lg, lg, .1); limb(k, B.legR, B.shinR, -.095, .86, .5, .1, .082, .062, .052, lg, lg, -.1); const sh = pk(['#2f2622', '#d8d2c6', '#8a5a34', '#c98f3b']); foot(k, B.shinL, .102, sh); foot(k, B.shinR, -.102, sh);
    const aw = f ? .9 : 1; limb(k, B.armL, B.foreL, .192 * aw, 1.385, 1.13, .87, .056 * aw, .047 * aw, .04 * aw, top, sl, .216); limb(k, B.armR, B.foreR, -.192 * aw, 1.385, 1.13, .87, .056 * aw, .047 * aw, .04 * aw, top, sl, -.216); for (const [b, x] of [[B.foreL, .216], [B.foreR, -.216]]) { k.bone = b; k.rbox(.044, .14, .078, x, .805, .005, skin, .02); }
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
    else if (mode === 'wave') { arms(.02, -2.6 + Math.sin(t * 8) * .1, -.2, -.35 + Math.sin(t * 8) * .3, .1, -.35); }
    else if (mode === 'salam') { arms(.03, -.95, -.15, -1.75, .1, .5); T(b[B.chest], .06 + br); }
    else if (mode === 'hips') { T(b[B.armL], .3, 0, .72); T(b[B.armR], .3, 0, -.72); T(b[B.foreL], -.45, 0, -1.55); T(b[B.foreR], -.45, 0, 1.55); T(b[B.chest], br, Math.sin(t * .5) * .04); }
    else if (mode === 'desk') arms(-.72 + Math.sin(t * 6) * .03, -.72 - Math.sin(t * 6) * .03, -.72, -.72, .02, -.02);
    else arms(mv ? s * A * .95 : br * 2, mv ? -s * A * .95 : br * 2, mv ? -.25 - run * 1.1 : -.16, mv ? -.25 - run * 1.1 : -.16);
  }
  const hx = o.look ? o.look[1] : 0, hY = o.look ? o.look[0] : mv ? 0 : Math.sin(t * .37) * .16; T(b[B.head], hx - (mv ? .03 : 0), hY); b[B.hips].position.y += (.94 + hy - b[B.hips].position.y) * K; h.lay = (h.lay || 0) + (lay - (h.lay || 0)) * K; b[B.root].rotation.x = -h.lay * Math.PI / 2; b[B.root].position.y = h.lay * (o.bed || .62);  b[B.root].position.z = h.lay * .85;
  if (h.eyes) { const e = h.eyes; e.t -= dt; const bl = e.t < .14 ? Math.sin(Math.max(0, e.t) / .14 * Math.PI) : 0; if (e.t < 0) e.t = 1.6 + Math.random() * 3.6; for (const l of e.lids) l.rotation.x = .02 + bl * .85 + (mode === 'sleep' ? .85 : 0); for (const q of e.balls) q.rotation.set((o.eye ? o.eye[1] : 0) + .04, (o.eye ? o.eye[0] : Math.sin(t * .9) * .12), 0); }
}
