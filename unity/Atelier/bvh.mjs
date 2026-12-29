// Arbre de volumes englobants : rayons contre tout le décor, partagé entre les fils de calcul.
const F = n => new Float32Array(new SharedArrayBuffer(n * 4)), I32 = n => new Int32Array(new SharedArrayBuffer(n * 4));
export function construire(P, I) {                 // P : sommets, I : triangles
  const n = I.length / 3, C = new Float32Array(n * 3), B = new Float32Array(n * 6), ord = I32(n);
  for (let t = 0; t < n; t++) { ord[t] = t; for (let k = 0; k < 3; k++) { const a = P[I[t * 3] * 3 + k], b = P[I[t * 3 + 1] * 3 + k], c = P[I[t * 3 + 2] * 3 + k], lo = Math.min(a, b, c), hi = Math.max(a, b, c); B[t * 6 + k] = lo; B[t * 6 + 3 + k] = hi; C[t * 3 + k] = (lo + hi) / 2; } }
  const nb = F(n * 2 * 6 + 12), nd = I32(n * 2 * 2 + 4); let cpt = 1; const pile = [[0, 0, n]], K = 12, cn = new Int32Array(K), bb = new Float32Array(K * 6), dr = new Float32Array(K);
  const aire = b => { const x = b[3] - b[0], y = b[4] - b[1], z = b[5] - b[2]; return x < 0 ? 0 : x * y + y * z + z * x; };
  while (pile.length) {
    const [id, d, f] = pile.pop(), b = [1e9, 1e9, 1e9, -1e9, -1e9, -1e9], c = [1e9, 1e9, 1e9, -1e9, -1e9, -1e9]; for (let i = d; i < f; i++) { const t = ord[i]; for (let k = 0; k < 3; k++) { if (B[t * 6 + k] < b[k]) b[k] = B[t * 6 + k]; if (B[t * 6 + 3 + k] > b[3 + k]) b[3 + k] = B[t * 6 + 3 + k]; const q = C[t * 3 + k]; if (q < c[k]) c[k] = q; if (q > c[3 + k]) c[3 + k] = q; } } nb.set(b, id * 6);
    const m = f - d; let ax = 0; for (let k = 1; k < 3; k++) if (c[3 + k] - c[k] > c[3 + ax] - c[ax]) ax = k; const et = c[3 + ax] - c[ax]; if (m <= 4 || et < 1e-6) { nd[id * 2] = d; nd[id * 2 + 1] = m; continue; }
    cn.fill(0); for (let i = 0; i < K; i++) { for (let k = 0; k < 3; k++) { bb[i * 6 + k] = 1e9; bb[i * 6 + 3 + k] = -1e9; } } const s = K / et * .9999; for (let i = d; i < f; i++) { const t = ord[i], q = Math.floor((C[t * 3 + ax] - c[ax]) * s); cn[q]++; for (let k = 0; k < 3; k++) { if (B[t * 6 + k] < bb[q * 6 + k]) bb[q * 6 + k] = B[t * 6 + k]; if (B[t * 6 + 3 + k] > bb[q * 6 + 3 + k]) bb[q * 6 + 3 + k] = B[t * 6 + 3 + k]; } }
    const acc = [1e9, 1e9, 1e9, -1e9, -1e9, -1e9], aj = q => { for (let k = 0; k < 3; k++) { acc[k] = Math.min(acc[k], bb[q * 6 + k]); acc[3 + k] = Math.max(acc[3 + k], bb[q * 6 + 3 + k]); } }; let tot = 0; for (let q = K - 1; q > 0; q--) { aj(q); tot += cn[q]; dr[q] = aire(acc) * tot; } acc.fill(1e9, 0, 3); acc.fill(-1e9, 3); tot = 0; let best = 1e30, cut = -1; for (let q = 0; q < K - 1; q++) { aj(q); tot += cn[q]; const e = aire(acc) * tot + dr[q + 1]; if (tot && tot < m && e < best) { best = e; cut = q; } }
    let i = d, j = f - 1; while (i <= j) { if (Math.floor((C[ord[i] * 3 + ax] - c[ax]) * s) <= cut) i++; else { const t = ord[i]; ord[i] = ord[j]; ord[j--] = t; } } if (i === d || i === f) i = (d + f) >> 1; const g = cpt; cpt += 2; nd[id * 2] = -g; nd[id * 2 + 1] = 0; pile.push([g, d, i], [g + 1, i, f]);
  }
  const T = F(n * 9); for (let q = 0; q < n; q++) { const t = ord[q]; for (let v = 0; v < 3; v++) for (let k = 0; k < 3; k++) T[q * 9 + v * 3 + k] = P[I[t * 3 + v] * 3 + k]; }
  return { nb: nb, nd: nd, T, ord };
}
export function traceur({ nb, nd, T, ord }) {
  const pile = new Int32Array(96), r = { t: 0, tri: -1, dos: false };
  // rayon (o, d) jusqu'à tm ; premier = s'arrêter au premier obstacle
  r.lancer = (ox, oy, oz, dx, dy, dz, tm, premier) => {
    const ix = 1 / (dx || 1e-12), iy = 1 / (dy || 1e-12), iz = 1 / (dz || 1e-12); let sp = 0, best = tm; r.tri = -1; pile[sp++] = 0;
    while (sp) {
      const id = pile[--sp], b = id * 6; let a = (nb[b] - ox) * ix, c = (nb[b + 3] - ox) * ix, lo = a < c ? a : c, hi = a < c ? c : a; a = (nb[b + 1] - oy) * iy; c = (nb[b + 4] - oy) * iy; if (a < c) { if (a > lo) lo = a; if (c < hi) hi = c; } else { if (c > lo) lo = c; if (a < hi) hi = a; } a = (nb[b + 2] - oz) * iz; c = (nb[b + 5] - oz) * iz; if (a < c) { if (a > lo) lo = a; if (c < hi) hi = c; } else { if (c > lo) lo = c; if (a < hi) hi = a; } if (hi < 0 || lo > hi || lo > best) continue;
      const g = nd[id * 2], m = nd[id * 2 + 1]; if (!m) { const l = -g, e = l * 6, f = e + 6; const s = dx * (nb[e] + nb[e + 3] - nb[f] - nb[f + 3]) + dy * (nb[e + 1] + nb[e + 4] - nb[f + 1] - nb[f + 4]) + dz * (nb[e + 2] + nb[e + 5] - nb[f + 2] - nb[f + 5]); if (s > 0) { pile[sp++] = l; pile[sp++] = l + 1; } else { pile[sp++] = l + 1; pile[sp++] = l; } continue; }
      for (let q = g; q < g + m; q++) { const p = q * 9, ax = T[p], ay = T[p + 1], az = T[p + 2], e1x = T[p + 3] - ax, e1y = T[p + 4] - ay, e1z = T[p + 5] - az, e2x = T[p + 6] - ax, e2y = T[p + 7] - ay, e2z = T[p + 8] - az, hx = dy * e2z - dz * e2y, hy = dz * e2x - dx * e2z, hz = dx * e2y - dy * e2x, det = e1x * hx + e1y * hy + e1z * hz; if (det > -1e-10 && det < 1e-10) continue; const f = 1 / det, sx = ox - ax, sy = oy - ay, sz = oz - az, u = f * (sx * hx + sy * hy + sz * hz); if (u < 0 || u > 1) continue; const qx = sy * e1z - sz * e1y, qy = sz * e1x - sx * e1z, qz = sx * e1y - sy * e1x, v = f * (dx * qx + dy * qy + dz * qz); if (v < 0 || u + v > 1) continue; const t = f * (e2x * qx + e2y * qy + e2z * qz); if (t > 1e-4 && t < best) { best = t; r.tri = ord[q]; r.dos = det < 0; if (premier) { r.t = t; return true; } } }
    } r.t = best; return r.tri >= 0;
  }; return r;
}
