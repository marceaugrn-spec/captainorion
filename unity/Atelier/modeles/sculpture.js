// Sculpture par volumes : on décrit une forme par sa distance (fondus, plis, coutures), puis on la transforme en maillage régulier et lisse.
import * as THREE from '../../../vendor/three.module.min.js';
import { COUCHES, MATIERES, MOYENNES } from './kit.js';
export const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }, mix = (a, b, t) => a + (b - a) * t, borne = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x));
export const smin = (a, b, k) => { const h = Math.max(k - Math.abs(a - b), 0) / k; return Math.min(a, b) - h * h * k * .25; }, smax = (a, b, k) => -smin(-a, -b, k);
export const cloche = (x, s) => Math.exp(-(x * x) / (s * s));
let graine = 1; export const semer = n => { graine = (n * 7919) % 2147483646 + 1; for (let i = 0; i < 4; i++) hasard(); }, hasard = () => (graine = graine * 16807 % 2147483647) / 2147483647, entre = (a, b) => a + (b - a) * hasard();
const h3 = (x, y, z) => { let n = Math.imul(x, 374761393) ^ Math.imul(y, 668265263) ^ Math.imul(z, 2147483629); n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967295; };
/** Bruit doux de -1 à 1. */
export function bruit(x, y, z) { const i = Math.floor(x), j = Math.floor(y), k = Math.floor(z), f = t => t * t * (3 - 2 * t), u = f(x - i), v = f(y - j), w = f(z - k); return 2 * mix(mix(mix(h3(i, j, k), h3(i + 1, j, k), u), mix(h3(i, j + 1, k), h3(i + 1, j + 1, k), u), v), mix(mix(h3(i, j, k + 1), h3(i + 1, j, k + 1), u), mix(h3(i, j + 1, k + 1), h3(i + 1, j + 1, k + 1), u), v), w) - 1; }
/** Finesse générale : pas des volumes et quantité de poils (version de près, version de loin). */
export const finesse = { pas: 1, poil: 1, loin: false };
// ---------- volumes ----------
export const boule = (x, y, z, c, r) => { const X = (x - c[0]) / r[0], Y = (y - c[1]) / r[1], Z = (z - c[2]) / r[2], k = Math.hypot(X, Y, Z), g = Math.hypot(X / r[0], Y / r[1], Z / r[2]); return g > 1e-6 ? k * (k - 1) / g : -Math.min(...r); };
export const gelule = (x, y, z, a, b, ra, rb) => { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], p = [x - a[0], y - a[1], z - a[2]], t = borne((p[0] * d[0] + p[1] * d[1] + p[2] * d[2]) / (d[0] ** 2 + d[1] ** 2 + d[2] ** 2)); return Math.hypot(p[0] - d[0] * t, p[1] - d[1] * t, p[2] - d[2] * t) - mix(ra, rb, t); };
/** Boîte arrondie orientée : base = [axe X, axe Y, axe Z] unitaires. */
export const boite = (x, y, z, c, h, r, B) => { let p = [x - c[0], y - c[1], z - c[2]]; if (B) p = B.map(b => p[0] * b[0] + p[1] * b[1] + p[2] * b[2]); const q = p.map((v, i) => Math.abs(v) - h[i] + r); return Math.hypot(...q.map(v => Math.max(v, 0))) + Math.min(Math.max(...q), 0) - r; };
export const repere = (rx, ry = 0, rz = 0) => { const m = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(rx, ry, rz, 'YXZ')).elements; return [[m[0], m[1], m[2]], [m[4], m[5], m[6]], [m[8], m[9], m[10]]]; };
/** Courbe échantillonnée : distance, avancement (0-1) et longueur, pour boudins, fourrures, écharpes. */
export function courbe(pts, ferme = false, n = 72) { const c = new THREE.CatmullRomCurve3(pts.map(p => new THREE.Vector3(...p)), ferme), P = c.getPoints(n).map(p => [p.x, p.y, p.z]); return { P, L: c.getLength(), c, d(x, y, z) { let m = 1e9, t = 0; for (let i = 0; i < n; i++) { const a = P[i], b = P[i + 1], dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2], u = borne(((x - a[0]) * dx + (y - a[1]) * dy + (z - a[2]) * dz) / (dx * dx + dy * dy + dz * dz)), q = (x - a[0] - dx * u) ** 2 + (y - a[1] - dy * u) ** 2 + (z - a[2] - dz * u) ** 2; if (q < m) { m = q; t = (i + u) / n; } } return [Math.sqrt(m), t]; } }; }
/** Plis de tissu semés sur une surface (u, v en mètres) : bosses allongées, fondues aux bouts. */
export class Plis {
  constructor(l) { this.l = l.map(p => ({ c: Math.cos(p.a), s: Math.sin(p.a), ...p })); }
  h(u, v, tour) { let h = 0; for (const p of this.l) { let du = u - p.u; if (tour) du -= Math.round(du / tour) * tour; const dv = v - p.v; if (Math.abs(du) > p.L * 2.2 || Math.abs(dv) > p.L * 2.2) continue; const x = du * p.c + dv * p.s, y = -du * p.s + dv * p.c + p.k * x * x, e = Math.abs(y) / p.w; if (e > 2.6) continue; const w = Math.exp(-((x / p.L) ** 2) * 1.6); h += p.h * w * (Math.exp(-y * y / (p.w * p.w)) - .45 * Math.exp(-((y - p.w * 1.5) ** 2) / (p.w * p.w)) - .45 * Math.exp(-((y + p.w * 1.5) ** 2) / (p.w * p.w))); } return h; }
}
// ---------- maillage ----------
/** Surface où f = 0, dans la boîte [min, max], au pas donné. */
export function mailler(f, mn, mx, pas) {
  pas *= finesse.pas;
  const N = [0, 1, 2].map(k => Math.ceil((mx[k] - mn[k]) / pas) + 2), [nx, ny, nz] = N, V = new Float32Array(nx * ny * nz).fill(1), at = (i, j, k) => i + nx * (j + ny * k), B = 4, rb = pas * B * .87 * 1.5 + pas;
  for (let k = 0; k < nz; k += B) for (let j = 0; j < ny; j += B) for (let i = 0; i < nx; i += B) {
    const c = f(mn[0] + (i + B / 2 - .5) * pas, mn[1] + (j + B / 2 - .5) * pas, mn[2] + (k + B / 2 - .5) * pas), loin = Math.abs(c) > rb * 1.6; for (let c2 = k; c2 < Math.min(nz, k + B); c2++) for (let b = j; b < Math.min(ny, j + B); b++) for (let a = i; a < Math.min(nx, i + B); a++) V[at(a, b, c2)] = loin ? c : f(mn[0] + a * pas, mn[1] + b * pas, mn[2] + c2 * pas);
  }
  const id = new Int32Array(nx * ny * nz).fill(-1), P = [], Nn = [], I = [], C8 = [[0, 0, 0], [1, 0, 0], [0, 1, 0], [1, 1, 0], [0, 0, 1], [1, 0, 1], [0, 1, 1], [1, 1, 1]], AR = [[0, 1], [2, 3], [4, 5], [6, 7], [0, 2], [1, 3], [4, 6], [5, 7], [0, 4], [1, 5], [2, 6], [3, 7]], e = pas * .35;
  const grad = p => { const g = [f(p[0] + e, p[1], p[2]) - f(p[0] - e, p[1], p[2]), f(p[0], p[1] + e, p[2]) - f(p[0], p[1] - e, p[2]), f(p[0], p[1], p[2] + e) - f(p[0], p[1], p[2] - e)]; return g.map(v => v / (2 * e)); };
  for (let k = 0; k < nz - 1; k++) for (let j = 0; j < ny - 1; j++) for (let i = 0; i < nx - 1; i++) {
    const v = C8.map(c => V[at(i + c[0], j + c[1], k + c[2])]); let s = 0; for (const x of v) if (x < 0) s++; if (!s || s === 8) continue; const p = [0, 0, 0]; let n = 0; for (const [a, b] of AR) if ((v[a] < 0) !== (v[b] < 0)) { const t = v[a] / (v[a] - v[b]); for (let q = 0; q < 3; q++) p[q] += C8[a][q] + (C8[b][q] - C8[a][q]) * t; n++; }
    const q = [mn[0] + (i + p[0] / n) * pas, mn[1] + (j + p[1] / n) * pas, mn[2] + (k + p[2] / n) * pas]; let g = grad(q); const g2 = g[0] ** 2 + g[1] ** 2 + g[2] ** 2; if (g2 > .02) { const d = borne(f(...q) / g2, -pas * .5, pas * .5); for (let c = 0; c < 3; c++) q[c] -= g[c] * d; g = grad(q); } const l = Math.hypot(...g) || 1; id[at(i, j, k)] = P.length; P.push(q); Nn.push(g.map(v => v / l));
  }
  const quad = (a, b, c, d, inv) => { if (a < 0 || b < 0 || c < 0 || d < 0) return; const q = inv ? [a, d, c, b] : [a, b, c, d], D = (x, y) => (P[x][0] - P[y][0]) ** 2 + (P[x][1] - P[y][1]) ** 2 + (P[x][2] - P[y][2]) ** 2; if (D(q[0], q[2]) < D(q[1], q[3])) I.push(q[0], q[1], q[2], q[0], q[2], q[3]); else I.push(q[0], q[1], q[3], q[1], q[2], q[3]); };
  for (let k = 1; k < nz - 1; k++) for (let j = 1; j < ny - 1; j++) for (let i = 1; i < nx - 1; i++) { const a = V[at(i, j, k)] < 0; if (a !== (V[at(i + 1, j, k)] < 0)) quad(id[at(i, j - 1, k - 1)], id[at(i, j, k - 1)], id[at(i, j, k)], id[at(i, j - 1, k)], !a); if (a !== (V[at(i, j + 1, k)] < 0)) quad(id[at(i - 1, j, k - 1)], id[at(i - 1, j, k)], id[at(i, j, k)], id[at(i, j, k - 1)], !a); if (a !== (V[at(i, j, k + 1)] < 0)) quad(id[at(i - 1, j - 1, k)], id[at(i, j - 1, k)], id[at(i, j, k)], id[at(i - 1, j, k)], !a); }
  return { P, N: Nn, I };
}
/** Pose un maillage dans une matière. o.couleur(p, n) -> THREE.Color ou nom ; o.os(p) -> [[os, poids]…] ; o.uv(p, n) facultatif. */
export function poser(K, matiere, m, o) {
  const k = K.brut(matiere), M = MATIERES[matiere], my = M[1] ? MOYENNES[COUCHES[M[2]]] || [1, 1, 1] : [1, 1, 1], ech = M[0] * (o.echelle || 1), cle = new Map(), t = new THREE.Color(), fixe = typeof o.couleur === 'string' ? new THREE.Color(o.couleur) : null;
  // projection par faces : sommets dédoublés aux changements d'axe, aucune texture étirée
  const som = (i, ax) => { const c = i * 4 + ax; let r = cle.get(c); if (r !== undefined) return r; r = k.P.length / 3; cle.set(c, r); const p = m.P[i], n = m.N[i], q = fixe || (m.C ? t.setRGB(...m.C[i]) : t.set(o.couleur(p, n, i))); k.P.push(...p); k.N.push(...n); k.C.push(q.r / my[0], q.g / my[1], q.b / my[2]); if (o.uv) k.U.push(...o.uv(p, n)); else k.U.push((ax === 0 ? p[2] : p[0]) * ech, (ax === 1 ? p[2] : p[1]) * ech); let w = m.W ? Object.entries(m.W[i]).map(([b, v]) => [+b, v]) : o.os(p, i); w = w.filter(x => x[1] > .01).sort((a, b) => b[1] - a[1]).slice(0, 4); const s = w.reduce((a, b) => a + b[1], 0) || 1; for (let j = 0; j < 4; j++) { k.SI.push(w[j] ? w[j][0] : 0); k.SW.push(w[j] ? w[j][1] / s : 0); } return r; };
  for (let i = 0; i < m.I.length; i += 3) { const T = [m.I[i], m.I[i + 1], m.I[i + 2]]; let ax = 3; if (!o.uv) { const n = [0, 1, 2].map(c => Math.abs(m.N[T[0]][c] + m.N[T[1]][c] + m.N[T[2]][c])); ax = n[1] > n[0] * 1.15 && n[1] > n[2] * 1.15 ? 1 : n[0] > n[2] ? 0 : 2; } for (const v of T) k.I.push(som(v, ax)); }
}
/** Mèches : touffes de trois faces qui prennent l'éclairage de la surface où elles poussent. l = [{p, n, d, L, r, a, b, w}] (a : couleur racine, b : pointe) */
export function meches(K, matiere, l, os) {
  const k = K.brut(matiere), M = MATIERES[matiere], my = M[1] ? MOYENNES[COUCHES[M[2]]] : [1, 1, 1]; for (const h of l) {
    const d = h.d, L = Math.hypot(...d), D = d.map(v => v / L), n = h.n; let s = [D[1] * n[2] - D[2] * n[1], D[2] * n[0] - D[0] * n[2], D[0] * n[1] - D[1] * n[0]]; const ls = Math.hypot(...s) || 1; s = s.map(v => v / ls); const o = k.P.length / 3, w = os ? os(h.p) : h.w, pl = h.c || 0;
    const pt = [[-1, -.35], [1, -.35], [0, .8]].map(([a, b]) => [0, 1, 2].map(c => h.p[c] + s[c] * a * h.r + n[c] * b * h.r)), mi = pt.map(q => q.map((v, c) => v + D[c] * h.L * .5 + n[c] * pl * h.L * .25)).map((q, i) => q.map((v, c) => v + ((pt[0][c] + pt[1][c] + pt[2][c]) / 3 - pt[i][c]) * .25)), bt = [0, 1, 2].map(c => h.p[c] + D[c] * h.L - n[c] * pl * h.L * .2);
    const add = (p, side, f) => { const N = [0, 1, 2].map(c => n[c] * .8 + side[c] * .45 + D[c] * .12), ln = Math.hypot(...N); k.P.push(...p); k.N.push(...N.map(v => v / ln)); k.C.push(...[0, 1, 2].map(c => mix(h.a[c], h.b[c], f) / my[c])); k.U.push(f * .1, h.p[1] * 5); for (let j = 0; j < 4; j++) { k.SI.push(w[j] ? w[j][0] : 0); k.SW.push(w[j] ? w[j][1] : 0); } }; const cot = [s.map(v => -v), s, n];
    if (h.fin) { pt.forEach((p, i) => add(p, cot[i], 0)); add(bt, n, 1); k.I.push(o, o + 1, o + 3, o + 1, o + 2, o + 3, o + 2, o, o + 3); continue; }
    pt.forEach((p, i) => add(p, cot[i], 0)); mi.forEach((p, i) => add(p, cot[i], .5)); add(bt, n, 1); for (let i = 0; i < 3; i++) { const j = (i + 1) % 3; k.I.push(o + i, o + j, o + 3 + j, o + i, o + 3 + j, o + 3 + i, o + 3 + i, o + 3 + j, o + 6); }
  }
}
/** Tire des points au hasard sur un maillage, selon une densité (points par mètre carré) : rend [{p, n, i}]. */
export function semis(m, densite) { const r = []; let reste = 0; for (let i = 0; i < m.I.length; i += 3) { const [a, b, c] = [m.I[i], m.I[i + 1], m.I[i + 2]], A = m.P[a], B = m.P[b], C = m.P[c], u = [B[0] - A[0], B[1] - A[1], B[2] - A[2]], v = [C[0] - A[0], C[1] - A[1], C[2] - A[2]], s = Math.hypot(u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]) / 2, g = [0, 1, 2].map(k => (A[k] + B[k] + C[k]) / 3), q = densite(g, a) * s; reste += q; while (reste >= 1) { reste--; let x = hasard(), y = hasard(); if (x + y > 1) { x = 1 - x; y = 1 - y; } const z = 1 - x - y, n = [0, 1, 2].map(k => m.N[a][k] * z + m.N[b][k] * x + m.N[c][k] * y), l = Math.hypot(...n) || 1; r.push({ p: [0, 1, 2].map(k => A[k] * z + B[k] * x + C[k] * y), n: n.map(e => e / l), i: a }); } } return r; }

