// Corps humain de base : applique les réglages (âge, corpulence, visage), pose les bras et les doigts, puis rend la tête, les mains et les silhouettes.
import fs from 'node:fs'; import path from 'node:path'; import zlib from 'node:zlib';
import * as THREE from '../../../vendor/three.module.min.js';
const V3 = THREE.Vector3, Q4 = THREE.Quaternion;
let S = null;
function source() {
  if (S) return S; const b = zlib.inflateSync(fs.readFileSync(path.join(import.meta.dirname, '../sources/corps.bin'))), n = b.readUInt32LE(0), t = JSON.parse(b.subarray(4, 4 + n)), o = 4 + n, buf = b.buffer.slice(b.byteOffset + o, b.byteOffset + b.length);
  S = { n: t.sommets, P: new Float32Array(buf, t.P, t.sommets * 3), SI: new Uint8Array(buf, t.SI, t.sommets * 4), SW: new Uint8Array(buf, t.SW, t.sommets * 4), os: t.os, num: {}, faces: {}, cibles: {} };
  t.os.forEach((q, i) => { S.num[q[0]] = i; }); for (const k in t.faces) S.faces[k] = new Uint16Array(buf, t.faces[k][0], t.faces[k][1]); for (const k in t.cibles) { const [i, d, c, e] = t.cibles[k]; S.cibles[k] = { I: new Uint16Array(buf, i, c), D: new Int16Array(buf, d, c * 3), e }; } return S;
}
// os détaillés -> douze os du jeu, plus les deux paupières
export const JEU = n => { const g = n.endsWith('.L'); if (/^orbicularis03/.test(n)) return g ? 12 : 13; if (/^(head|jaw|neck0[123]|special|eye|orbicularis04|oculi|oris|risorius|levator|temporalis|tongue)/.test(n)) return 3; if (/^(upperarm)/.test(n)) return g ? 4 : 6; if (/^(lowerarm|wrist|metacarpal|finger)/.test(n)) return g ? 5 : 7; if (/^upperleg/.test(n)) return g ? 8 : 10; if (/^(lowerleg|foot|toe)/.test(n)) return g ? 9 : 11; if (/^(root|pelvis|spine0[45])/.test(n)) return 1; return 2; };
const deux = (n, v) => /^[lr]-/.test(n) ? [[n, v]] : S.cibles[n] ? [[n, v]] : [['l-' + n, v], ['r-' + n, v]];

