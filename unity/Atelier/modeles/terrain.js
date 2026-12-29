// Relief : hauteur analytique (partagée avec la physique), tuiles de neige, montagnes, route, lac gelé, forêts.
import * as THREE from '../../../vendor/three.module.min.js'; import { PLACES } from '../../../js/data.js';
const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t;
const rectD = (x, z, x0, z0, x1, z1) => Math.hypot(Math.max(x0 - x, 0, x - x1), Math.max(z0 - z, 0, z - z1));
export const TRACKS = [[[0, 44], [6, 70], [16, 100], [18, 140]], [[60, 36], [66, 10], [58, -24], [66, -54]], [[-60, 36], [-64, 0], [-74, -50], [-88, -92]], [[72, -100], [110, -118], [150, -124]]];
export function trackD(x, z) { let m = 1e9; for (const t of TRACKS) for (let i = 1; i < t.length; i++) { const [ax, az] = t[i - 1], [bx, bz] = t[i], dx = bx - ax, dz = bz - az, k = Math.min(1, Math.max(0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz))); m = Math.min(m, Math.hypot(x - ax - dx * k, z - az - dz * k)); } return m; }
const L = PLACES.lac, ICE_Y = -.46; export const LAKE_R = 27;
export const lakeR = (x, z) => Math.hypot(x - L.x, (z - L.z) * 1.12) * (1 - .05 * Math.sin(Math.atan2(z - L.z, x - L.x) * 3 + 1));
export const onIce = (x, z) => lakeR(x, z) < LAKE_R - .5;
// congères repoussées au bord de la route par le chasse-neige (interrompues aux accès)
const GAPS = [[[-26, 26], [-66, -54], [54, 66], [-146, -90], [78, 114]], [[-7, 7]]];
export function bank(x, z) { const d = z - 40, a = Math.abs(d) - 5.4; if (a < -1.3 || a > 1.6) return 0; let k = 1; for (const [p, q] of GAPS[d > 0 ? 1 : 0]) k = Math.min(k, 1 - ss(p - 3, p, x) * (1 - ss(q, q + 3, x))); return k * (.55 + .16 * Math.sin(x * .7) * Math.sin(x * .23 + 1)) * Math.exp(-((a / .75) ** 2)); }
function base(x, z) {
  const K = PLACES.meteo, A = PLACES.arche, G = PLACES.sommet;
  const m = Math.min(ss(0, 40, rectD(x, z, -50, -34, 54, 40)), ss(9, 40, Math.abs(z - 40)), ss(20, 52, Math.hypot(x - 96, z - 27)), ss(38, 70, Math.hypot(x + 118, z - 14)), ss(30, 58, Math.hypot(x - L.x, z - L.z)));
  let d = 0; if (m > 0) {
    const r1 = .5 + .5 * Math.sin(x * .019 + Math.sin(z * .011) * 1.3 + z * .009), r2 = .5 + .5 * Math.sin(x * .036 + z * .047 + Math.sin(x * .017) * 2), far = ss(150, 300, Math.hypot(x, z));
    d = r1 ** 1.5 * 8 + r2 * 2.4 + Math.sin(x * .11 + z * .07) * .22 + far * 12 + 24 * Math.exp(-(((x - G.x) / 50) ** 2) - (((z - G.z) / 38) ** 2)); d *= mix(.5, 1, ss(2, 16, trackD(x, z)));
  }
  let h = m * d; h = mix(2.6, h, ss(16, 36, Math.hypot(x - K.x, z - K.z))); h = mix(1.8, h, ss(16, 34, Math.hypot(x - A.x, z - A.z)));
  const ro = lakeR(x, z); return ro < 36 ? mix(-.5, h, ss(LAKE_R - 1, 35, ro)) : h;
}
export const H = (x, z) => { const z0 = Math.abs(Math.abs(z - 40) - 5.4); return base(x, z) + (z0 < 1.7 ? bank(x, z) : 0) + (onIce(x, z) ? ICE_Y + .5 : 0); };
export const LIMIT = 300;
export function groundN(x, z, out) { const e = .6; return out.set(H(x - e, z) - H(x + e, z), 2 * e, H(x, z - e) - H(x, z + e)).normalize(); }
// massifs forestiers [x, z, rayon] : servent aussi à dessiner la carte
export const FOREST = [[-78, -34, 36], [112, -34, 34], [30, -84, 34], [138, -80, 28], [62, 92, 40], [-48, 92, 42], [-150, -46, 36], [-176, 78, 30], [-104, 78, 30], [150, 82, 36], [-24, -92, 34], [-34, -170, 42], [62, -170, 38], [186, -20, 30], [-60, 6, 13], [64, 0, 12], [-150, -130, 34], [80, 170, 34], [-60, 178, 36]];
export const WOOD = [[-46, -22], [34, -44], [70, -36], [104, -62], [-70, -28], [26, 74], [-34, 70], [-96, 58], [-78, -76], [118, -100]].map(([x, z], i) => ({ x, z, i }));
const seedR = s => () => (s = s * 16807 % 2147483647) / 2147483647;
export function treeSpots() {
  const R = seedR(4242), out = []; for (const [fx, fz, fr] of FOREST) for (let i = 0, n = Math.round(fr * .72); i < n; i++) { const a = R() * 6.283, r = Math.sqrt(R()) * fr, x = fx + Math.cos(a) * r, z = fz + Math.sin(a) * r, s = .75 + R() * .75; if (Math.abs(z - 40) < 11 || trackD(x, z) < 5 || rectD(x, z, -46, -32, 52, 42) < 2 || lakeR(x, z) < 33 || Math.hypot(x - 96, z - 27) < 24 || (Math.abs(x + 118) < 30 && z > -6 && z < 40) || Math.hypot(x + 92, z + 112) < 18 || Math.hypot(x - 168, z + 128) < 19 || Math.hypot(x - 18, z - 158) < 12 || Math.max(Math.abs(x), Math.abs(z)) > 292 || WOOD.some(w => Math.hypot(w.x - x, w.z - z) < 3) || out.some(p => Math.hypot(p[0] - x, p[2] - z) < 2.6)) continue; out.push([x, H(x, z) - .12, z, R() * 6.28, s]); } return out;
}
// Maillages bruts : couleur = (roche, neige tassée, glace, creux), lue par le matériau du terrain.
const brut = (nom, groupe, P, N, C, U, I) => ({ nom, groupe, P, N, C, U, I });
export function buildTerrain(K) {
  const out = [], CH = 8, SZ = 640, S = SZ / CH, N = 46;
  for (let cj = 0; cj < CH; cj++) for (let ci = 0; ci < CH; ci++) {
    const x0 = -SZ / 2 + ci * S, z0 = -SZ / 2 + cj * S, v = [], n = [], c = [], u = [], ix = [], e = 1.1;
    for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
      const x = x0 + i / N * S, z = z0 + j / N * S, h = base(x, z), nx = base(x - e, z) - base(x + e, z), nz = base(x, z - e) - base(x, z + e), l = Math.hypot(nx, 2 * e, nz), ny = 2 * e / l; v.push(x, h, z); n.push(nx / l, ny, nz / l); u.push(x * .22, z * .22);
      const cv = base(x + 6, z) + base(x - 6, z) + base(x, z + 6) + base(x, z - 6) - 4 * h, td = trackD(x, z); c.push(ss(.84, .7, ny), Math.min(1, (1 - ss(1.4, 4.4, td)) * .8 + (1 - ss(.4, 1.6, Math.abs(td - 1))) * .2), 1 - ss(LAKE_R, LAKE_R + 7, lakeR(x, z)), 1 - Math.min(.45, ss(0, 2.4, cv) * .45));
      if (i && j) { const a = (j - 1) * (N + 1) + i - 1, b = a + N + 1; ix.push(a, b, a + 1, a + 1, b, b + 1); }
    }
    out.push(brut(`sol_${ci}_${cj}`, 'terrain', v, n, c, u, ix));
  }
  const mk = K.m('vc'); for (let x = -316; x < 320; x += 8) if (Math.abs(x) > 6) mk.box(3, .012, .14, x, .046, 40, '#f4f7fa', { mt: 'mat' }); for (let x = -312; x < 316; x += 24) for (const q of [-1, 1]) { const z = 40 + q * 4.55; if (bank(x, 40 + q * 5.4) < .2) continue; balise(mk, x, 0, z, 1.5); }
  for (const t of TRACKS) for (let i = 1; i < t.length; i++) { const [ax, az] = t[i - 1], [bx, bz] = t[i], L2 = Math.hypot(bx - ax, bz - az), m = Math.floor(L2 / 14); for (let j = 1; j <= m; j++) { const f = j / m, x = ax + (bx - ax) * f + (bz - az) / L2 * 3.1, z = az + (bz - az) * f - (bx - ax) / L2 * 3.1; balise(mk, x, H(x, z), z, 1.7); } }
  { const v = [], n = [], c = [], u = [], ix = []; for (let i = 0; i <= 160; i++) for (let j = 0; j <= 10; j++) { const x = -320 + i * 4, z = 40 - 4.1 + j * .82, r = Math.abs(Math.abs(j - 5) - 2.2); v.push(x, .035, z); n.push(0, 1, 0); u.push(x * .22, z * .22); c.push(0, 1 - .25 * Math.exp(-r * r), .22 * Math.exp(-r * r * 1.5), 1); if (i && j) { const a = (i - 1) * 11 + j - 1, b = a + 11; ix.push(a, a + 1, b, a + 1, b + 1, b); } } out.push(brut('route', 'terrain', v, n, c, u, ix)); }
  { const v = [], n = [], c = [], u = [], ix = [], A = [-1.35, -.8, -.5, -.2, .1, .4, .9, 1.6], w = A.length, cr = (x, z, j) => bank(x, z) * (1 + .22 * Math.sin(x * 1.9 + j) * Math.sin(x * .8 + j * 2) + .1 * Math.sin(x * 5.3 + z * 3)); for (const q of [-1, 1]) { const o0 = v.length / 3; let row = 0; for (let x = -318; x <= 318; x += .75, row++) for (let j = 0; j < w; j++) { const z = 40 + q * (5.4 + A[j]), y = cr(x, z, j); v.push(x, y - (bank(x, z) < .04 ? .06 : 0), z); const e = .25, nx = cr(x - e, z, j) - cr(x + e, z, j), nz = bank(x, z - e) - bank(x, z + e), l = Math.hypot(nx, 2 * e, nz); n.push(nx / l, 2 * e / l, nz / l); c.push(0, A[j] < -.5 ? .45 : .1, 0, A[j] < -.5 ? .8 : 1); u.push(x * .4, z * .4); if (row && j) { const a = o0 + (row - 1) * w + j - 1, b = a + w; q > 0 ? ix.push(a, a + 1, b, a + 1, b + 1, b) : ix.push(a, b, a + 1, a + 1, b, b + 1); } } } out.push(brut('congeres', 'terrain', v, n, c, u, ix)); }
  // lac gelé : anneaux, pour que la neige soufflée morde sur les bords
  { const n = 96, R = [0, .35, .6, .8, .92, 1], v = [], u = [], nn = [], c = [], ix = []; for (let q = 0; q < R.length; q++) for (let i = 0; i <= n; i++) { const a = i / n * 6.28319; let r = 24; for (let k = 0; k < 60 && lakeR(L.x + Math.cos(a) * r, L.z + Math.sin(a) * r) < LAKE_R + .6; k++) r += .15; const x = L.x + Math.cos(a) * r * R[q], z = L.z + Math.sin(a) * r * R[q]; v.push(x, ICE_Y, z); nn.push(0, 1, 0); u.push(x * .06, z * .06); c.push(0, 0, 1, ss(.86, 1, R[q])); if (q && i) { const e = (q - 1) * (n + 1) + i - 1, b = e + n + 1; ix.push(e, e + 1, b, e + 1, b + 1, b); } } out.push(brut('lac', 'glace', v, nn, c, u, ix)); }
  // montagnes : crêtes érodées, la roche affleure dans les pentes raides
  { const v = [], c = [], u = [], ix = [], NN = 560, MM = 34, hs = (x, y) => { const q = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return q - Math.floor(q); }, ns = (x, y) => { const X = Math.floor(x), Y = Math.floor(y), f = x - X, e = y - Y, a = f * f * (3 - 2 * f), b = e * e * (3 - 2 * e); return mix(mix(hs(X, Y), hs(X + 1, Y), a), mix(hs(X, Y + 1), hs(X + 1, Y + 1), a), b); }, rg = (x, y) => { let r = 0, a = .56, q = 1; for (let o = 0; o < 6; o++) { const m = 1 - Math.abs(2 * ns(x, y) - 1); r += m * m * a * q; q = Math.min(1, m * 1.6); x = x * 2.03 + 3.1; y = y * 2.03 + 1.7; a *= .5; } return r; };
    for (let i = 0; i <= NN; i++) { const a = i / NN * Math.PI * 2, nf = .45 + .55 * ss(-.5, .5, -Math.cos(a)); for (let j = 0; j <= MM; j++) { const q = j / MM, r = 312 + q * 340, x = Math.sin(a) * r, z = Math.cos(a) * r, env = Math.sin(Math.min(1, q * 1.12) * Math.PI * .78); v.push(x, 14 * (1 - q) + 26 * q + 175 * nf * env * rg(x * .0074 + 40, z * .0074 + 40) * (.6 + .6 * ns(x * .004 + 9, z * .004)) - (j ? 0 : 22), z); u.push(x * .03, z * .03); if (i && j) { const w = MM + 1, p = (i - 1) * w + j - 1, b = p + w; ix.push(p, p + 1, b, p + 1, b + 1, b); } } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setIndex(ix); g.computeVertexNormals(); const n = g.attributes.normal, w = MM + 1; for (let j = 0; j < w; j++) { const a = j, b = NN * w + j, q = [0, 1, 2].map(k => n.getComponent(a, k) + n.getComponent(b, k)), l = Math.hypot(...q); n.setXYZ(a, ...q.map(e => e / l)); n.setXYZ(b, ...q.map(e => e / l)); }
    let haut = 0; for (let i = 0; i < n.count; i++) haut += n.getY(i); if (haut < 0) { for (let i = 0; i < ix.length; i += 3) [ix[i + 1], ix[i + 2]] = [ix[i + 2], ix[i + 1]]; for (let i = 0; i < n.count; i++) n.setXYZ(i, -n.getX(i), -n.getY(i), -n.getZ(i)); }
    for (let i = 0; i < n.count; i++) { const y = n.getY(i), h = v[i * 3 + 1]; { const j = i % (MM + 1), k = Math.floor(i / (MM + 1)), cr = .5 + .5 * Math.sin(k * .9 + Math.sin(j * .8) * 2); c.push(1 - ss(.56, .86, y + (hs(k, j) - .5) * .12 - cr * .06), 0, 0, 1); } } out.push(brut('montagnes', 'terrain', v, [...n.array], c, u, ix)); }
  // pierres enneigées, éparpillées
  let s = 77; const R = (a = 0, b = 1) => { s = s * 16807 % 2147483647; return a + s / 2147483647 * (b - a); }, pts = []; for (let i = 0; i < 130; i++) { const a = R(0, 6.28), r = R(62, 285), x = Math.cos(a) * r, z = Math.sin(a) * r; if (Math.abs(z - 40) < 9 || Math.hypot(x - 78, z + 78) < 31) continue; pts.push([x, H(x, z) - .05, z, R(0, 6), R(.5, 1.7)]); }
  return { maillages: out, rochers: pts };
}
const balise = (k, x, y, z, h) => { k.cyl(.035, .035, h, x, y + h / 2, z, '#d9402f', { seg: 7 }); k.cyl(.038, .038, .24, x, y + h * .86, z, '#f6f8fa', { seg: 7 }); };
export function rocher(K, sd) { const g = new THREE.IcosahedronGeometry(.8, 3), p = g.attributes.position, v = new THREE.Vector3(), f = (x, y, z) => Math.sin(x * 3.1 + sd) * Math.sin(y * 2.7 + sd * 2) * Math.sin(z * 3.3 - sd) * .22 + Math.sin(x * 7 + z * 5 + sd) * .06; const pos = []; for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i); const l = v.length(), q = 1 + f(v.x, v.y, v.z) / l; p.setXYZ(i, v.x * q, v.y * q * .72, v.z * q); } g.computeVertexNormals(); K.m('roche').geo(g, 0, .1, 0, '#ffffff', { wuv: 1 }); K.m('snow').sph(.6, .3, .58, .04, .46, 0, '#ffffff', { seg: 14 }); }
export function troncCouche(K) { const q = K.m('vc'), e = K.m('ecorce'); e.cyl(.2, .26, 3.4, 0, .3, 0, '#ffffff', { seg: 11, rz: 1.5 }); q.cyl(.19, .19, .02, -1.72, .26, 0, '#dcb98a', { seg: 12, rz: 1.5 }); for (let i = 0; i < 5; i++) e.cyl(.03, .05, .8, -1 + i * .55, .6, (i % 2 ? .2 : -.2), '#ffffff', { seg: 6, rx: i % 2 ? .8 : -.8 }); K.m('snow').sph(1.2, .12, .22, .3, .5, 0, '#ffffff', { seg: 12 }); }
