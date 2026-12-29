// Un fil de calcul : pour une tranche de sommets, lumière directe des lampes, ombre de contact et part de ciel visible.
import { parentPort, workerData as W } from 'node:worker_threads'; import { traceur } from './bvh.mjs';
const { a, b, P, N, lot, lampes, direct, amb, touche, R, sol, court } = W, tr = traceur(W.bvh), GA = 2.399963;
for (let i = a; i < b; i++) {
  const nx = N[i * 3], ny = N[i * 3 + 1], nz = N[i * 3 + 2], ox = P[i * 3] + nx * .015, oy = P[i * 3 + 1] + ny * .015, oz = P[i * 3 + 2] + nz * .015;
  // lampes
  const L = lampes[lot[i]]; if (L) for (const l of L) { const dx = l.x - ox, dy = l.y - oy, dz = l.z - oz, d2 = dx * dx + dy * dy + dz * dz; if (d2 > l.p2) continue; const d = Math.sqrt(d2), c = (dx * nx + dy * ny + dz * nz) / d; if (c <= -.15) continue; const f = Math.max(0, 1 - d2 / l.p2) ** 2 / (d2 + .35) * Math.max(0, (c + .15) / 1.15) * l.i; if (f < .002) continue; if (d > .4 && tr.lancer(ox, oy, oz, dx / d, dy / d, dz / d, d - .34, true)) continue; direct[i * 3] += f * l.c[0]; direct[i * 3 + 1] += f * l.c[1]; direct[i * 3 + 2] += f * l.c[2]; }
  // hémisphère
  const s = nz >= 0 ? 1 : -1, q = -1 / (s + nz), w = nx * ny * q, tx = 1 + s * nx * nx * q, ty = s * w, tz = -s * nx, bx = w, by = s + ny * ny * q, bz = -ny, r0 = (i * .7548776662) % 1 * 6.2832; let occ = 0, ciel = 0, pc = 0, dos = 0;
  for (let k = 0; k < R; k++) { const u = (k + .5) / R, r = Math.sqrt(u), t = r0 + k * GA, x = r * Math.cos(t), y = r * Math.sin(t), z = Math.sqrt(1 - u), dx = tx * x + bx * y + nx * z, dy = ty * x + by * y + ny * z, dz = tz * x + bz * y + nz * z; let tm = 45, bas = false; if (sol && dy < -.02) { const g = (.0 - oy) / dy; if (g > 0 && g < tm) { tm = g; bas = true; } } const wc = .45 + .55 * Math.max(0, dy); pc += wc; if (tr.lancer(ox, oy, oz, dx, dy, dz, tm, false)) { touche[i * R + k] = tr.tri; if (tr.dos) dos++; occ += Math.max(0, 1 - tr.t / court); } else { touche[i * R + k] = -1; ciel += wc * (bas ? .7 : 1); if (bas) occ += Math.max(0, 1 - tm / court) * .8; } }
  amb[i * 2] = dos > R * .45 ? -1 : 1 - occ / R; amb[i * 2 + 1] = ciel / pc;
}
parentPort.postMessage(1);