export class Corps {
  /** reglages : { nom de réglage : force } ; « eye-… », « ear-… » et « cheek-… » s'appliquent des deux côtés. */
  constructor(reglages) {
    source(); this.P = Float32Array.from(S.P); for (const k in reglages) for (const [n, v] of deux(k, reglages[k])) { const c = S.cibles[n]; if (!c) throw Error('réglage inconnu : ' + n); for (let i = 0; i < c.I.length; i++) { const p = c.I[i] * 3; for (let j = 0; j < 3; j++) this.P[p + j] += c.D[i * 3 + j] * c.e * v; } } this.repos = this.P; this.Q = {};
  }
  milieu(ids, P = this.P) { const v = new V3(); for (const i of ids) v.add(new V3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2])); return v.divideScalar(ids.length); }
  tete(o, P) { return this.milieu(S.os[S.num[o]][2], P); }
  bout(o, P) { return this.milieu(S.os[S.num[o]][3], P); }
  /** Oriente un os vers une direction (le reste du membre suit). */
  viser(o, a, b, dir, tour = 0) { const d = b.clone().sub(a).normalize(), t = new V3(...dir).normalize(); this.Q[o] = new Q4().setFromUnitVectors(d, t); if (tour) this.Q[o].premultiply(new Q4().setFromAxisAngle(t, tour)); }
  poser() {
    const R = this.repos, q = [], t = [], fait = i => { if (q[i]) return; const [n, p, h] = S.os[i]; if (p >= 0) fait(p); const c = this.milieu(h, R), P = p >= 0 ? q[p] : new Q4(), o = this.Q[n]; t[i] = { c, w: p >= 0 ? c.clone().sub(t[p].c).applyQuaternion(P).add(t[p].w) : c.clone() }; q[i] = o ? o.local ? o.local.clone().premultiply(P) : o.clone() : P.clone(); }; S.os.forEach((_, i) => fait(i));
    const O = new Float32Array(R.length), v = new V3(), s = new V3(); for (let i = 0; i < S.n; i++) { s.set(0, 0, 0); let k = 0; for (let j = 0; j < 4; j++) { const w = S.SW[i * 4 + j] / 255; if (!w) continue; const b = S.SI[i * 4 + j]; v.set(R[i * 3], R[i * 3 + 1], R[i * 3 + 2]).sub(t[b].c).applyQuaternion(q[b]).add(t[b].w); s.addScaledVector(v, w); k += w; } if (!k) s.set(R[i * 3], R[i * 3 + 1], R[i * 3 + 2]); else s.divideScalar(k); O[i * 3] = s.x; O[i * 3 + 1] = s.y; O[i * 3 + 2] = s.z; }
    this.T = t; this.R = q; this.P = O; return this;
  }
  /** Bras le long du corps, jambes droites, doigts légèrement repliés. */
  debout(repli = .32) {
    for (const [c, s] of [['L', 1], ['R', -1]]) {
      const R = this.repos, e = this.tete('upperarm01.' + c, R), k = this.tete('lowerarm01.' + c, R), w = this.tete('wrist.' + c, R), m = this.tete('finger3-1.' + c, R); this.viser('upperarm01.' + c, e, k, [s * .07, -1, 0]); this.viser('lowerarm01.' + c, k, w, [0, -1, .02], s * -.55); this.viser('wrist.' + c, w, m, [0, -1, .04], s * -.55);
      this.viser('upperleg01.' + c, this.tete('upperleg01.' + c, R), this.tete('lowerleg01.' + c, R), [s * .01, -1, 0]); this.viser('lowerleg01.' + c, this.tete('lowerleg01.' + c, R), this.tete('foot.' + c, R), [0, -1, 0]); this.Q['foot.' + c] = new Q4();
      const ax = this.tete('finger2-1.' + c, R).sub(this.tete('finger5-1.' + c, R)).normalize(); for (let d = 2; d <= 5; d++) for (let j = 1; j <= 3; j++) this.Q[`finger${d}-${j}.${c}`] = { local: new Q4().setFromAxisAngle(ax, -s * repli * [.7, 1.15, .9][j - 1] * (1 + (d - 2) * .12)) };
      const po = this.bout('finger1-3.' + c, R).sub(this.tete('finger1-1.' + c, R)).normalize().cross(ax).normalize(); for (let j = 1; j <= 3; j++) this.Q[`finger1-${j}.${c}`] = { local: new Q4().setFromAxisAngle(po, s * [.05, .12, .2][j - 1]) };
    } return this.poser();
  }
  /** Force d'un réglage sur chaque sommet (0 à 1) : sert à retrouver lèvres, joues, oreilles… */
  zone(...noms) { const z = new Float32Array(S.n); for (const [n] of noms.flatMap(x => deux(x, 1))) { const c = S.cibles[n]; let m = 0; const l = []; for (let i = 0; i < c.I.length; i++) { const d = Math.hypot(c.D[i * 3], c.D[i * 3 + 1], c.D[i * 3 + 2]); l.push(d); m = Math.max(m, d); } l.forEach((d, i) => { z[c.I[i]] = Math.max(z[c.I[i]], d / m); }); } return z; }
  poidsJeu(i) { const o = {}; for (let j = 0; j < 4; j++) { const w = S.SW[i * 4 + j]; if (w) { const b = JEU(S.os[S.SI[i * 4 + j]][0]); o[b] = (o[b] || 0) + w / 255; } } return o; }
  osDominant(i) { let m = 0, b = 0; for (let j = 0; j < 4; j++) if (S.SW[i * 4 + j] > m) { m = S.SW[i * 4 + j]; b = S.SI[i * 4 + j]; } return S.os[b][0]; }
  /** Morceau du corps : faces dont tous les sommets vérifient f(indice, x, y, z). Rend { P, F (quadrilatères), id }. */
  morceau(f, nom = 'corps') {
    const F = S.faces[nom], ok = new Int8Array(S.n).fill(-1), P = this.P, t = i => ok[i] < 0 ? (ok[i] = f(i, P[i * 3], P[i * 3 + 1], P[i * 3 + 2]) ? 1 : 0) : ok[i], id = new Map(), m = { P: [], F: [], id: [] };
    for (let i = 0; i < F.length; i += 4) { if (!(t(F[i]) && t(F[i + 1]) && t(F[i + 2]) && t(F[i + 3]))) continue; for (let k = 0; k < 4; k++) { const v = F[i + k]; let n = id.get(v); if (n === undefined) { n = m.P.length; id.set(v, n); m.P.push([P[v * 3], P[v * 3 + 1], P[v * 3 + 2]]); m.id.push(v); } m.F.push(n); } } m.W = m.id.map(i => this.poidsJeu(i)); return m;
  }
}
/** Subdivision de Catmull-Clark : arrondit le maillage et double sa finesse. */
export function subdiviser(m) {
  const n = m.P.length, nf = m.F.length / 4, P = m.P.map(p => [...p]), W = m.W.slice(), A = m.A && m.A.slice(), ar = new Map(), O = [], moy = (...l) => [0, 1, 2].map(k => l.reduce((s, p) => s + p[k], 0) / l.length), moyA = l => l[0].map((_, k) => l.reduce((s, p) => s + p[k], 0) / l.length), mel = l => { const o = {}; for (const w of l) for (const b in w) o[b] = (o[b] || 0) + w[b] / l.length; return o; };
  const fp = []; for (let f = 0; f < nf; f++) { const q = m.F.slice(f * 4, f * 4 + 4); fp.push(P.length); P.push(moy(...q.map(i => m.P[i]))); W.push(mel(q.map(i => m.W[i]))); A && A.push(moyA(q.map(i => m.A[i]))); }
  for (let f = 0; f < nf; f++) for (let k = 0; k < 4; k++) { const a = m.F[f * 4 + k], b = m.F[f * 4 + (k + 1) % 4], c = a < b ? a * 65536 + b : b * 65536 + a; let e = ar.get(c); if (!e) ar.set(c, e = { a, b, f: [] }); e.f.push(f); }
  const sF = Array.from({ length: n }, () => []), sE = Array.from({ length: n }, () => []), sB = Array.from({ length: n }, () => []); for (let f = 0; f < nf; f++) for (let k = 0; k < 4; k++) sF[m.F[f * 4 + k]].push(fp[f]);
  for (const e of ar.values()) { e.i = P.length; const mi = moy(m.P[e.a], m.P[e.b]); e.m = mi; P.push(e.f.length === 2 ? moy(m.P[e.a], m.P[e.b], P[fp[e.f[0]]], P[fp[e.f[1]]]) : mi); W.push(mel([m.W[e.a], m.W[e.b]])); A && A.push(moyA([m.A[e.a], m.A[e.b]])); for (const v of [e.a, e.b]) { sE[v].push(mi); if (e.f.length !== 2) sB[v].push(mi); } }
  for (let v = 0; v < n; v++) { const p = m.P[v]; if (sB[v].length) { if (sB[v].length === 2) P[v] = [0, 1, 2].map(k => p[k] * .75 + (sB[v][0][k] + sB[v][1][k]) * .125); continue; } const N = sF[v].length; if (!N) continue; const f = moy(...sF[v].map(i => P[i])), r = moy(...sE[v]); P[v] = [0, 1, 2].map(k => (f[k] + 2 * r[k] + (N - 3) * p[k]) / N); }
  for (let f = 0; f < nf; f++) for (let k = 0; k < 4; k++) { const a = m.F[f * 4 + k], b = m.F[f * 4 + (k + 1) % 4], z = m.F[f * 4 + (k + 3) % 4], e = (x, y) => ar.get(x < y ? x * 65536 + y : y * 65536 + x).i; O.push(a, e(a, b), fp[f], e(z, a)); } return { P, F: O, W, ...(A && { A }) };
}
export function normales(P, I) { const N = P.map(() => [0, 0, 0]); for (let i = 0; i < I.length; i += 3) { const [a, b, c] = [P[I[i]], P[I[i + 1]], P[I[i + 2]]], u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], v = [c[0] - a[0], c[1] - a[1], c[2] - a[2]], n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; for (let k = 0; k < 3; k++) for (let j = 0; j < 3; j++) N[I[i + k]][j] += n[j]; } return N.map(n => { const l = Math.hypot(...n) || 1; return n.map(x => x / l); }); }
export const triangles = F => { const I = []; for (let i = 0; i < F.length; i += 4) { I.push(F[i], F[i + 1], F[i + 2]); if (F[i + 3] !== F[i + 2]) I.push(F[i], F[i + 2], F[i + 3]); } return I; };

