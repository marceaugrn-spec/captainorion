// Assemblage des modèles pour Unity : chaque primitive reçoit sa matière d'après sa couleur, ses coordonnées de texture en mètres et des arêtes adoucies.
import * as THREE from '../../../vendor/three.module.min.js';
const L = s => s.trim().split(/\s+/);
// Couches de la planche de matières (même ordre dans l'usine Unity).
export const COUCHES = ['uni', 'bardage', 'bois', 'pin', 'plancher', 'rondins', 'bardeaux', 'ecorce', 'pierre', 'platre', 'faience', 'ardoise', 'gres', 'roche', 'beton', 'neige', 'tassee', 'glace', 'parka', 'tricot', 'jean', 'cuir', 'fourrure', 'peau', 'metal', 'eau', 'lambris'];
// matière -> [répétitions par mètre, teinte compensée ?, couche, métal, brillance (1 = celle de la texture), groupe de rendu]
const D = 'decor', mt = (s, t, c, m = 0, b = 1, g = D) => [s, t, COUCHES.indexOf(c), m, b, g];
export const MATIERES = {
  bardage: mt(.85, 1, 'bardage'), bois: mt(.62, 1, 'bois'), poutre: mt(.9, 1, 'bois'), lambris: mt(.55, 1, 'lambris'), pin: mt(.55, 0, 'pin'), plancher: mt(.62, 0, 'plancher'), rondins: mt(.7, 1, 'rondins'), bardeaux: mt(.6, 0, 'bardeaux'), ecorce: mt(.8, 0, 'ecorce'), pierre: mt(.55, 0, 'pierre'), platre: mt(.5, 1, 'platre'), faience: mt(.62, 0, 'faience'), ardoise: mt(.5, 0, 'ardoise'), gres: mt(.45, 0, 'gres'), roche: mt(.35, 0, 'roche'), beton: mt(.4, 1, 'beton'), tassee: mt(.16, 0, 'tassee'),
  mat: mt(.8, 1, 'uni', 0, .5), lisse: mt(.8, 1, 'uni', 0, 1.5), fer: mt(1.2, 1, 'metal', .85, .62), metal: mt(1.2, 1, 'metal', 1, 1), laiton: mt(1.2, 1, 'metal', 1, 1.1), ceramique: mt(1, 1, 'uni', 0, 1.7), toile: mt(1.6, 1, 'jean', 0, .8), tricot: mt(3.2, 1, 'tricot'), parka: mt(3.2, 1, 'parka'), jean: mt(3.2, 1, 'jean'), cuir: mt(3.2, 1, 'cuir'), fourrure: mt(3, 1, 'fourrure'), peau: mt(4, 1, 'peau'), poils: mt(5, 1, 'fourrure', 0, 1.2), pelage: mt(2.4, 1, 'fourrure'), oeil: mt(1, 1, 'uni', 0, 1.9),
  ecran: mt(1, 1, 'uni', 0, 1.8), vitre: mt(1, 1, 'uni', 0, 1.9), carrosserie: mt(1, 1, 'uni', .12, 1.65), caoutchouc: mt(2, 1, 'uni', 0, .7), feu: mt(1, 1, 'uni', 0, 1.8), sol: mt(.62, 0, 'plancher', 0, 1, 'sol'), mur: mt(.5, 0, 'platre', 0, 1, 'mur'),
  neige: mt(.33, 0, 'neige', 0, 1, 'neige'), lampe: mt(1, 0, 'uni', 0, 1, 'lampe'), braise: mt(1, 0, 'uni', 0, 1, 'lampe'), verre: mt(1, 0, 'uni', 0, 1, 'verre'), fenetre: mt(1, 0, 'uni', 0, 1, 'fenetre'), glacon: mt(1, 0, 'glace', 0, 1, 'glacon'), glacier: mt(.12, 0, 'glace', 0, 1, 'glacier'), glace: mt(.06, 0, 'glace', 0, 1, 'glace'), bassin: mt(1, 0, 'eau', 0, 1, 'eau'), eau: mt(1, 0, 'eau', 0, 1, 'eau'), sapin: mt(1, 0, 'uni', 0, 1, 'sapin'), terrain: mt(.22, 0, 'neige', 0, 1, 'terrain'),
};
export const MOYENNES = {};                         // couleur moyenne linéaire de chaque texture (remplie par l'atelier)
const T = {}; const reg = (m, s) => L(s).forEach(c => { T[c] = m; });
reg('poutre', '#c28a52 #d3a068 #5a3d29 #8a6240 #6b4a30 #8a6448 #8a6846 #c6925e #5a4030 #b98350 #a87848 #7a5a40 #7a5a3c #977450 #9a7652 #4a3426 #35261d #bd8a57 #dcb98a #e6c79a #6f543d #5a4332 #3a291f #d9a878 #c49a70 #8f6b48 #a9784f #c49262 #b98d5c #e9d9bd #3b2417 #c89a68 #b8aa9a #cabeb0 #a6988a');
reg('fer', '#2b2e33 #3a3f45 #23262c #4a4e55 #3a3d42 #33363b #3a3c40 #2a2c30 #55504a #17181a #22252a #5a564e'); reg('metal', '#8f9396 #c9ced3 #b9bfc4 #8c8c8c #7c858e #7c786e #b9b4a8 #7d868f'); reg('laiton', '#c9973f #c9a24e #e0b04f #d3a64c #e2b85a #caa071');
reg('ceramique', '#f3f5f6 #f6f7f8 #eef1f3 #dfe4e7 #dfe4e6 #e9eef1 #dfe5ea'); reg('lampe', '#ffe3b4 #ffe0a8 #ffd592 #fff6d8 #ffd27a #ffd9a0 #fff3d0'); reg('neige', '#f2f6fb #f3f7fb'); reg('ecran', '#28527a #1d6078'); reg('vitre', '#1c2830 #9fc4da #24303c'); reg('caoutchouc', '#1c1b1a #22201e #1e1d1c'); reg('glacon', '#d4e9f7 #cfe6f3 #cfeaf7'); reg('verre', '#b9d0dd');
reg('beton', '#8f959d #6d737a #c4c9cf');
const MEUBLE = {}; L('#f1f4f7 #ffffff #f4f7fa #5b7fa3 #3a5a7c #e9edf2').forEach(c => { MEUBLE[c] = 'toile'; }); L('#a23f30 #2f5d8c #24406e').forEach(c => { MEUBLE[c] = 'tricot'; }); L('#ece6da #f4efe5 #e0d8c9 #f7f3ea #d8d2c6 #f4efe4').forEach(c => { MEUBLE[c] = 'fourrure'; });
export function matiere(c, ctx) { c = (c || '').toLowerCase(); if (ctx === 'meuble' && MEUBLE[c]) return MEUBLE[c]; if (ctx === 'vehicule') return T[c] && T[c] !== 'poutre' && T[c] !== 'ceramique' ? T[c] : c === '#b3261c' ? 'feu' : 'carrosserie'; if (ctx === 'bete') return c === '#17110f' || c === '#120c0a' || c === '#2e2622' ? 'lisse' : 'pelage'; if (T[c]) return T[c]; return ctx === 'lisse' ? 'lisse' : 'mat'; }

