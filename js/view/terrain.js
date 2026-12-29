// Relief : hauteur analytique (partagée avec la physique), tuiles de neige, montagnes, route, lac gelé, forêts.
import * as THREE from 'three'; import { MAT } from './materials.js'; import { Kit } from './kit.js'; import { PLACES } from '../data.js';
const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t;
const rectD = (x, z, x0, z0, x1, z1) => Math.hypot(Math.max(x0 - x, 0, x - x1), Math.max(z0 - z, 0, z - z1));
export const TRACKS = [[[0, 44], [6, 70], [16, 100], [18, 140]], [[60, 36], [66, 10], [58, -24], [66, -54]], [[-60, 36], [-64, 0], [-74, -50], [-88, -92]], [[72, -100], [110, -118], [150, -124]]];
export function trackD(x, z) { let m = 1e9; for (const t of TRACKS) for (let i = 1; i < t.length; i++) { const [ax, az] = t[i - 1], [bx, bz] = t[i], dx = bx - ax, dz = bz - az, k = Math.min(1, Math.max(0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz))); m = Math.min(m, Math.hypot(x - ax - dx * k, z - az - dz * k)); } return m; }
const L = PLACES.lac, ICE_Y = -.46; export const LAKE_R = 27;
const lakeR = (x, z) => Math.hypot(x - L.x, (z - L.z) * 1.12) * (1 - .05 * Math.sin(Math.atan2(z - L.z, x - L.x) * 3 + 1));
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
const C = c => new THREE.Color(c);
export function buildTerrain(scene) {
  const g = new THREE.Group(), CH = 8, SZ = 640, S = SZ / CH, N = 27, c1 = C('#f3f7fb'), c2 = C('#c9d9ec'), rock = C('#7b8796'), trk = C('#cdd8e4'), rut = C('#aebccb'), icy = C('#d4e6f3'), t = C();
  for (let cj = 0; cj < CH; cj++) for (let ci = 0; ci < CH; ci++) {
    const x0 = -SZ / 2 + ci * S, z0 = -SZ / 2 + cj * S, v = [], n = [], c = [], u = [], ix = [], e = 1.4;
    for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
      const x = x0 + i / N * S, z = z0 + j / N * S, h = base(x, z), nx = base(x - e, z) - base(x + e, z), nz = base(x, z - e) - base(x, z + e), l = Math.hypot(nx, 2 * e, nz); v.push(x, h, z); n.push(nx / l, 2 * e / l, nz / l); u.push(x * .22, z * .22);
      const cv = base(x + 6, z) + base(x - 6, z) + base(x, z + 6) + base(x, z - 6) - 4 * h, ny = 2 * e / l; t.copy(c1).lerp(c2, Math.min(.85, ss(0, 2.4, cv) * .7 + ss(.97, .8, ny) * .35)); t.lerp(rock, ss(.8, .66, ny) * .8); const td = trackD(x, z); t.lerp(trk, (1 - ss(1.4, 4.4, td)) * .85).lerp(rut, (1 - ss(.4, 1.6, Math.abs(td - 1))) * .3); t.lerp(icy, 1 - ss(LAKE_R, LAKE_R + 7, lakeR(x, z))); c.push(t.r, t.g, t.b);
      if (i && j) { const a = (j - 1) * (N + 1) + i - 1, b = a + N + 1; ix.push(a, b, a + 1, a + 1, b, b + 1); }
    }
    const geo = new THREE.BufferGeometry(); for (const [k, a, q] of [['position', v, 3], ['normal', n, 3], ['color', c, 3], ['uv', u, 2]]) geo.setAttribute(k, new THREE.Float32BufferAttribute(a, q)); geo.setIndex(ix);
    const m = new THREE.Mesh(geo, MAT.snow); m.receiveShadow = true; m.matrixAutoUpdate = false; g.add(m);
  }
  // route, marquage, congères et balises
  const road = new THREE.PlaneGeometry(640, 8.2, 1, 1); road.rotateX(-Math.PI / 2); const uv = road.attributes.uv; for (let i = 0; i < 4; i++) uv.setXY(i, uv.getX(i) * 90, uv.getY(i) * 1.15); const rm = new THREE.Mesh(road, MAT.asph); rm.position.set(0, .035, 40); rm.receiveShadow = true; g.add(rm);
  const mk = new Kit(); for (let x = -316; x < 320; x += 8) if (Math.abs(x) > 6) mk.box(3, .012, .14, x, .046, 40, '#f4f7fa'); for (let x = -312; x < 316; x += 24) for (const q of [-1, 1]) { const z = 40 + q * 4.55; if (bank(x, 40 + q * 5.4) < .2) continue; mk.cyl(.035, .035, 1.5, x, .75, z, '#d9402f', { seg: 5 }); mk.cyl(.037, .037, .22, x, 1.3, z, '#f6f8fa', { seg: 5 }); } g.add(mk.mesh(MAT.vc, { cast: false }));
  { const v = [], n = [], c = [], u = [], ix = [], A = [-1.35, -.8, -.35, 0, .4, .9, 1.6], w = A.length; for (const q of [-1, 1]) { const o0 = v.length / 3; let row = 0; for (let x = -318; x <= 318; x += 1.5, row++) for (let j = 0; j < w; j++) { const z = 40 + q * (5.4 + A[j]), y = bank(x, z), k = 1 + .22 * Math.sin(x * 1.9 + j) * Math.sin(x * .8 + j * 2); v.push(x, y * k - (y < .04 ? .06 : 0), z); const e = .25, nx = bank(x - e, z) - bank(x + e, z), nz = bank(x, z - e) - bank(x, z + e), l = Math.hypot(nx, 2 * e, nz); n.push(nx / l, 2 * e / l, nz / l); const s = A[j] < -.5 ? .82 : 1; c.push(.88 * s, .92 * s, .97 * s); u.push(x * .4, z * .4); if (row && j) { const a = o0 + (row - 1) * w + j - 1, b = a + w; q > 0 ? ix.push(a, a + 1, b, a + 1, b + 1, b) : ix.push(a, b, a + 1, a + 1, b, b + 1); } } } const geo = new THREE.BufferGeometry(); for (const [k, a, q] of [['position', v, 3], ['normal', n, 3], ['color', c, 3], ['uv', u, 2]]) geo.setAttribute(k, new THREE.Float32BufferAttribute(a, q)); geo.setIndex(ix); const m = new THREE.Mesh(geo, MAT.snow); m.receiveShadow = true; g.add(m); }
  // lac gelé
  { const n = 72, v = [L.x, ICE_Y, L.z], u = [L.x * .06, L.z * .06], ix = []; for (let i = 0; i <= n; i++) { const a = i / n * 6.2832; let r = 24; for (let k = 0; k < 40 && lakeR(L.x + Math.cos(a) * r, L.z + Math.sin(a) * r) < LAKE_R + .6; k++) r += .2; const x = L.x + Math.cos(a) * r, z = L.z + Math.sin(a) * r; v.push(x, ICE_Y, z); u.push(x * .06, z * .06); if (i) ix.push(0, i + 1, i); } const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); geo.setAttribute('uv', new THREE.Float32BufferAttribute(u, 2)); geo.setIndex(ix); geo.computeVertexNormals(); const m = new THREE.Mesh(geo, MAT.ice); m.receiveShadow = true; g.add(m); }
  // montagnes tout autour : roche dans les pentes raides, neige ailleurs
  const v = [], c = [], ix = [], NN = 320, MM = 15, hs = (x, y) => { const q = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return q - Math.floor(q); }, ns = (x, y) => { const X = Math.floor(x), Y = Math.floor(y), f = x - X, e = y - Y, a = f * f * (3 - 2 * f), b = e * e * (3 - 2 * e); return mix(mix(hs(X, Y), hs(X + 1, Y), a), mix(hs(X, Y + 1), hs(X + 1, Y + 1), a), b); }, rg = (x, y) => { let r = 0, a = .56, q = 1; for (let o = 0; o < 5; o++) { const n = 1 - Math.abs(2 * ns(x, y) - 1); r += n * n * a * q; q = Math.min(1, n * 1.6); x = x * 2.03 + 3.1; y = y * 2.03 + 1.7; a *= .5; } return r; };
  for (let i = 0; i <= NN; i++) { const a = i / NN * Math.PI * 2, nf = .45 + .55 * ss(-.5, .5, -Math.cos(a)); for (let j = 0; j <= MM; j++) { const q = j / MM, r = 312 + q * 340, x = Math.sin(a) * r, z = Math.cos(a) * r, env = Math.sin(Math.min(1, q * 1.12) * Math.PI * .78); v.push(x, 14 * (1 - q) + 26 * q + 175 * nf * env * rg(x * .0074 + 40, z * .0074 + 40) * (.6 + .6 * ns(x * .004 + 9, z * .004)) - (j ? 0 : 22), z); if (i && j) { const w = MM + 1, p = (i - 1) * w + j - 1, b = p + w; ix.push(p, p + 1, b, p + 1, b + 1, b); } } }
  const mg = new THREE.BufferGeometry(); mg.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); mg.setIndex(ix); mg.computeVertexNormals(); const nn = mg.attributes.normal, rk = C('#56657a'), rk2 = C('#3f4c60'), sw = C('#eef4fb'); for (let i = 0; i < nn.count; i++) { const y = Math.abs(nn.getY(i)), h = v[i * 3 + 1]; t.copy(rk2).lerp(rk, hs(i, 3)).lerp(sw, ss(.5, .78, y + (hs(i, 7) - .5) * .16 + h * .0008)); c.push(t.r, t.g, t.b); } mg.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); const mm = new THREE.Mesh(mg, new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide })); mm.frustumCulled = false; g.add(mm);
  scene.add(g); return g;
}
// Sapin enneigé : étages de branches dentelées, neige sur le dessus. hi = version détaillée de près.
export function firGeo(sd = 1, h = 7, hi = 1) {
  const R = seedR(sd * 911 + 7), k = new Kit(), T = hi ? 7 : 3, N = hi ? 11 : 6, sn = C('#f2f7fc'), gr = C('#2c5546'), dk = C('#17342c'), t = C(); k.cyl(.07, .19, h * .4, 0, h * .18, 0, '#5a4638', { seg: hi ? 7 : 4 });
  for (let q = 0; q < T; q++) {
    const f = q / (T - 1), y0 = h * (.13 + .68 * f), y1 = Math.min(h, y0 + h * (hi ? .25 : .42) * (1 - .15 * f)), r = h * .27 * (1 - f * .84) + .12, a0 = R() * 6, v = [], c = [], ix = [], put = (a, rr, y, col) => { v.push(Math.cos(a) * rr, y, Math.sin(a) * rr); c.push(col.r, col.g, col.b); };
    for (let j = 0; j <= N; j++) { const a = a0 + j / N * 6.2832, tip = j % 2, e = tip ? 1 : .7, w = .9 + R() * .2; put(a, .03, y1, sn); put(a, r * .5 * w, mix(y1, y0, .48) + h * .012, t.copy(sn).lerp(gr, .12 + R() * .25)); put(a, r * e * w, y0 + (tip ? -.02 : .1) * h * .2, t.copy(tip ? gr : dk).lerp(sn, tip ? .3 + R() * .35 : .06)); put(a, r * .3, y0 + h * .04, dk); if (j) { const b = (j - 1) * 4; for (let m = 0; m < 3; m++) ix.push(b + m, b + 4 + m, b + 1 + m, b + 1 + m, b + 4 + m, b + 5 + m); } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); g.setIndex(ix); g.computeVertexNormals(); k.geo(g, 0, 0, 0, null);
  } return k.build();
}
export function scatter(geo, mat, pts, o = {}) { const m = new THREE.InstancedMesh(geo, mat, pts.length), d = new THREE.Object3D(); pts.forEach((p, i) => { d.position.set(p[0], p[1] ?? H(p[0], p[2]), p[2]); d.rotation.y = p[3] || 0; d.scale.setScalar(p[4] || 1); d.updateMatrix(); m.setMatrixAt(i, d.matrix); }); m.castShadow = o.cast ?? true; m.receiveShadow = true; m.computeBoundingSphere(); m.matrixAutoUpdate = false; return m; }
// Forêts découpées en secteurs : modèle détaillé de près, simplifié au loin, rien hors du champ.
export class Forest {
  constructor(scene) { const pts = treeSpots(), by = {}; this.sec = []; this.cols = pts.map(p => ({ x0: p[0] - .28, x1: p[0] + .28, z0: p[2] - .28, z1: p[2] + .28, low: 1 })); const hi = [firGeo(1, 7.4), firGeo(2, 6)], lo = [firGeo(3, 7.4, 0), firGeo(4, 6, 0)]; for (const p of pts) (by[Math.floor(p[0] / 64) + ',' + Math.floor(p[2] / 64)] ||= []).push(p); for (const k in by) { const l = by[k], q = { x: l.reduce((a, p) => a + p[0], 0) / l.length, z: l.reduce((a, p) => a + p[2], 0) / l.length, hi: new THREE.Group(), lo: new THREE.Group() }; for (const i of [0, 1]) { const s = l.filter((_, j) => j % 2 === i); if (!s.length) continue; q.hi.add(scatter(hi[i], MAT.leaf, s)); q.lo.add(scatter(lo[i], MAT.leaf, s, { cast: false })); } scene.add(q.hi, q.lo); this.sec.push(q); } this.n = pts.length; this.t = 0; }
  update(p, dt, q = 1) { if ((this.t -= dt) > 0) return; this.t = .3; for (const s of this.sec) { const d = Math.hypot(p.x - s.x, p.z - s.z), h = d < 46 + 26 * q; s.hi.visible = h; s.lo.visible = !h; } }
}