/** Silhouette du buste : rayon selon la hauteur et l'angle, sans les bras. T place le corps dans le jeu. */
export function silhouette(c, T, y0, y1, pas = .02, na = 48) {
  const F = S.faces.corps, seg = [], nl = Math.round((y1 - y0) / pas) + 1, bras = new Uint8Array(S.n), P = [], cz = []; for (let i = 0; i < 13380; i++) { const w = c.poidsJeu(i); bras[i] = (w[4] || 0) + (w[5] || 0) + (w[6] || 0) + (w[7] || 0) > .55 ? 1 : 0; P.push(T([c.P[i * 3], c.P[i * 3 + 1], c.P[i * 3 + 2]])); }
  for (let l = 0; l < nl; l++) { const y = y0 + l * pas, s = []; let za = 9, zb = -9; for (let i = 0; i < F.length; i += 4) { const q = [F[i], F[i + 1], F[i + 2], F[i + 3]]; if (q.some(v => bras[v])) continue; const x = []; for (let k = 0; k < 4; k++) { const a = P[q[k]], b = P[q[(k + 1) % 4]]; if ((a[1] < y) !== (b[1] < y)) { const t = (y - a[1]) / (b[1] - a[1]); x.push([a[0] + (b[0] - a[0]) * t, a[2] + (b[2] - a[2]) * t]); } } if (x.length >= 2) { s.push([x[0], x[1]]); for (const e of x) { za = Math.min(za, e[1]); zb = Math.max(zb, e[1]); } } } seg.push(s); cz.push((za + zb) / 2); }
  for (let t = 0; t < 3; t++) for (let l = 1; l < nl - 1; l++) cz[l] = (cz[l - 1] + cz[l] * 2 + cz[l + 1]) / 4; const R = new Float32Array(nl * na).fill(-1); for (let l = 0; l < nl; l++) for (let a = 0; a < na; a++) { const th = a / na * Math.PI * 2, dx = Math.sin(th), dz = Math.cos(th); let m = -1; for (const [p, q] of seg[l]) { const ux = q[0] - p[0], uz = q[1] - p[1], d = dx * uz - dz * ux; if (Math.abs(d) < 1e-9) continue; const px = p[0], pz = p[1] - cz[l], r = (px * uz - pz * ux) / d, u = (px * dz - pz * dx) / d; if (r > 0 && u >= -.001 && u <= 1.001) m = Math.max(m, r); } R[l * na + a] = m; }
  for (let t = 0; t < 40; t++) { const N = Float32Array.from(R); let vide = 0; for (let l = 0; l < nl; l++) for (let a = 0; a < na; a++) if (R[l * na + a] < 0) { let s = 0, n = 0; for (const [i, j] of [[0, 1], [0, -1], [1, 0], [-1, 0]]) { const q = l + i; if (q < 0 || q >= nl) continue; const v = R[q * na + (a + j + na) % na]; if (v >= 0) { s += v; n++; } } if (n) N[l * na + a] = s / n; else vide++; } R.set(N); if (!vide) break; }
  for (let t = 0; t < 3; t++) { const N = Float32Array.from(R); for (let l = 0; l < nl; l++) for (let a = 0; a < na; a++) { const g = (i, j) => R[Math.max(0, Math.min(nl - 1, l + i)) * na + (a + j + na) % na]; N[l * na + a] = (g(0, 0) * 4 + g(0, 1) * 2 + g(0, -1) * 2 + g(1, 0) + g(-1, 0)) / 10; } R.set(N); }
  const cy = y => Math.max(0, Math.min(nl - 1.001, (y - y0) / pas)); return { z(y) { const f = cy(y), l = Math.floor(f); return cz[l] + (cz[l + 1] - cz[l]) * (f - l); }, r(y, th) { const f = cy(y), l = Math.floor(f), u = f - l, g = ((th / (Math.PI * 2)) % 1 + 1) % 1 * na, a = Math.floor(g), w = g - a, a1 = (a + 1) % na, q = a % na, v = k => R[k * na + q] * (1 - w) + R[k * na + a1] * w; return v(l) * (1 - u) + v(l + 1) * u; } };
}
