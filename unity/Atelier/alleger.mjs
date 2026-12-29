// Allège les modèles : retire les points qui ne se voient pas, en gardant la forme, la lumière précalculée, les couleurs et les bords de matière.
// L'iPhone ferme une page web trop lourde : chaque mégaoctet compte. Simplification : meshoptimizer (MIT, outils/meshopt_simplifier.mjs).
import { MeshoptSimplifier as MS } from './outils/meshopt_simplifier.mjs'; await MS.ready;
const CHAMPS = { P: 3, N: 3, C: 3, U: 2, D: 3, O: 1, Ci: 1, L: 3, SI: 4, SW: 4 };

/** Réunit les points identiques (à l'arrondi du fichier près). */
function souder(m) {
  const n = m.P.length / 3, id = new Int32Array(n), vus = new Map(), champs = Object.keys(CHAMPS).filter(k => m[k] && m[k].length), pas = { P: 5000, N: 60, C: 60, U: 1000, D: 255, O: 120, Ci: 120, L: 120, SI: 1, SW: 60 }; let c = 0; const garde = [];
  for (let i = 0; i < n; i++) { let s = ''; for (const k of champs) for (let j = 0; j < CHAMPS[k]; j++) s += String.fromCharCode(Math.round(m[k][i * CHAMPS[k] + j] * pas[k]) & 65535) + (k === 'P' || k === 'U' ? String.fromCharCode(Math.round(m[k][i * CHAMPS[k] + j] * pas[k]) >> 16 & 65535) : ''); let r = vus.get(s); if (r === undefined) { r = c++; vus.set(s, r); garde.push(i); } id[i] = r; }
  if (c < n) { for (const k of [...champs, ...(m.A && m.A.length ? ['A'] : [])]) { const w = CHAMPS[k] || 3, v = m[k], r = new Array(c * w); garde.forEach((i, q) => { for (let j = 0; j < w; j++) r[q * w + j] = v[i * w + j]; }); m[k] = r; } for (const g in m.I) { const I = m.I[g], o = []; for (let i = 0; i < I.length; i += 3) { const a = id[I[i]], b = id[I[i + 1]], d = id[I[i + 2]]; if (a !== b && b !== d && a !== d) o.push(a, b, d); } m.I[g] = o; } } return m;
}
/** o.erreur : écart toléré en mètres (nombre, ou fonction de la pièce) ; o.fin(pièce, couche) : écart propre à une matière, comme la peau ; o.poids : importance de chaque renseignement ; o.garde : points à ne pas toucher. */
export function alleger(L, o, dire) {
  let avant = 0, apres = 0; for (const m of L) {
    avant += m.P.length / 3; const e = typeof o.erreur === 'function' ? o.erreur(m) : o.erreur; if (!e || m.brut) { apres += m.P.length / 3; continue; } souder(m);
    const n = m.P.length / 3, p = { N: .16, C: .3, U: .25, O: .22, Ci: .22, L: .3, ...o.poids }, W = [], src = []; for (const k of ['N', 'C', 'U', 'O', 'Ci', 'L']) if (m[k] && m[k].length && p[k]) for (let j = 0; j < CHAMPS[k]; j++) { W.push(p[k]); src.push([m[k], CHAMPS[k], j, k === 'L' || k === 'C']); }
    const A = new Float32Array(n * W.length), P = Float32Array.from(m.P); for (let i = 0; i < n; i++) for (let a = 0; a < W.length; a++) { const [v, w, j, rac] = src[a], x = v[i * w + j]; A[i * W.length + a] = rac ? Math.sqrt(Math.max(0, x)) : x; }
    let lock = null; if (o.garde) { lock = new Uint8Array(n); for (let i = 0; i < n; i++) lock[i] = o.garde(m, i) ? 1 : 0; }
    const reduit = (l, e) => { const I = Uint32Array.from(l); if (I.length < 60 || !e) return l; return Array.from(MS.simplifyWithAttributes(I, P, 3, A, W.length, W, lock, 3 * Math.floor(I.length / 30), e, ['ErrorAbsolute', 'Sparse', ...(m.SI ? ['RegularizeLight'] : [])])[0]); };
    for (const g in m.I) { if (!o.fin) { m.I[g] = reduit(m.I[g], e); continue; } const par = new Map(), I = m.I[g]; for (let i = 0; i < I.length; i += 3) { const c = Math.round(m.D[I[i] * 3] * 255); let l = par.get(c); if (!l) par.set(c, l = []); l.push(I[i], I[i + 1], I[i + 2]); } m.I[g] = [...par].flatMap(([c, l]) => reduit(l, o.fin(m, c) ?? e)); }
    apres += ranger(m);
  } if (dire) dire(`allégé : ${Math.round(avant / 1000)} k sommets -> ${Math.round(apres / 1000)} k`); return L;
}
/** Retire les points devenus inutiles, dans l'ordre où les triangles s'en servent. */
function ranger(m) {
  const n = m.P.length / 3, id = new Int32Array(n).fill(-1); let c = 0; const ordre = []; for (const g in m.I) for (const i of m.I[g]) if (id[i] < 0) { id[i] = c++; ordre.push(i); } for (const k of [...Object.keys(CHAMPS), 'A']) if (m[k] && m[k].length) { const w = CHAMPS[k] || 3, v = m[k], r = new Array(c * w); for (let q = 0; q < c; q++) for (let j = 0; j < w; j++) r[q * w + j] = v[ordre[q] * w + j]; m[k] = r; } for (const g in m.I) m.I[g] = m.I[g].map(i => id[i]); return c;
}
