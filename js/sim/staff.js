// Employés autonomes : horaires, fatigue, expérience, tâches réelles avec déplacements.
import { ROLES, STAFF_NAMES, CLEAN, PRODUCTS, RECIPES } from '../data.js';
import { ROOMS, P, TABLES, SAND, cleanSpot } from '../layout.js';
import { rnd, irnd, pick, clamp, hourOf } from './state.js';
export const SHIFTS = [{ n: 'Jour, 7 h à 16 h', a: 7, b: 16 }, { n: 'Soir, 14 h à 23 h', a: 14, b: 23 }, { n: 'Long, 8 h à 20 h', a: 8, b: 20 }, { n: 'Nuit, 22 h à 7 h', a: 22, b: 7 }];
const LV = [0, 12, 35, 80, 160];
const home = { reception: P.clerk, cuisine: P.stove, service: P.pass, menage: { x: -8.4, z: 1.6 }, technique: { x: -10, z: 9 }, mecano: { x: -33, z: 24 }, entretien: { x: -11, z: 14.2 } };
export const Staff = {
  refreshPool() { const S = this.S, used = new Set(S.staff.map(s => s.name)), names = STAFF_NAMES.filter(n => !used.has(n)).sort(() => Math.random() - .5); S.pool = Object.keys(ROLES).flatMap((r, i) => [0, 1].map(j => ({ role: r, name: names[(i * 2 + j) % names.length], lv: irnd(1, j ? 3 : 2), look: irnd(0, 1e6), sex: null }))).map(c => ({ ...c, sex: ['Yasmine', 'Salma', 'Nadia', 'Leïla', 'Inès', 'Khadija', 'Samira', 'Meryem', 'Amina', 'Houda'].includes(c.name) ? 'f' : 'm', wage: Math.round(ROLES[c.role].wage * (1 + (c.lv - 1) * .14) / 5) * 5 })); },
  hire(c) { const S = this.S, q = ROLES[c.role].req; if (q && !S.built[q]) return false; S.pool = S.pool.filter(x => x !== c && x.name !== c.name); S.staff.push({ id: S.nextId++, ...c, xp: LV[c.lv - 1], fat: 0, shift: c.role === 'service' || c.role === 'cuisine' ? 2 : c.role === 'reception' ? 2 : 0, st: 'off', x: P.staffDoor.x, z: P.staffDoor.z, ry: 0, on: 1 }); this.emit('hired'); this.note(`${c.name} rejoint l'équipe.`, 'team'); return true; },
  fire(id) { const S = this.S, s = S.staff.find(x => x.id === id); if (!s) return; this.pay(-s.wage * 2, 'Salaires', `Indemnité ${s.name}`); if (s.hold) this.dropCrate(s.hold); if (s.job && s.job.food) { const f = S.food.find(f => f.id === s.job.food); if (f) { f.by = 0; if (f.st === 'porte') f.st = 'pret'; } } S.staff = S.staff.filter(x => x !== s); },
  eff(s) { return (.62 + s.lv * .16) * (1 - .4 * s.fat); },
  onShift(s) { const h = hourOf(this.S.t), k = SHIFTS[s.shift]; return s.on && (k.a < k.b ? h >= k.a && h < k.b : h >= k.a || h < k.b); },
  xp(s, n = 1) { s.xp += n; if (s.lv < 5 && s.xp >= LV[s.lv]) { s.lv++; s.wage = Math.round(s.wage * 1.08 / 5) * 5; this.note(`${s.name} passe au niveau ${s.lv}.`, 'team'); } },
  job(s) {                                   // cherche la prochaine tâche utile
    const S = this.S, taken = k => S.staff.some(o => o !== s && o.job && o.job.key === k);
    const warn = (k, t) => { this.warned = this.warned || {}; if ((this.warned[k] || 0) < S.t) { this.warned[k] = S.t + 240; this.note(t, 'box'); } };
    switch (s.role) {
      case 'reception': { const g = this.front(); if (g && Math.hypot(s.x - P.clerk.x, s.z - P.clerk.z) < 1) { if (this.deskBusy === g.id) return null; return { key: 'g' + g.id, k: 'desk', g: g.id, x: s.x, z: s.z, t: 6 }; } return null; }
      case 'menage': {
        for (const id in S.rooms) { const r = S.rooms[id]; if (!r.open || r.guest || this.dirt(id) < .02 || taken('m' + id)) continue; for (const k of ['trash', 'bed', 'dust', 'toilet', 'shower', 'sink', 'supply', 'floor']) if (r.d[k] > .02) { const m = this.need(CLEAN[k].use || {}); if (m) { warn(m, `${s.name} manque de ${PRODUCTS[m].name.toLowerCase()}.`); continue; } const p = cleanSpot(id, k, r.furn); return { key: 'm' + id, k: 'clean', room: id, c: k, x: p.x, z: p.z, t: CLEAN[k].time }; } }
        const g = S.guests.find(g => g.req && S.stock[g.req.k] > 0 && !taken('r' + g.id) && g.act && !g.act.away); if (g) return { key: 'r' + g.id, k: 'req', g: g.id, x: g.x, z: g.z, t: 2 }; return null;
      }
      case 'technique': { if (S.power.cut && !taken('cut')) return { key: 'cut', k: 'cut', x: P.fuse.x, z: P.fuse.z + 1, t: 45 }; for (const id in S.rooms) { const r = S.rooms[id]; if (!r.open || (r.acOk && r.plumb) || taken('t' + id)) continue; if (!S.stock.pieces) { warn('pieces', `${s.name} attend des pièces détachées.`); return null; } const p = r.plumb ? ROOMS[id].at(ROOMS[id].D - .9, ROOMS[id].W * .7) : ROOMS[id].at(...ROOMS[id].bath.sink); return { key: 't' + id, k: 'fix', room: id, x: p.x, z: p.z, t: 24 }; } return null; }
      case 'mecano': { const v = S.veh.find(v => v.hp < 82 && Math.hypot(v.x + 25, v.z - 24) < 32 && this.driving !== v.id && !taken('v' + v.id)); if (!v) return null; if (!S.stock.pieces) { warn('pieces', `${s.name} attend des pièces détachées.`); return null; } return { key: 'v' + v.id, k: 'veh', v: v.id, x: v.x + 1.6, z: v.z, t: 30 }; }
      case 'entretien': { const c = S.crates.find(c => !taken('c' + c.id)); if (c) return { key: 'c' + c.id, k: 'crate', c: c.id, x: c.x, z: c.z, t: .6 }; if (S.weather.k === 'tempete' || this.sandAvg() < .1) return null; let bi = -1, bv = .16; for (let i = 0; i < S.sand.length; i++) { const x = SAND.x0 + (i % SAND.nx + .5) * 2, z = SAND.z0 + ((i / SAND.nx | 0) + .5) * 2; if (!this.nav.free(x, z)) continue; const v = S.sand[i] - Math.hypot(x - s.x, z - s.z) * .008 + (Math.abs(x) < 4 ? .1 : 0); if (v > bv && !taken('s' + i)) { bv = v; bi = i; } } return bi < 0 ? null : { key: 's' + bi, k: 'sand', x: SAND.x0 + (bi % SAND.nx + .5) * 2, z: SAND.z0 + ((bi / SAND.nx | 0) + .5) * 2, t: 4 }; }
      case 'cuisine': { const f = S.food.find(f => f.st === 'todo' && !f.by); if (!f) return null; f.by = s.id; return { key: 'f' + f.id, k: 'cook', food: f.id, x: P.stove.x, z: P.stove.z, t: RECIPES[f.k].time }; }
      case 'service': { const f = S.food.find(f => f.st === 'pret' && !f.by2); if (!f) return null; f.by2 = s.id; return { key: 'w' + f.id, k: 'plate', food: f.id, x: P.pass.x, z: P.pass.z, t: .6 }; }
    }
    return null;
  },
  finish(s) {
    const S = this.S, j = s.job; s.job = null; s.st = 'idle';
    const next = (x, z, t, k) => { s.job = { ...j, k, x, z, t }; s.st = 'go'; this.goto(s, x, z); };
    switch (j.k) {
      case 'desk': { const g = S.guests.find(g => g.id === j.g); if (!g || g.st !== 'queue' || this.deskBusy === g.id) return; if (g.q === 'out') this.checkOut(g, s.id); else { const b = this.resOf(g), rs = this.roomsFor(g).sort((a, c) => (this.dirt(a) > .06) - (this.dirt(c) > .06) || (c === b.room) - (a === b.room) || Math.abs(this.price(a) - g.budget * .7) - Math.abs(this.price(c) - g.budget * .7)); if (!rs.length) this.refuse(g); else this.checkIn(g, rs.includes(b.room) && this.dirt(b.room) < .06 ? b.room : rs[0], s.id); } break; }
      case 'clean': this.cleanTask(j.room, j.c, s.id); break;
      case 'req': { const g = S.guests.find(g => g.id === j.g); if (g && g.req) { if (Math.hypot(g.x - s.x, g.z - s.z) > 3) return next(g.x, g.z, 1, 'req'); if (this.use({ [g.req.k]: 1 })) this.doReq(g, s.id); } break; }
      case 'cut': if (S.power.cut) { S.power.cut = 0; this.note(`${s.name} a rétabli le courant.`, 'bolt'); } break;
      case 'fix': { const r = S.rooms[j.room]; this.fix(j.room, r.plumb ? 'ac' : 'plumb'); break; }
      case 'veh': { const v = S.veh.find(v => v.id === j.v); if (v && this.use({ pieces: 1 })) { v.hp = 100; S.st.repairs++; } break; }
      case 'crate': { const c = S.crates.find(c => c.id === j.c); if (!c) return; S.crates = S.crates.filter(x => x !== c); s.hold = c.k; this.emit('crates'); return next(P.store.x, P.store.z, .8, 'store'); }
      case 'store': if (s.hold) { this.storeCrate(s.hold); s.hold = null; } break;
      case 'sand': this.sweep(s.x, s.z, 2.6, .5); break;
      case 'cook': { const f = S.food.find(f => f.id === j.food); if (f && f.st === 'todo') this.cookDone(f); break; }
      case 'plate': { const f = S.food.find(f => f.id === j.food); if (!f || f.st !== 'pret') return; f.st = 'porte'; s.plate = f.k; const t = TABLES[f.table]; return next(t.x + (t.seats[0].x === t.x ? .8 : 0), t.z + (t.seats[0].x === t.x ? 0 : .85), .6, 'table'); }
      case 'table': { const f = S.food.find(f => f.id === j.food); s.plate = null; if (f && f.st === 'porte') this.serve(f, s.id); break; }
    }
    this.xp(s);
  },
  stepStaff(dt) {
    const S = this.S, hr = dt / 60;
    for (const s of S.staff) {
      s.mv = 0; const on = this.onShift(s);
      if (s.st === 'off') { s.fat = clamp(s.fat - hr * .11); if (on) { s.st = 'idle'; s.x = P.staffDoor.x; s.z = P.staffDoor.z; } continue; }
      if (!on && !s.job && s.st !== 'leave') { s.st = 'leave'; this.goto(s, P.staffDoor.x, P.staffDoor.z + 1.2); }
      if (s.st === 'leave') { if (this.walk(s, dt)) s.st = 'off'; continue; }
      if (!s.job) { const j = this.job(s); if (j) { s.job = j; s.st = 'go'; this.goto(s, j.x, j.z); } }
      if (s.job) {
        if (s.st === 'go') { if (this.walk(s, dt, 1.75)) { s.st = 'work'; s.p = 0; s.ry = Math.atan2(s.job.x - s.x, s.job.z - s.z) || s.ry; } }
        else { s.p += dt * this.eff(s) / s.job.t; s.fat = clamp(s.fat + hr * .07); if (s.p >= 1) this.finish(s); }
      } else { const h = home[s.role]; if (Math.hypot(s.x - h.x, s.z - h.z) > .9) { if (!s.goal) this.goto(s, h.x, h.z); this.walk(s, dt); } else { s.goal = null; if (s.role === 'reception') s.ry = Math.PI / 2; else if (s.role === 'cuisine') s.ry = Math.PI / 2; } s.fat = clamp(s.fat - hr * .02); }
    }
  },
};
