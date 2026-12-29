// Sapins enneigés : tronc d'écorce et verticilles de vraies branches découpées. Trois niveaux de détail.
import * as THREE from '../../../vendor/three.module.min.js';
const mix = (a, b, t) => a + (b - a) * t, alea = s => () => (s = s * 16807 % 2147483647) / 2147483647;
export const ESPECES = [{ h: 8.2, r: 2.05, sd: 3 }, { h: 6.3, r: 1.9, sd: 11 }, { h: 9.6, r: 2.2, sd: 29 }];
// une branche : carte pliée en toit, courbée vers le bas ; q = numéro de la branche dans la planche
function branche(o, a, y, L, larg, chute, q, ombre, seg) {
  const u0 = (q % 2) * .5 + .012, u1 = u0 + .476, v0 = q < 2 ? .5 : 0, ca = Math.cos(a), sa = Math.sin(a), b = o.P.length / 3, pli = larg * .46, pente = .3;
  for (let i = 0; i <= seg; i++) { const t = i / seg, r = .04 + t * L, yy = y - pente * L * t - chute * L * t * t * .7 + (t > .75 ? (t - .75) * .5 * L : 0); for (const c of seg > 1 ? [-1, 0, 1] : [-1, 1]) { const w = c * larg * .5, px = ca * r - sa * w, pz = sa * r + ca * w; o.P.push(px, yy - Math.abs(c) * pli, pz); const nx = ca * .75 - sa * c * .45, nz = sa * .75 + ca * c * .45, l = Math.hypot(nx, .8, nz); o.N.push(nx / l, .8 / l, nz / l); o.U.push((c + 1) / 2 * (u1 - u0) + u0, v0 + .008 + t * .484); const om = mix(ombre, 1, Math.min(1, t * 1.25)); o.C.push(1, 1, t * .9 + .1, om); } }
  const w = seg > 1 ? 3 : 2; for (let i = 1; i <= seg; i++) for (let c = 1; c < w; c++) { const e = b + (i - 1) * w + c - 1, f = e + w; o.I.push(e, e + 1, f, e + 1, f + 1, f); }
}
// couleur = (1, 1, souplesse au vent, ombre du cœur)
export function sapin(e, lod) {
  const { h, r, sd } = ESPECES[e], R = alea(sd * 911 + 7), o = { P: [], N: [], C: [], U: [], I: [] }, tronc = lod < 2;
  const E = lod === 0 ? 16 : lod === 1 ? 10 : 7, B0 = lod === 0 ? 8 : lod === 1 ? 6 : 4;
  for (let k = 0; k < E; k++) { const f = k / (E - 1), y = h * (.17 + .74 * Math.pow(f, .92)), L = (r * Math.pow(1 - f, .82) + .22) * (lod === 0 ? 1 : lod === 1 ? 1.06 : 1.15), n = Math.max(4, Math.round(B0 * (1 - f * .35))), a0 = R() * 6.28; for (let i = 0; i < n; i++) { const a = a0 + (i + (R() - .5) * .5) / n * 6.2832, l = L * mix(.82, 1.12, R()), q = R() < .4 + f * .3 ? Math.floor(R() * 2) : R() < .75 ? 2 : 3; branche(o, a, y + (R() - .5) * h * .03, l, l * (lod === 0 ? .85 : lod === 1 ? 1.1 : 1.6), mix(.42, .16, f) * mix(.8, 1.2, R()), lod === 2 ? Math.floor(R() * 2) : q, .34 + f * .3, lod === 0 ? 3 : lod === 1 ? 2 : 1); } }
  // flèche : deux cartes croisées
  for (let i = 0; i < 2; i++) { const a = i * 1.571 + .4, ca = Math.cos(a), sa = Math.sin(a), b = o.P.length / 3, w = .34, y0 = h * .82, y1 = h * 1.02; for (const [c, y, v] of [[-1, y0, .508], [1, y0, .508], [-1, y1, .992], [1, y1, .992]]) { o.P.push(ca * c * w, y, sa * c * w); o.N.push(ca * c * .5, .8, sa * c * .5); o.U.push((c + 1) / 2 * .476 + .012, v); o.C.push(1, 1, .4, .95); } o.I.push(b, b + 1, b + 2, b + 1, b + 3, b + 2); }
  return { feuillage: o, tronc: tronc ? K => { K.m('ecorce').cyl(.045, r * .085 + .06, h * .94, 0, h * .45, 0, '#ffffff', { seg: lod ? 6 : 11 }); } : null };
}
