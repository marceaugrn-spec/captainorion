// Relief : hauteur analytique (partagée avec la physique), tuiles de terrain, Atlas, routes, palmiers.
import * as THREE from 'three'; import { MAT, TEX } from './materials.js'; import { Kit } from './kit.js'; import { PLACES } from '../data.js';
const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t;
const rectD = (x, z, x0, z0, x1, z1) => Math.hypot(Math.max(x0 - x, 0, x - x1), Math.max(z0 - z, 0, z - z1));
export const TRACKS = [[[0, 44], [6, 70], [16, 100], [18, 140]], [[60, 36], [66, 10], [58, -24], [66, -54]], [[-60, 36], [-64, 0], [-74, -50], [-88, -92]], [[72, -100], [110, -118], [150, -124]]];
export function trackD(x, z) { let m = 1e9; for (const t of TRACKS) for (let i = 1; i < t.length; i++) { const [ax, az] = t[i - 1], [bx, bz] = t[i], dx = bx - ax, dz = bz - az, k = Math.min(1, Math.max(0, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz))); m = Math.min(m, Math.hypot(x - ax - dx * k, z - az - dz * k)); } return m; }
export function H(x, z) {
  const O = PLACES.oasis, K = PLACES.kasbah, A = PLACES.arche, G = PLACES.dune;
  const m = Math.min(ss(0, 34, rectD(x, z, -50, -34, 54, 40)), ss(8, 34, Math.abs(z - 40)), ss(18, 46, Math.hypot(x - 96, z - 27)), ss(38, 66, Math.hypot(x + 118, z - 14)), ss(26, 50, Math.hypot(x - O.x, z - O.z)));
  let d = 0; if (m > 0) {
    const r1 = 1 - Math.abs(Math.sin(x * .019 + Math.sin(z * .011) * 1.3 + z * .009)), r2 = 1 - Math.abs(Math.sin(x * .043 + z * .061 + Math.sin(x * .017) * 2)), amp = 1 + ss(60, 150, z) * .9 - ss(-40, -110, z) * .45;
    d = Math.pow(r1, 1.7) * 8.5 * amp + r2 * r2 * 2.1 * amp + Math.sin(x * .11 + z * .07) * .25 + ss(-150, -300, z) * 26; d += 17 * Math.exp(-(((x - G.x) / 44) ** 2) - (((z - G.z) / 30) ** 2)); d *= mix(.35, 1, ss(2, 14, trackD(x, z)) * .6 + .4);
  }
  let h = m * d; h = mix(2.6, h, ss(16, 34, Math.hypot(x - K.x, z - K.z))); h = mix(1.8, h, ss(16, 32, Math.hypot(x - A.x, z - A.z)));
  const ro = Math.hypot(x - O.x, (z - O.z) * 1.15); if (ro < 21) h -= 2.4 * (1 - ss(9, 20, ro)); return h;
}
export const LIMIT = 300;
export function groundN(x, z, out) { const e = .6; return out.set(H(x - e, z) - H(x + e, z), 2 * e, H(x, z - e) - H(x, z + e)).normalize(); }
export function buildTerrain(scene) {
  const g = new THREE.Group(), CH = 8, SZ = 640, S = SZ / CH, N = 27, c1 = new THREE.Color('#d79b62'), c2 = new THREE.Color('#c47a48'), rock = new THREE.Color('#a1714f'), green = new THREE.Color('#7f8a4b'), trk = new THREE.Color('#b98a5e'), light = new THREE.Color('#e9bd85'), t = new THREE.Color();
  for (let cj = 0; cj < CH; cj++) for (let ci = 0; ci < CH; ci++) {
    const x0 = -SZ / 2 + ci * S, z0 = -SZ / 2 + cj * S, v = [], n = [], c = [], u = [], ix = [], nn = new THREE.Vector3();
    for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
      const x = x0 + i / N * S, z = z0 + j / N * S, h = H(x, z); v.push(x, h, z); groundN(x, z, nn); n.push(nn.x, nn.y, nn.z); u.push(x * .32, z * .32);
      t.copy(c1).lerp(light, ss(2, 13, h) * .7).lerp(c2, .5 * ss(.15, -.3, nn.x) * (1 - nn.y * .5)); t.lerp(rock, ss(-70, -190, z) * .7); const O = PLACES.oasis, od = Math.hypot(x - O.x, z - O.z); t.lerp(green, (1 - ss(20, 36, od)) * .75); t.lerp(trk, (1 - ss(1.2, 4, trackD(x, z))) * .75); const q = .95 + .1 * Math.abs(Math.sin(x * 12.9 + z * 78.2) * 43758.5 % 1); c.push(t.r * q, t.g * q, t.b * q);
      if (i && j) { const a = (j - 1) * (N + 1) + i - 1, b = a + N + 1; ix.push(a, b, a + 1, a + 1, b, b + 1); }
    }
    const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); geo.setAttribute('normal', new THREE.Float32BufferAttribute(n, 3)); geo.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); geo.setAttribute('uv', new THREE.Float32BufferAttribute(u, 2)); geo.setIndex(ix);
    const m = new THREE.Mesh(geo, MAT.sand); m.receiveShadow = true; m.matrixAutoUpdate = false; g.add(m);
  }
  // route et marquage
  const road = new THREE.PlaneGeometry(640, 7.6, 1, 1); road.rotateX(-Math.PI / 2); const uv = road.attributes.uv; for (let i = 0; i < 4; i++) uv.setXY(i, uv.getX(i) * 110, uv.getY(i) * 1.3); const rm = new THREE.Mesh(road, MAT.asph); rm.position.set(0, .03, 40); rm.receiveShadow = true; g.add(rm);
  const mk = new Kit(); for (let x = -316; x < 320; x += 8) if (Math.abs(x) > 6) mk.box(3, .012, .14, x, .042, 40, '#efe6d2'); g.add(mk.mesh(MAT.vc, { cast: false }));
  // Atlas enneigé au nord, erg au sud
  const v = [], c = [], ix = [], NN = 300, MM = 13, snow = new THREE.Color('#f4f2ef'), m1 = new THREE.Color('#86685f'), m2 = new THREE.Color('#c08f6c'), hs = (x, y) => { const q = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return q - Math.floor(q); }, ns = (x, y) => { const X = Math.floor(x), Y = Math.floor(y), f = x - X, e = y - Y, a = f * f * (3 - 2 * f), b = e * e * (3 - 2 * e); return mix(mix(hs(X, Y), hs(X + 1, Y), a), mix(hs(X, Y + 1), hs(X + 1, Y + 1), a), b); }, rg = (x, y) => { let r = 0, a = .56, q = 1; for (let o = 0; o < 5; o++) { const n = 1 - Math.abs(2 * ns(x, y) - 1); r += n * n * a * q; q = Math.min(1, n * 1.6); x = x * 2.03 + 3.1; y = y * 2.03 + 1.7; a *= .5; } return r; };
  for (let i = 0; i <= NN; i++) { const a = i / NN * Math.PI * 2, nf = ss(-.35, .5, -Math.cos(a)); for (let j = 0; j <= MM; j++) { const q = j / MM, r = 315 + q * 330, x = Math.sin(a) * r, z = Math.cos(a) * r, env = Math.sin(Math.min(1, q * 1.12) * Math.PI * .78), far = rg(x * .0078 + 40, z * .0078 + 40), h = mix(4 + 26 * env * ns(x * .012, z * .012), 24 * q + 150 * env * far * (.6 + .6 * ns(x * .004 + 9, z * .004)), nf) - 5 - (j ? 0 : 14); v.push(x, h, z); const sn = nf * ss(66, 92, h + 16 * hs(i, j)); t.copy(m2).lerp(m1, nf * ss(8, 70, h)).lerp(snow, sn); c.push(t.r, t.g, t.b); if (i && j) { const w = MM + 1, p = (i - 1) * w + j - 1, b = p + w; ix.push(p, p + 1, b, p + 1, b + 1, b); } } }
  const mg = new THREE.BufferGeometry(); mg.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); mg.setAttribute('color', new THREE.Float32BufferAttribute(c, 3)); mg.setIndex(ix); mg.computeVertexNormals(); const mm = new THREE.Mesh(mg, new THREE.MeshLambertMaterial({ vertexColors: true, side: THREE.DoubleSide })); mm.frustumCulled = false; g.add(mm); g.atlas = mm;
  scene.add(g); return g;
}
export function palmGeo(sd = 1, h = 6.5) {
  let s = sd * 911 + 7; const R = () => (s = s * 16807 % 2147483647) / 2147483647, k = new Kit(), lean = (R() - .5) * 1.2, seg = 7; let px = 0, pz = 0;
  for (let i = 0; i < seg; i++) { const y = (i + .5) / seg * h, x = lean * Math.pow(i / seg, 1.7); k.cyl(.15 + (1 - i / seg) * .05, .2 + (1 - i / seg) * .06, h / seg * 1.03, x, y, 0, i % 2 ? '#8b6a48' : '#7a5b3c', { seg: 7, rz: -lean * .08 }); px = x; }
  const n = 15; for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2 + R() * .3, el = i % 3 === 0 ? .75 : i % 3 === 1 ? .32 : -.1, L = 2.7 + R() * .7, v = [], ix = [], M = 7, col = ['#5f7d38', '#6f8f43', '#4d6b30'][i % 3]; for (let j = 0; j <= M; j++) { const q = j / M, r = L * q, y = h + .1 + Math.sin(el) * r - q * q * 1.7, w = .42 * Math.sin(Math.PI * Math.min(1, q * .92 + .08)) + .02, x = Math.cos(el) * r; for (const sd2 of [-1, 0, 1]) v.push(px + Math.cos(a) * x - Math.sin(a) * w * sd2, y - Math.abs(sd2) * .2 * w * 2, Math.sin(a) * x + Math.cos(a) * w * sd2); if (j) { const b = (j - 1) * 3; ix.push(b, b + 3, b + 1, b + 1, b + 3, b + 4, b + 1, b + 4, b + 2, b + 2, b + 4, b + 5); } } const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setIndex(ix); g.computeVertexNormals(); k.geo(g, 0, 0, 0, col, { shade: p => .75 + .35 * Math.min(1, Math.hypot(p.x - px, p.z) / 2.5) }); }
  for (let i = 0; i < 4; i++) { const a = i * 1.6; k.sph(.16, .3, .16, px + Math.cos(a) * .34, h - .45, Math.sin(a) * .34, '#b5651d', { seg: 6 }); } return k.build();
}
export function scatter(geo, mat, pts, o = {}) { const m = new THREE.InstancedMesh(geo, mat, pts.length), d = new THREE.Object3D(); pts.forEach((p, i) => { d.position.set(p[0], p[1] ?? H(p[0], p[2]), p[2]); d.rotation.y = p[3] || 0; d.scale.setScalar(p[4] || 1); d.updateMatrix(); m.setMatrixAt(i, d.matrix); }); m.castShadow = o.cast ?? true; m.receiveShadow = true; m.computeBoundingSphere(); m.matrixAutoUpdate = false; return m; }