/** Allège un personnage pour la vue de loin : les sommets d'une même petite case, tournés du même côté, n'en font plus qu'un. garde(p) : zones laissées intactes. */
export function reduire(K, pas, garde) {
  for (const [mat, k] of Object.entries(K.k)) {
    const n = k.P.length / 3, cle = new Map(), de = new Int32Array(n), R = { P: [], N: [], C: [], U: [], SI: [], SW: [], I: [], q: [] };
    for (let i = 0; i < n; i++) { const p = k.P.slice(i * 3, i * 3 + 3), v = k.N.slice(i * 3, i * 3 + 3), a = v.map(Math.abs), ax = a[0] > a[1] && a[0] > a[2] ? 0 : a[1] > a[2] ? 1 : 2, c = garde && garde(p, mat) ? i : p.map(x => Math.floor(x / (pas.call ? pas(p, mat) : pas))).join() + ',' + ax + (v[ax] > 0 ? '+' : '-') + ',' + k.SI[i * 4] + ',' + [0, 1, 2].map(j => Math.round(Math.sqrt(k.C[i * 3 + j]) * 7)).join(); let r = cle.get(c); if (r === undefined) { r = R.q.length; cle.set(c, r); R.q.push(0); R.P.push(0, 0, 0); R.N.push(0, 0, 0); R.C.push(0, 0, 0); R.U.push(k.U[i * 2], k.U[i * 2 + 1]); for (let j = 0; j < 4; j++) { R.SI.push(k.SI[i * 4 + j]); R.SW.push(k.SW[i * 4 + j]); } } R.q[r]++; for (let j = 0; j < 3; j++) { R.P[r * 3 + j] += p[j]; R.N[r * 3 + j] += v[j]; R.C[r * 3 + j] += k.C[i * 3 + j]; } de[i] = r; }
    for (let r = 0; r < R.q.length; r++) { const l = Math.hypot(R.N[r * 3], R.N[r * 3 + 1], R.N[r * 3 + 2]) || 1; for (let j = 0; j < 3; j++) { R.P[r * 3 + j] /= R.q[r]; R.C[r * 3 + j] /= R.q[r]; R.N[r * 3 + j] /= l; } }
    const vu = new Set(); for (let i = 0; i < k.I.length; i += 3) { const a = de[k.I[i]], b = de[k.I[i + 1]], c = de[k.I[i + 2]]; if (a === b || b === c || a === c) continue; const t = [a, b, c].sort((x, y) => x - y).join(); if (vu.has(t)) continue; vu.add(t); R.I.push(a, b, c); } delete R.q; for (const c of Object.keys(R)) k[c] = R[c];
  } return K;
}
