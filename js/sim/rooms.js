// Chambres : confort, propreté, pannes, température, énergie, ensablement.
import { FURN, FLOORS, WALLS, CLEAN, WEATHER, TYPES, SEASONS } from '../data.js';
import { ROOMS, SAND, cleanSpot, SPOTS } from '../layout.js';
import { clamp, outTemp, rnd, sunAlt, hourOf, lerp } from './state.js';
export const Rooms = {
  dirt(id) { const d = this.S.rooms[id].d; let s = 0; for (const k in d) s += d[k]; return s / 8; },
  cleanScore(id) { return 1 - this.dirt(id); },
  comfort(id) {                              // 0..100 : mobilier, sols, murs, usure
    const r = this.S.rooms[id]; let c = 0, roles = {}; const seen = {};
    for (const f of r.furn) { const d = FURN[f.k]; seen[f.k] = (seen[f.k] || 0) + 1; c += d.c / Math.sqrt(seen[f.k]); if (d.role) roles[d.role] = 1; }
    c += FLOORS[r.floor].c + WALLS[r.wall].c; for (const k of ['bed', 'lamp', 'tv', 'desk', 'store']) if (!roles[k]) c -= k === 'bed' ? 40 : 5;
    return clamp(12 + c * .95 - r.wear * 12, 0, 100);
  },
  worth(id) { const base = { std: 262, suite: 640, tente: 440 }[ROOMS[id].type]; return Math.round(base * (.55 + this.comfort(id) / 62) * (.75 + this.S.rep * .1) * (1 + .06 * ['piscine', 'hammam', 'restaurant'].filter(k => this.S.built[k]).length)); },
  price(id) { return this.S.prices[ROOMS[id].type]; },
  free(id, d0, d1, skip) { const r = this.S.rooms[id]; if (!r.open) return false; return !this.S.res.some(b => b !== skip && b.room === id && b.st !== 'fini' && b.st !== 'annule' && b.d0 < d1 && b.d1 > d0); },
  status(id) { const r = this.S.rooms[id], d = Math.floor(this.S.t / 1440); if (!r.open) return 'ruine'; if (r.guest) return 'occupee'; if (!r.acOk || !r.plumb) return 'panne'; if (this.S.staff.some(s => s.job && s.job.room === id && s.role === 'menage' && s.st === 'work')) return 'nettoyage'; if (this.dirt(id) > .06) return 'sale'; if (this.S.res.some(b => b.room === id && b.st === 'prevu' && b.d0 === d)) return 'reservee'; return 'libre'; },
  cleanTask(id, k, by) {
    const r = this.S.rooms[id]; if (r.d[k] <= .02) return 'propre'; const m = this.need(CLEAN[k].use || {}); if (m) return m;
    this.use(CLEAN[k].use); r.d[k] = 0; if (by === 'adam') this.S.st.clean++; this.emit('room', id); if (this.dirt(id) < .02) this.emit('roomclean', id, by); return null;
  },
  dirty(id, amt) { const d = this.S.rooms[id].d; for (const k in d) d[k] = clamp(d[k] + amt * rnd(.6, 1.4)); this.emit('room', id); },
  fixCost(kind) { return { pieces: 1 }; },
  fix(id, kind) { const r = this.S.rooms[id]; if (!this.use({ pieces: 1 })) return false; if (kind === 'ac') r.acOk = 1; else r.plumb = 1; r.wear = Math.max(0, r.wear - .3); this.S.st.repairs++; this.emit('room', id); return true; },
  stepRooms(dt) {
    const S = this.S, out = outTemp(S), iso = S.built.isolation ? .45 : 1, h = dt / 60, P = S.power; let kw = 1.2;
    const genOn = P.cut && P.gen && P.tank > 0; const elec = !P.cut || genOn; if (genOn) P.tank = Math.max(0, P.tank - h * 1.8);
    if (P.cut) { P.cut = Math.max(0, P.cut - dt); if (!P.cut) this.note('Le courant est rétabli.', 'bolt'); }
    this.elec = elec;
    for (const id in S.rooms) {
      const r = S.rooms[id]; if (!r.open) continue;
      r.temp += (out - r.temp) * h * .28 * iso * (r.type === 'tente' ? 1.8 : 1);
      if (r.ac && r.acOk && elec) { const g = r.set - r.temp, s = clamp(g, -1, 1); if (Math.abs(g) > .25) { r.temp += s * h * 5.5; kw += Math.abs(s) * 1.4; r.wear += h * .0004; } }
      if (r.guest) { S.power.water += h * 9; kw += .25; if (Math.random() < h * .0016 * (1 + r.wear) * (iso < 1 ? .8 : 1)) this.breakRoom(id); } if (r.light) kw += .06;
    }
    if (S.built.restaurant) kw += .8; if (S.built.piscine) kw += 1, S.power.water += h * 14; if (S.built.hammam) kw += 1.4, S.power.water += h * 10;
    if (sunAlt(S.t) < .05) kw += .7; if (S.built.solaire) kw -= Math.max(0, sunAlt(S.t)) * 7.5 * (WEATHER[S.weather.k].fog > .5 ? 1 : .35);
    if (elec && !P.cut) P.kwh += Math.max(0, kw) * h; this.kw = kw;
  },
  breakRoom(id) { const r = this.S.rooms[id], ac = Math.random() < .55; if (ac ? !r.acOk : !r.plumb) return; if (ac) r.acOk = 0; else r.plumb = 0; this.note(`${this.label(id)} : ${ac ? 'climatisation en panne' : 'fuite dans la salle de bain'}.`, 'wrench'); this.emit('room', id); },
  label(id) { return (ROOMS[id].type === 'tente' ? 'Tente ' + id.slice(1) : (ROOMS[id].type === 'suite' ? 'Suite ' : 'Chambre ') + id); },
  tempScore(id) { const r = this.S.rooms[id], e = Math.abs(r.temp - 22.5); return clamp(1 - Math.max(0, e - 2.5) / 9); },
  // --- sable ---
  sandAvg() { const s = this.S.sand; let a = 0; for (let i = 0; i < s.length; i++) a += s[i]; return a / s.length; },
  sandAt(x, z) { const i = Math.floor((x - SAND.x0) / SAND.s), j = Math.floor((z - SAND.z0) / SAND.s); return i < 0 || j < 0 || i >= SAND.nx || j >= SAND.nz ? 0 : this.S.sand[j * SAND.nx + i]; },
  sweep(x, z, r, amt) {
    const S = this.S; let done = 0; for (let j = 0; j < SAND.nz; j++) for (let i = 0; i < SAND.nx; i++) { const cx = SAND.x0 + (i + .5) * SAND.s, cz = SAND.z0 + (j + .5) * SAND.s; if (Math.hypot(cx - x, cz - z) > r) continue; const k = j * SAND.nx + i, t = Math.min(S.sand[k], amt); if (t > 0) { S.sand[k] -= t; done += t; } }
    if (done > 0) { S.st.sand += done; this.sandDirty = 1; } return done;
  },
  stepSand(dt) {
    const S = this.S, v = WEATHER[S.weather.k].sand * dt / 60 * 2.2; if (!v) return; this.sandAcc = (this.sandAcc || 0) + v; if (Math.abs(this.sandAcc) < .004) return;
    for (let i = 0; i < S.sand.length; i++) { const n = .55 + .9 * Math.abs(Math.sin(i * 12.9898) * 43758.5453 % 1); S.sand[i] = clamp(S.sand[i] + this.sandAcc * n); } this.sandAcc = 0; this.sandDirty = 1;
  },
};