const _v = new THREE.Vector3(), _n = new THREE.Vector3(), _l = new THREE.Vector3(), _m = new THREE.Matrix4(), _nm = new THREE.Matrix3(), _e = new THREE.Euler(), _q = new THREE.Quaternion(), _s = new THREE.Vector3(), _c = new THREE.Color();
const cache = {}, geo = (k, f) => cache[k] || (cache[k] = f()); const h11 = (a, b, c) => { const q = Math.sin(a * 12.9898 + b * 78.233 + c * 37.719) * 43758.5453; return q - Math.floor(q); };
export class Kit {
  constructor(nom = 'mat') { this.nom = nom; this.P = []; this.N = []; this.C = []; this.U = []; this.I = []; this.SI = []; this.SW = []; this.bone = -1; this.skin = null; this.base = null; }
  get empty() { return !this.I.length; }
  geo(g, x, y, z, col, o = {}) {
    _m.compose(_v.set(x, y, z), _q.setFromEuler(_e.set(o.rx || 0, o.ry || 0, o.rz || 0, o.ord || 'YXZ')), _s.set(o.sx ?? 1, o.sy ?? 1, o.sz ?? 1)); const sc = [_s.x, _s.y, _s.z]; let bs = 1; if (this.base) { _m.premultiply(this.base); bs = this.base.getMaxScaleOnAxis(); } _nm.getNormalMatrix(_m);
    const M = MATIERES[this.nom]; if (!M) throw Error('matière inconnue : ' + this.nom); const my = M[1] ? MOYENNES[COUCHES[M[2]]] || [1, 1, 1] : [1, 1, 1], S = M[0], p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv, gc = g.attributes.color, off = this.P.length / 3; _c.set(col || '#fff'); const T3 = [_c.r / my[0], _c.g / my[1], _c.b / my[2]];
    // axe du fil : la plus grande dimension de la primitive
    let ax = 1; if (!o.wuv && !o.uvr) { g.boundingBox || g.computeBoundingBox(); const b = g.boundingBox, d = [(b.max.x - b.min.x) * sc[0], (b.max.y - b.min.y) * sc[1], (b.max.z - b.min.z) * sc[2]].map(Math.abs); ax = d[0] > d[1] * 1.02 && d[0] >= d[2] ? 0 : d[2] > d[1] * 1.02 ? 2 : 1; }
    const ou = h11(x, y, z), ov = h11(z, x, y);
    for (let i = 0; i < p.count; i++) {
      _l.fromBufferAttribute(p, i); const lx = _l.x * sc[0] * bs, ly = _l.y * sc[1] * bs, lz = _l.z * sc[2] * bs, nx = Math.abs(n.getX(i) / sc[0]), ny = Math.abs(n.getY(i) / sc[1]), nz = Math.abs(n.getZ(i) / sc[2]); _v.copy(_l).applyMatrix4(_m); _n.fromBufferAttribute(n, i).applyMatrix3(_nm).normalize(); this.P.push(_v.x, _v.y, _v.z); this.N.push(_n.x, _n.y, _n.z);
      if (gc) this.C.push(gc.getX(i) / my[0], gc.getY(i) / my[1], gc.getZ(i) / my[2]); else { const j = o.jit ? 1 + (Math.random() - .5) * o.jit : 1, k = o.shade ? o.shade(_v) : 1; this.C.push(T3[0] * j * k, T3[1] * j * k, T3[2] * j * k); }
      if (o.uvl) this.U.push(u.getX(i), u.getY(i));
      else if (o.wuv) { const s = S * (o.wk || 1), a = Math.abs(_n.x), b = Math.abs(_n.y), c = Math.abs(_n.z); if (b >= a && b >= c) this.U.push(_v.x * s, _v.z * s); else if (a > c) this.U.push(_v.z * s, _v.y * s); else this.U.push(_v.x * s, _v.y * s); }
      else if (o.uvr && u) this.U.push(u.getX(i) * o.uvr[0] * bs * S + ou, u.getY(i) * o.uvr[1] * bs * S + ov);
      else { const q = [lx, ly, lz], N3 = [nx, ny, nz], f = N3[0] >= N3[1] && N3[0] >= N3[2] ? 0 : N3[1] >= N3[2] ? 1 : 2, a = [0, 1, 2].filter(e => e !== f), V = a.includes(ax) ? ax : a[1], W = a.find(e => e !== V); this.U.push(q[W] * S + ou, q[V] * S + ov); }
      if (this.skin) { const w = this.skin(_v); this.SI.push(w[0], w[2] || 0, w[4] || 0, 0); this.SW.push(w[1], w[3] || 0, w[5] || 0, 0); } else if (this.bone >= 0) { this.SI.push(this.bone, 0, 0, 0); this.SW.push(1, 0, 0, 0); }
    }
    const ix = g.index; if (ix) for (let i = 0; i < ix.count; i++) this.I.push(ix.getX(i) + off); else for (let i = 0; i < p.count; i++) this.I.push(i + off); return this;
  }
  box(w, h, d, x, y, z, col, o = {}) { w = Math.abs(w); h = Math.abs(h); d = Math.abs(d); if (o.wuv && !o.bis) return this.geo(geo('box', () => new THREE.BoxGeometry(1, 1, 1)), x, y, z, col, { ...o, sx: w, sy: h, sz: d }); const r = o.bis || Math.min(.012, Math.min(w, h, d) * .22); return this.geo(geo(`cb${w.toFixed(4)},${h.toFixed(4)},${d.toFixed(4)},${r.toFixed(4)}`, () => biseau(w, h, d, r)), x, y, z, col, { ...o, sx: 1, sy: 1, sz: 1 }); }
  rbox(w, h, d, x, y, z, col, r = .04, o) { return this.geo(geo(`rb${w.toFixed(3)},${h.toFixed(3)},${d.toFixed(3)},${r}`, () => roundBox(w, h, d, r)), x, y, z, col, o); }
  cyl(rt, rb, h, x, y, z, col, o = {}) { const s = o.seg === 3 ? 3 : Math.max(5, Math.round((o.seg || 12) * (!this.leger && Math.max(rt, rb) > .09 ? 1.35 : 1))), m = rb || rt; if (this.leger) o = { open: 1, ...o }; return this.geo(geo(`cy${(rt / (rb || 1)).toFixed(2)}${rb ? '' : 'i'},${s}${o.open ? 'o' : ''}`, () => new THREE.CylinderGeometry(rb ? rt / rb : 1, rb ? 1 : 0, 1, s, 1, !!o.open)), x, y, z, col, { uvr: [6.283 * m, h], ...o, sx: m * (o.fx || 1), sy: h, sz: m * (o.fz || 1) }); }
  sph(rx, ry, rz, x, y, z, col, o = {}) { const s = Math.round((o.seg || 10) * (this.leger ? .8 : Math.max(rx, ry, rz) > .12 ? 1.5 : 1)); return this.geo(geo('sp' + s, () => new THREE.SphereGeometry(1, s, Math.max(4, Math.round(s * .7)))), x, y, z, col, { uvr: [6.283 * Math.max(rx, rz), 3.14 * ry], ...o, sx: rx, sy: ry, sz: rz }); }
  dome(rx, ry, rz, x, y, z, col, o = {}) { const s = Math.round((o.seg || 12) * 1.4); return this.geo(geo('do' + s, () => new THREE.SphereGeometry(1, s, Math.round(s / 2.5), 0, Math.PI * 2, 0, Math.PI / 2)), x, y, z, col, { uvr: [6.283 * Math.max(rx, rz), 1.6 * ry], ...o, sx: rx, sy: ry, sz: rz }); }
  tor(R, r, x, y, z, col, o = {}) { const s = o.seg || 20, a = o.arc || Math.PI * 2; return this.geo(geo(`to${(r / R).toFixed(3)},${s},${a.toFixed(2)}`, () => new THREE.TorusGeometry(1, r / R, 8, s, a)), x, y, z, col, { uvr: [a * R, 6.283 * r], ...o, sx: o.sx ?? R, sy: o.sy ?? R, sz: R }); }
  lathe(pts, x, y, z, col, o = {}) { let l = 0, r = 0; pts.forEach((p, i) => { r = Math.max(r, p[0]); if (i) l += Math.hypot(p[0] - pts[i - 1][0], p[1] - pts[i - 1][1]); }); return this.geo(new THREE.LatheGeometry(pts.map(p => new THREE.Vector2(p[0], p[1])), o.seg || 18), x, y, z, col, { uvr: [6.283 * r, l], ...o }); }
  tube(pts, r, col, o = {}) { const c = new THREE.CatmullRomCurve3(pts.map(p => new THREE.Vector3(...p)), !!o.closed), g = new THREE.TubeGeometry(c, o.n || pts.length * 4, r, o.seg || 5, !!o.closed), u = g.attributes.uv; for (let i = 0; i < u.count; i++) u.setXY(i, u.getY(i), u.getX(i)); return this.geo(g, 0, 0, 0, col, { uvr: [6.283 * r, c.getLength()], ...o }); }
}
// aiguillage : une matière par couleur
export class Auto extends Kit {
  constructor(kits, ctx) { super('auto'); this.kits = kits; this.ctx = ctx; this.mt = null; this.leger = ctx === 'humain'; }
  get empty() { return true; }
  geo(g, x, y, z, col, o = {}) {
    if (g.meuble) { const b = this.base; _m.compose(_v.set(x, y, z), _q.setFromEuler(_e.set(0, o.ry || 0, 0)), _s.set(o.sx ?? 1, 1, o.sz ?? 1)); const nb = _m.clone(); if (b) nb.premultiply(b); const c = this.ctx; this.base = nb; this.ctx = 'meuble'; g.meuble(this); this.base = b; this.ctx = c; return this; }
    const k = this.kits.brut(o.mt || this.mt || (g.attributes.color ? 'mat' : matiere(col, this.ctx))); k.bone = this.bone; k.skin = this.skin; k.base = this.base; k.geo(g, x, y, z, col, o); return this;
  }
}
const NOMS = { plank: 'bardage', wood: 'bois', log: 'rondins', stone: 'pierre', plaster: 'platre', tile: 'faience', snow: 'neige', lamp: 'lampe', glass: 'verre', cloth: 'toile', asph: 'tassee', berg: 'glacier' };
export class Kits {
  constructor(ctx) { this.k = {}; this.a = {}; this.ctx = ctx; }
  brut(n) { return this.k[n] || (this.k[n] = new Kit(n)); }
  m(n) { if (n === 'vc') return this.a.vc || (this.a.vc = new Auto(this, this.ctx)); if (n === 'gloss') return this.a.gl || (this.a.gl = new Auto(this, this.ctx || 'lisse')); return this.brut(NOMS[n] || n); }
}
// boîte à arêtes biseautées : 24 sommets seulement, la lumière glisse sur les bords
function biseau(w, h, d, r) {
  const g = new THREE.BufferGeometry(), P = [], N = [], I = [], H = [w / 2, h / 2, d / 2], id = {}; const key = (a, sx, sy, sz) => `${a}${sx}${sy}${sz}`;
  for (let a = 0; a < 3; a++) for (const s of [-1, 1]) for (const p of [-1, 1]) for (const q of [-1, 1]) { const b = (a + 1) % 3, c = (a + 2) % 3, v = [0, 0, 0], n = [0, 0, 0], S = [0, 0, 0]; S[a] = s; S[b] = p; S[c] = q; v[a] = s * H[a]; v[b] = p * (H[b] - r); v[c] = q * (H[c] - r); n[a] = s; id[key(a, ...S)] = P.length / 3; P.push(...v); N.push(...n); }
  const V = i => new THREE.Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]), tri = (a, b, c) => { const A = V(a), n = V(b).sub(A).cross(V(c).sub(A)), m = A.add(V(b)).add(V(c)); n.dot(m) > 0 ? I.push(a, b, c) : I.push(a, c, b); }, quad = (a, b, c, e) => { tri(a, b, c); tri(a, c, e); }, G = (a, S) => id[key(a, ...S)];
  for (let a = 0; a < 3; a++) { const b = (a + 1) % 3, c = (a + 2) % 3; for (const s of [-1, 1]) { const S = (p, q) => { const o = [0, 0, 0]; o[a] = s; o[b] = p; o[c] = q; return o; }; quad(G(a, S(-1, -1)), G(a, S(1, -1)), G(a, S(1, 1)), G(a, S(-1, 1))); } for (const p of [-1, 1]) for (const q of [-1, 1]) { const S = e => { const o = [0, 0, 0]; o[a] = e; o[b] = p; o[c] = q; return o; }; quad(G(b, S(-1)), G(b, S(1)), G(c, S(1)), G(c, S(-1))); } }
  for (const x of [-1, 1]) for (const y of [-1, 1]) for (const z of [-1, 1]) tri(G(0, [x, y, z]), G(1, [x, y, z]), G(2, [x, y, z]));
  g.setAttribute('position', new THREE.Float32BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3)); g.setIndex(I); return g;
}
function roundBox(w, h, d, r) {
  r = Math.min(r, w / 2, h / 2, d / 2); const g = new THREE.BoxGeometry(1, 1, 1, 5, 5, 5), p = g.attributes.position, n = g.attributes.normal, H = [w / 2, h / 2, d / 2], a = [0, 0, 0], c = [0, 0, 0], K = { 5: 1, 3: .46, 1: 0 };
  for (let i = 0; i < p.count; i++) { for (let k = 0; k < 3; k++) { const t = p.getComponent(i, k), e = K[Math.round(Math.abs(t) * 10)] ?? 0, q = Math.sign(t) * (H[k] - r + e * r); a[k] = q; c[k] = Math.max(-(H[k] - r), Math.min(H[k] - r, q)); } const dx = a[0] - c[0], dy = a[1] - c[1], dz = a[2] - c[2], l = Math.hypot(dx, dy, dz) || 1; p.setXYZ(i, c[0] + dx / l * r, c[1] + dy / l * r, c[2] + dz / l * r); n.setXYZ(i, dx / l, dy / l, dz / l); }
  return g;
}
