// Navigation : grille + A* + lissage par ligne de vue (équivalent NavMesh).
const X0 = -60, Z0 = -46, C = .5, NX = 240, NZ = 184, N = NX * NZ, PAD = .26;
export class Nav {
  constructor() { this.b = new Uint8Array(N); this.g = new Float32Array(N); this.from = new Int32Array(N); this.mark = new Uint32Array(N); this.run = 0; this.hf = new Float32Array(N * 4); this.hc = new Int32Array(N * 4); }
  build(cols) {
    this.b.fill(0);
    for (const c of cols) {
      if (c.door) continue;                               // les PNJ ouvrent les portes
      const i0 = Math.max(0, Math.ceil((c.x0 - PAD - X0) / C - .5)), i1 = Math.min(NX - 1, Math.floor((c.x1 + PAD - X0) / C - .5));
      const j0 = Math.max(0, Math.ceil((c.z0 - PAD - Z0) / C - .5)), j1 = Math.min(NZ - 1, Math.floor((c.z1 + PAD - Z0) / C - .5));
      for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) this.b[j * NX + i] = 1;
    }
    // seules les cases reliées à l'entrée restent libres : aucun PNJ ne vise une poche fermée
    const seen = new Uint8Array(N), q = [this.near(0, 34)]; seen[q[0]] = 1;
    while (q.length) { const c = q.pop(), i = c % NX, j = c / NX | 0; for (const [ni, nj] of [[i + 1, j], [i - 1, j], [i, j + 1], [i, j - 1]]) { if (ni < 0 || nj < 0 || ni >= NX || nj >= NZ) continue; const n = nj * NX + ni; if (!seen[n] && !this.b[n]) { seen[n] = 1; q.push(n); } } }
    for (let c = 0; c < N; c++) if (!seen[c]) this.b[c] = 1;
  }
  cell(x, z) { const i = Math.floor((x - X0) / C), j = Math.floor((z - Z0) / C); return i < 0 || j < 0 || i >= NX || j >= NZ ? -1 : j * NX + i; }
  pos(c) { return { x: X0 + (c % NX + .5) * C, z: Z0 + ((c / NX | 0) + .5) * C }; }
  free(x, z) { const c = this.cell(x, z); return c >= 0 && !this.b[c]; }
  near(x, z, max = 8) {                                   // cellule libre la plus proche
    const c = this.cell(x, z); if (c >= 0 && !this.b[c]) return c;
    let best = -1, bd = 1e9; const ci = Math.floor((x - X0) / C), cj = Math.floor((z - Z0) / C);
    for (let r = 1; r <= max; r++) {
      for (let j = cj - r; j <= cj + r; j++) for (let i = ci - r; i <= ci + r; i++) {
        if (Math.max(Math.abs(i - ci), Math.abs(j - cj)) !== r || i < 0 || j < 0 || i >= NX || j >= NZ) continue;
        const k = j * NX + i; if (this.b[k]) continue; const p = this.pos(k), d = (p.x - x) ** 2 + (p.z - z) ** 2; if (d < bd) { bd = d; best = k; }
      }
      if (best >= 0) return best;
    }
    return -1;
  }
  los(ax, az, bx, bz) {
    const d = Math.hypot(bx - ax, bz - az), n = Math.ceil(d / (C * .45));
    for (let i = 0; i <= n; i++) { const t = n ? i / n : 0; if (!this.free(ax + (bx - ax) * t, az + (bz - az) * t)) return false; }
    return true;
  }
  path(ax, az, bx, bz) {
    const s = this.near(ax, az), e = this.near(bx, bz); if (s < 0 || e < 0) return null;
    const end = this.free(bx, bz) ? { x: bx, z: bz } : this.pos(e);
    if (this.los(ax, az, end.x, end.z)) return [end];
    const run = ++this.run, { g, from, mark, b, hf, hc } = this; let n0 = 0; const ei = e % NX, ej = e / NX | 0, est = c => { const dx = Math.abs(c % NX - ei), dy = Math.abs((c / NX | 0) - ej); return (Math.max(dx, dy) + .414 * Math.min(dx, dy)) * 1.35; };   // heuristique pondérée : bien moins de cases visitées
    const push = (c, f) => { let i = n0++; while (i) { const p = i - 1 >> 1; if (hf[p] <= f) break; hf[i] = hf[p]; hc[i] = hc[p]; i = p; } hf[i] = f; hc[i] = c; };
    const pop = () => { const t = hc[0], f = hf[--n0], c = hc[n0]; let i = 0; for (; ;) { let a = 2 * i + 1; if (a >= n0) break; if (a + 1 < n0 && hf[a + 1] < hf[a]) a++; if (hf[a] >= f) break; hf[i] = hf[a]; hc[i] = hc[a]; i = a; } hf[i] = f; hc[i] = c; return t; };
    g[s] = 0; mark[s] = run; from[s] = -1; push(s, est(s)); let ok = false, it = 0;
    while (n0 && it++ < 40000) {
      const c = pop(); if (c === e) { ok = true; break; }
      const i = c % NX, j = c / NX | 0;
      for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) {
        if (!di && !dj) continue; const ni = i + di, nj = j + dj; if (ni < 0 || nj < 0 || ni >= NX || nj >= NZ) continue;
        const n = nj * NX + ni; if (b[n]) continue; if (di && dj && (b[j * NX + ni] || b[nj * NX + i])) continue;
        const ng = g[c] + (di && dj ? 1.414 : 1); if (mark[n] === run && ng >= g[n]) continue;
        mark[n] = run; g[n] = ng; from[n] = c; push(n, ng + est(n));
      }
    }
    if (!ok) return null;
    const raw = []; for (let c = e; c >= 0; c = from[c]) raw.push(this.pos(c)); raw.reverse(); raw[raw.length - 1] = end;
    const out = []; let cur = { x: ax, z: az }, i = 0;
    if (!this.free(ax, az)) { cur = raw[0]; out.push(cur); }
    while (i < raw.length - 1) { let j = raw.length - 1; while (j > i + 1 && !this.los(cur.x, cur.z, raw[j].x, raw[j].z)) j = j - i > 12 ? i + ((j - i) * .7 | 0) : j - 1; cur = raw[j]; out.push(cur); i = j; }
    return out;
  }
}
