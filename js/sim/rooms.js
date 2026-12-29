// Chambres : confort, propreté, pannes, chauffage, énergie, neige accumulée.
import { FURN, FLOORS, WALLS, CLEAN, WEATHER, TYPES, SEASONS } from '../data.js';
import { ROOMS, SNOW, cleanSpot, SPOTS } from '../layout.js';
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
  worth(id) { const base = { std: 262, suite: 640, chalet: 440 }[ROOMS[id].type]; return Math.round(base * (.55 + this.comfort(id) / 62) * (.75 + this.S.rep * .1) * (1 + .06 * ['nordique', 'sauna', 'restaurant'].filter(k => this.S.built[k]).length)); },
  price(id) { return this.S.prices[ROOMS[id].type]; },
  free(id, d0, d1, skip) { const r = this.S.rooms[id]; if (!r.open) return false; return !this.S.res.some(b => b !== skip && b.room === id && b.st !== 'fini' && b.st !== 'annule' && b.d0 < d1 && b.d1 > d0); },
  status(id) { const r = this.S.rooms[id], d = Math.floor(this.S.t / 1440); if (!r.open) return 'ruine'; if (r.guest) return 'occupee'; if (!r.radOk || !r.plumb) return 'panne'; if (this.S.staff.some(s => s.job && s.job.room === id && s.role === 'menage' && s.st === 'work')) return 'nettoyage'; if (this.dirt(id) > .06) return 'sale'; if (this.S.res.some(b => b.room === id && b.st === 'prevu' && b.d0 === d)) return 'reservee'; return 'libre'; },
  cleanTask(id, k, by) {
    const r = this.S.rooms[id]; if (r.d[k] <= .02) return 'propre'; const m = this.need(CLEAN[k].use || {}); if (m) return m;
    this.use(CLEAN[k].use); r.d[k] = 0; if (by === 'adam') this.S.st.clean++; this.emit('room', id); if (this.dirt(id) < .02) this.emit('roomclean', id, by); return null;
  },
  dirty(id, amt) { const d = this.S.rooms[id].d; for (const k in d) d[k] = clamp(d[k] + amt * rnd(.6, 1.4)); this.emit('room', id); },
  fixCost(kind) { return { pieces: 1 }; },
  fix(id, kind) { const r = this.S.rooms[id]; if (!this.use({ pieces: 1 })) return false; if (kind === 'rad') r.radOk = 1; else { r.plumb = 1; r.temp = Math.max(r.temp, 6); } r.wear = Math.max(0, r.wear - .3); this.S.st.repairs++; this.emit('room', id); return true; },
  stepRooms(dt) {
    const S = this.S, out = outTemp(S), iso = S.built.isolation ? .45 : 1, h = dt / 60, P = S.power; let kw = 1.2;
    const genOn = P.cut && P.gen && P.tank > 0; const elec = !P.cut || genOn, wood = S.stock.bois > 0; let heat = 0; if (genOn) P.tank = Math.max(0, P.tank - h * 1.8);
    if (P.cut) { P.cut = Math.max(0, P.cut - dt); if (!P.cut) this.note('Le courant est rétabli.', 'bolt'); }
    this.elec = elec;
    for (const id in S.rooms) {
      const r = S.rooms[id]; if (!r.open) continue;
      r.temp += (out - r.temp) * h * .07 * iso * (r.type === 'chalet' ? 1.25 : 1);
      if (r.rad && r.radOk && (elec || wood)) { const g = r.set - r.temp; if (g > .2) { const s = clamp(g) * (elec ? 1 : .55); r.temp += s * h * 6.5; heat += s * 2.1; r.wear += h * .0004; } } // sans courant, la chaudière à bois tourne au ralenti
      if (r.temp < 3 && r.plumb && Math.random() < h * .12) { r.plumb = 0; this.note(`${this.label(id)} : le froid a fait geler la canalisation.`, 'wrench'); this.emit('room', id); }
      if (r.guest) { S.power.water += h * 9; kw += .25; if (Math.random() < h * .0016 * (1 + r.wear) * (iso < 1 ? .8 : 1)) this.breakRoom(id); } if (r.light) kw += .06;
    }
    if (heat && wood) { P.wood = (P.wood || 0) + heat * h * (elec ? .7 : 1) / 3; while (P.wood >= 1 && S.stock.bois > 0) { P.wood--; S.stock.bois--; } if (S.stock.bois <= 0) this.note('Plus de bûches : le chauffage passe à l’électricité, plus chère.', 'fire'); }
    kw += heat * (wood ? .3 : 1); if (S.built.restaurant) kw += .8; if (S.built.nordique) kw += 1, S.power.water += h * 14; if (S.built.sauna) kw += 1.4, S.power.water += h * 10;
    if (sunAlt(S.t) < .05) kw += .7; if (S.built.eolienne) kw -= this.windPower();
    if (elec && !P.cut) P.kwh += Math.max(0, kw) * h; this.kw = kw;
  },
  windPower() { const w = WEATHER[this.S.weather.k].wind; return w > .9 ? 2 : 1 + w * 5; }, // en plein blizzard, l'éolienne se met en sécurité
  breakRoom(id) { const r = this.S.rooms[id], ac = Math.random() < .55; if (ac ? !r.radOk : !r.plumb) return; if (ac) r.radOk = 0; else r.plumb = 0; this.note(`${this.label(id)} : ${ac ? 'radiateur en panne' : 'canalisation gelée dans la salle de bain'}.`, 'wrench'); this.emit('room', id); },
  label(id) { return (ROOMS[id].type === 'chalet' ? 'Chalet ' + id.slice(1) : (ROOMS[id].type === 'suite' ? 'Suite ' : 'Chambre ') + id); },
  tempScore(id) { const r = this.S.rooms[id], e = Math.abs(r.temp - 21.5); return clamp(1 - Math.max(0, e - 2.5) / 9); },
  // --- neige ---
  snowAvg() { const s = this.S.snow; let a = 0; for (let i = 0; i < s.length; i++) a += s[i]; return a / s.length; },
  snowAt(x, z) { const i = Math.floor((x - SNOW.x0) / SNOW.s), j = Math.floor((z - SNOW.z0) / SNOW.s); return i < 0 || j < 0 || i >= SNOW.nx || j >= SNOW.nz ? 0 : this.S.snow[j * SNOW.nx + i]; },
  sweep(x, z, r, amt) {
    const S = this.S; let done = 0; for (let j = 0; j < SNOW.nz; j++) for (let i = 0; i < SNOW.nx; i++) { const cx = SNOW.x0 + (i + .5) * SNOW.s, cz = SNOW.z0 + (j + .5) * SNOW.s; if (Math.hypot(cx - x, cz - z) > r) continue; const k = j * SNOW.nx + i, t = Math.min(S.snow[k], amt); if (t > 0) { S.snow[k] -= t; done += t; } }
    if (done > 0) { S.st.snow += done; this.snowDirty = 1; } return done;
  },
  stepSnow(dt) {
    const S = this.S, v = (outTemp(S) > 3 ? -.006 : WEATHER[S.weather.k].snow) * dt / 60 * 2.2; if (!v) return; this.snowAcc = (this.snowAcc || 0) + v; if (Math.abs(this.snowAcc) < .004) return;
    for (let i = 0; i < S.snow.length; i++) { const n = .55 + .9 * Math.abs(Math.sin(i * 12.9898) * 43758.5453 % 1); S.snow[i] = clamp(S.snow[i] + this.snowAcc * n); } this.snowAcc = 0; this.snowDirty = 1;
  },
};
