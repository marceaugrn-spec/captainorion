// IA des clients : arrivée en voiture, file, chambre, besoins, demandes, départ, avis.
import { PROFILES, TYPES, WEATHER, RECIPES } from '../data.js';
import { ROOMS, P, SPOTS, COUR_SEATS, POOL_SEATS, SAUNA_SEATS, TABLES, cleanSpot } from '../layout.js';
import { rnd, irnd, pick, clamp, dayOf, hourOf, wpick } from './state.js';

const mkPath = pts => { let len = 0; const seg = [0]; for (let i = 1; i < pts.length; i++) { len += Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); seg.push(len); } return { pts, seg, len }; };
export const onPath = (p, u, out) => { u = clamp(u, 0, p.len); let i = 1; while (i < p.seg.length - 1 && p.seg[i] < u) i++; const a = p.pts[i - 1], b = p.pts[i], d = p.seg[i] - p.seg[i - 1] || 1, k = (u - p.seg[i - 1]) / d; out.x = a[0] + (b[0] - a[0]) * k; out.z = a[1] + (b[1] - a[1]) * k; const r = Math.atan2(b[0] - a[0], b[1] - a[1]); if (out.ry === undefined) out.ry = r; let dr = r - out.ry; dr = Math.atan2(Math.sin(dr), Math.cos(dr)); out.ry += dr * .16; return out; };
export const REQS = { serviettes: { t: 'voudrait des serviettes propres', item: 'serviettes' }, chocolat: { t: 'aimerait un chocolat chaud', item: 'chocolat' }, eau: { t: "demande une bouteille d'eau", item: 'eau' } };

export const Guests = {
  mood(g, v, why) { v *= v < 0 ? 1 / PROFILES[g.prof].pat ** .5 : 1; g.sat = clamp(g.sat + v, 0, 100); if (Math.abs(v) >= 1.5) { const l = g.log.find(x => x.w === why); l ? l.v += v : g.log.push({ w: why, v }); } if (Math.abs(v) >= 3) this.emit('mood', g, v); },
  arrive(b) {
    const S = this.S, max = S.built.parking ? 12 : 6, used = new Set(S.guests.map(g => g.spot)); for (const v of S.veh) for (const s of SPOTS) if (Math.hypot(v.x - s.x, v.z - s.z) < 2.2) used.add(s.i);
    const spot = SPOTS.find(s => s.i < max && !used.has(s.i)); if (!spot) return false;
    const side = Math.random() < .5 ? -1 : 1, lane = side < 0 ? 42 : 38;
    const g = { id: S.nextId++, res: b.id, name: b.name, sex: b.sex, prof: b.prof, party: b.party, budget: b.budget, look: b.look, room: null, st: 'drive', x: 0, z: 26, ry: 0, sat: 68, log: [], faim: rnd(.2, .5), fun: rnd(.2, .5), wait: 0, spot: spot.i, extra: 0, req: null, nreq: S.t + rnd(300, 900), side,
      car: { u: 0, path: mkPath([[side * 190, lane], [side * 5, lane], [0, 35], [0, 28], [spot.x > 0 ? 3 : -3, 26], [spot.x - Math.sign(spot.x) * 2.4, 26], [spot.x, 26 + Math.sign(spot.z - 26) * 2], [spot.x, spot.z]]), x: side * 190, z: lane, st: 'in', col: irnd(0, 7) } };
    S.guests.push(g); return true;
  },
  goto(a, x, z) { a.goal = [x, z]; a.path = null; a.pi = 0; a.stuck = 0; },
  walk(a, dt, sp = 1.45) {                  // true une fois arrivé
    if (!a.goal) return true;
    if (!a.path) { if (this.navBudget <= 0) return false; this.navBudget--; a.path = this.nav.path(a.x, a.z, a.goal[0], a.goal[1]); a.pi = 0; if (!a.path) { a.x = a.goal[0]; a.z = a.goal[1]; a.goal = null; return true; } }
    let d = sp * dt; a.mv = 1;
    while (d > 0 && a.pi < a.path.length) { const p = a.path[a.pi], dx = p.x - a.x, dz = p.z - a.z, l = Math.hypot(dx, dz); if (l > .02) a.ry = Math.atan2(dx, dz); if (l <= d) { a.x = p.x; a.z = p.z; a.pi++; d -= l; } else { a.x += dx / l * d; a.z += dz / l * d; d = 0; } }
    if (a.pi >= a.path.length) { a.goal = null; a.path = null; a.mv = 0; return true; } return false;
  },
  queue() { return this.S.guests.filter(g => g.st === 'queue').sort((a, b) => a.qt - b.qt); },
  front() { const g = this.queue()[0]; return g && g.qi === 0 && !g.goal ? g : null; },
  resOf(g) { return this.S.res.find(b => b.id === g.res); },
  roomsFor(g) { const b = this.resOf(g), S = this.S; return Object.keys(S.rooms).filter(id => S.rooms[id].open && !S.rooms[id].guest && this.free(id, b.d0, b.d1, b)); },
  checkIn(g, id, by) {
    const S = this.S, b = this.resOf(g), r = S.rooms[id]; if (!r || r.guest || !this.free(id, b.d0, b.d1, b)) return false;
    const type = ROOMS[id].type, price = b.paid ? b.price : S.prices[type]; if (!b.paid && price > g.budget * 1.25) { this.mood(g, -12, 'prix'); this.leaveHotel(g, 'Trop cher pour moi.'); return true; }
    b.room = id; b.type = type; b.price = price; b.st = 'sejour'; if (!b.paid) { b.paid = 1; this.pay(price * b.nights, 'Chambres', `${g.name}, ${b.nights} nuit${b.nights > 1 ? 's' : ''}`); }
    r.guest = g.id; g.room = id; S.st.guests++; this.mood(g, clamp(7 - g.wait * .28, -16, 7), 'accueil');
    const p = PROFILES[g.prof]; this.mood(g, clamp((this.worth(id) / price - 1) * 26, -20, 12), 'prix'); g.st = 'act'; g.act = null; g.first = 1; g.out = b.d1 * 1440 + rnd(8.8, 10.8) * 60;
    const m = r.d; this.goto(g, ROOMS[id].inside.x, ROOMS[id].inside.z); g.act = { k: 'enter' }; this.emit('checkin', g, by); return true;
  },
  refuse(g) { this.mood(g, -10, 'accueil'); const b = this.resOf(g); if (b.src !== 'direct') { this.rate(g, 1, 'Réservation non honorée.'); if (b.paid) this.pay(-b.price * b.nights, 'Chambres', `Remboursement ${g.name}`); } this.leaveHotel(g, 'Pas de chambre.'); },
  leaveHotel(g, why) { const b = this.resOf(g); if (b) b.st = 'fini'; const s = SPOTS[g.spot]; g.st = 'tocar'; g.why = why; g.req = null; this.goto(g, s.x + 1.3, s.z); },
  checkOut(g, by) {
    const S = this.S, b = this.resOf(g), r = S.rooms[g.room]; if (g.extra) this.pay(g.extra, 'Services', `Extras ${g.name}`);
    this.mood(g, clamp(4 - g.wait * .22, -12, 4), 'départ'); this.vacate(g); const stars = clamp(Math.round((g.sat - 12) / 18.5), 1, 5); this.rate(g, stars); this.leaveHotel(g); this.emit('checkout', g, stars, by); return stars;
  },
  vacate(g) { const S = this.S, r = S.rooms[g.room]; if (!r) return; r.guest = null; r.light = 0; r.wear = clamp(r.wear + .03); this.dirty(g.room, .45 + g.party * .1); this.emit('room', g.room); },
  rate(g, stars, txt) {
    const S = this.S, L = g.log.slice().sort((a, b) => Math.abs(b.v) - Math.abs(a.v)), good = L.filter(x => x.v > 0)[0], bad = L.filter(x => x.v < 0)[0];
    const G = { accueil: "Accueil d'Adam au top, on se sent attendu.", prix: 'Excellent rapport qualité-prix.', propreté: 'Chambre impeccable.', confort: 'Chambre superbe et très confortable.', repas: 'La table vaut le détour à elle seule.', service: 'Toujours quelqu’un pour aider.', calme: 'La cour autour du feu, un bonheur.', sauna: 'Le sauna après le froid, une merveille.', nordique: 'Se baigner dehors sous la neige, magique.', aurore: 'Une aurore boréale au-dessus du motel, on ne l’oubliera jamais.', excursion: 'Excursion inoubliable dans la neige.', départ: 'Départ sans attendre.' };
    const B = { accueil: 'Trop d’attente à la réception.', prix: 'Trop cher pour ce que c’est.', propreté: 'Chambre pas assez propre.', confort: 'Chambre trop sommaire.', repas: 'Difficile de manger sur place.', service: 'Ma demande est restée sans réponse.', température: 'On a eu froid dans la chambre.', panne: 'Des équipements en panne dans la chambre.', neige: 'De la neige jusqu’aux genoux sur le parking.', départ: 'Attente interminable au départ.', courant: 'Coupure de courant pénible.' };
    const parts = []; if (txt) parts.push(txt); else { if (stars >= 3 && good) parts.push(G[good.w] || ''); if (bad && bad.v < -2 && stars < 5) parts.push(B[bad.w] || ''); if (!parts.join('').trim()) parts.push(stars > 3 ? 'Très bon séjour chez Adam.' : 'Séjour correct, sans plus.'); }
    S.reviews.unshift({ t: S.t, name: g.name, prof: g.prof, stars, txt: parts.join(' ') }); if (S.reviews.length > 40) S.reviews.length = 40;
    S.rep = clamp(S.rep + (stars - S.rep) * (g.prof === 'vip' ? .1 : .042), 1, 5); if (stars === 5) S.st.five++; this.emit('review', stars);
  },
  doReq(g, by) { if (!g.req) return false; this.mood(g, 7, 'service'); g.req = null; g.nreq = this.S.t + rnd(500, 1300); this.S.st.served++; if (by === 'adam') this.pay(irnd(5, 20), 'Services', `Pourboire ${g.name}`); return true; },

  chooseAct(g) {
    const S = this.S, h = hourOf(S.t), r = ROOMS[g.room], storm = S.weather.k === 'tempete', p = PROFILES[g.prof];
    if (S.t >= g.out) { if (g.sat > 84 && !g.ext && Math.random() < .3) { const b = this.resOf(g); if (this.free(g.room, b.d1, b.d1 + 1, b)) { b.d1++; g.ext = 1; g.out += 1440; this.pay(b.price, 'Chambres', `Prolongation ${g.name}`); this.msg(g.name, 'Je reste une nuit de plus, on est trop bien ici.'); return; } } g.st = 'queue'; g.q = 'out'; g.qt = S.t; g.qi = -1; g.wait = 0; g.act = null; return; }
    if (h >= 22.3 || h < 6.6) { const bed = cleanSpot(g.room, 'bed', S.rooms[g.room].furn); this.goto(g, bed.x, bed.z); const w = (Math.floor(S.t / 1440) + (h > 12 ? 1 : 0)) * 1440 + rnd(6.8, 8.4) * 60; g.act = { k: 'sleep', until: Math.min(w, Math.max(S.t + 30, g.out)), at: bed }; return; }
    if (g.faim > .62) {
      if (S.built.restaurant) {
        const k = this.menuFor(g), tb = this.freeTable(); if (k && tb) { const s = tb.seats[0]; this.goto(g, s.x, s.z); g.act = { k: 'eat', table: tb.i, seat: 0, recipe: k, until: S.t + 100, at: s }; return; }
        if (!k || Math.random() < .5) { this.mood(g, -2.5, 'repas'); }
      } else if (h > 11 && Math.random() < .5) this.mood(g, -1.6, 'repas');
      g.faim = .05; this.goRoom(g, 'snack', rnd(20, 40)); return;
    }
    const opt = [{ k: 'room', w: .8 }];
    if (!storm) opt.push({ k: 'cour', w: p.love === 'calme' ? 2.4 : 1.3 });
    if (S.built.sauna && h > 9 && h < 21) opt.push({ k: 'sauna', w: 1.5 });
    if (S.built.nordique && h > 9 && h < 20 && !storm) opt.push({ k: 'nordique', w: p.love === 'nordique' ? 3.4 : 1.7 });
    if (S.exc.on && h > 8.5 && h < 15.5 && !storm && !g.exc && S.exc.price < g.budget * .7) opt.push({ k: 'excursion', w: p.love === 'excursion' ? 4 : 1.1 });
    const c = wpick(opt, o => o.w); if (c.k === 'room') return this.goRoom(g, pick(['tv', 'douche', 'bureau', 'repos']), rnd(35, 90));
    const taken = new Set(S.guests.map(o => o !== g && o.act && o.act.sid).filter(Boolean)), seats = { cour: COUR_SEATS, nordique: POOL_SEATS, sauna: SAUNA_SEATS }[c.k];
    if (c.k === 'excursion') { const s = SPOTS[g.spot]; this.goto(g, P.gate.x + 1.5, P.gate.z - 3); g.act = { k: 'excursion', until: 0 }; return; }
    const i = seats.findIndex((s, i) => !taken.has(c.k + i)); if (i < 0) return this.goRoom(g, 'repos', 40); this.goto(g, seats[i].x, seats[i].z); g.act = { k: c.k, sid: c.k + i, at: seats[i], until: S.t + 200, dur: rnd(40, 85) };
  },
  goRoom(g, k, dur) {
    const r = ROOMS[g.room], S = this.S, f = S.rooms[g.room].furn; let at = r.mid; if (k === 'douche') at = r.at(...r.bath.shower); else { const w = f.find(x => x.k === (k === 'bureau' ? 'bureau' : 'chevet')); if (w) at = w; if (k === 'tv') at = r.mid; }
    this.goto(g, at.x, at.z); g.act = { k, until: S.t + 300, dur, inroom: 1 };
  },
  actDone(g) { const a = g.act, S = this.S; if (['cour', 'sauna', 'nordique'].includes(a.k)) { g.fun = 0; if (a.k === 'cour') this.mood(g, 1.6, 'calme'); else { const n = (a.k === 'sauna' ? 70 : 35) * g.party; g.extra += n; this.mood(g, 3.6, a.k); } } if (a.k === 'excursion') { g.exc = 1; const n = S.exc.price * g.party; this.pay(n, 'Activités', `Excursion ${g.name}`); this.pay(-n * .35, 'Activités', 'Guide et équipement'); this.mood(g, 7, 'excursion'); S.st.exc++; } g.act = null; },

  stepGuests(dt) {
    const S = this.S, q = this.queue(), h = hourOf(S.t); let gone = false;
    q.forEach((g, i) => { if (g.qi !== i && i < P.queue.length) { g.qi = i; this.goto(g, P.queue[i].x, P.queue[i].z); } });
    for (const g of S.guests) {
      g.mv = 0; const c = g.car;
      if (g.st === 'drive') { const u0 = c.path.len - c.u; c.u += dt * clamp(u0 * .8, 2.2, 10); onPath(c.path, c.u, c); if (c.u >= c.path.len - .05) { const s = SPOTS[g.spot]; Object.assign(c, { x: s.x, z: s.z, ry: Math.sign(s.z - 26) > 0 ? 0 : Math.PI, st: 'park' }); g.x = s.x + 1.3; g.z = s.z; g.st = 'queue'; g.q = 'in'; g.qt = S.t; g.qi = -1; const sv = this.snowAt(s.x, s.z) + this.snowAvg(); if (sv > .9) this.mood(g, -sv * 5, 'neige'); this.emit('arrived', g); } continue; }
      if (g.st === 'leave') { c.u += dt * clamp(c.u + 2, 2.5, 10); onPath(c.path, c.u, c); if (c.u >= c.path.len) { g.st = 'gone'; gone = true; } continue; }
      if (g.st === 'tocar') { if (this.walk(g, dt)) { g.st = 'leave'; const s = SPOTS[g.spot], out = -g.side, lane = out < 0 ? 38 : 42; c.st = 'out'; c.u = 0; c.path = mkPath([[s.x, s.z], [s.x, 26 + Math.sign(s.z - 26) * 1.5], [s.x - Math.sign(s.x) * 3, 26], [Math.sign(s.x) * 3, 26], [0, 28], [0, 35], [out * 5, lane], [out * 190, lane]]); } continue; }
      if (g.st === 'queue') {
        const there = this.walk(g, dt); if (there) g.ry = g.qi === 0 ? -Math.PI / 2 : Math.atan2(P.client.x - g.x, P.client.z - g.z); g.wait += dt; const pat = 75 * PROFILES[g.prof].pat;
        if (g.wait > pat) { if (g.q === 'out') { this.mood(g, -8, 'départ'); this.checkOut(g, 'auto'); this.note(`${g.name} a laissé sa clé et réglé en partant.`, 'key'); } else { this.note(`${g.name} est ${g.sex === 'f' ? 'repartie' : 'reparti'} : trop d'attente.`, 'angry'); this.mood(g, -30, 'accueil'); this.rate(g, 1, 'Personne à la réception, nous sommes repartis.'); const b = this.resOf(g); if (b.paid) this.pay(-b.price * b.nights, 'Chambres', `Remboursement ${g.name}`); this.leaveHotel(g); } }
        continue;
      }
      // séjour
      const r = S.rooms[g.room], hr = dt / 60; g.faim = clamp(g.faim + hr * .14); g.fun = clamp(g.fun + hr * .12);
      const inRoom = g.act && (g.act.inroom || g.act.k === 'sleep');
      if (inRoom) { const ts = this.tempScore(g.room); if (ts < .75) this.mood(g, -(1 - ts) * hr * 3.2, 'température'); if (!r.plumb || !r.radOk) this.mood(g, -hr * 1.1, 'panne'); if (!this.elec) this.mood(g, -hr * 1.4, 'courant'); g.tacc = (g.tacc || 0) + hr; }
      if (g.sat < 34 && !g.compl) { g.compl = 1; const bad = g.log.slice().sort((a, b) => a.v - b.v)[0]; this.msg(g.name, `Je ne suis pas satisfait : ${bad ? bad.w : 'séjour décevant'}. Que proposez-vous ?`, { compl: g.id }); }
      if (!g.req && S.t > g.nreq && h > 8 && h < 21.5 && g.act && g.act.k !== 'excursion' && g.act.k !== 'eat') { const k = pick(Object.keys(REQS)); g.req = { k, exp: S.t + 110 * PROFILES[g.prof].pat }; this.msg(g.name, `${this.label(g.room)} : ${REQS[k].t}.`, { req: g.id }); this.emit('request', g); }
      if (g.req && S.t > g.req.exp) { g.req = null; g.nreq = S.t + rnd(500, 1000); this.mood(g, -6, 'service'); this.note(`La demande de ${g.name} est restée sans réponse.`, 'angry'); }
      if (!g.act) { this.chooseAct(g); continue; }
      const a = g.act;
      if (g.goal) { if (!this.walk(g, dt)) continue; if (a.at) { g.ry = a.at.r !== undefined ? a.at.r * Math.PI / 2 : g.ry; } a.arr = 1;
        if (a.k === 'enter') { const d = this.dirt(g.room), p = PROFILES[g.prof]; this.mood(g, d > .08 ? -d * 42 : 5, 'propreté'); this.mood(g, clamp((this.comfort(g.room) - (g.prof === 'vip' ? 66 : g.prof === 'eco' ? 32 : 43) - (S.rep - 2) * 8) * .3, -14, 13), 'confort'); r.light = 1; g.act = null; continue; }
        if (a.k === 'excursion') { a.until = S.t + 210; a.away = 1; continue; }
        if (a.k === 'eat') { this.addFood(g, a.recipe, a.table); continue; }
        if (a.dur) a.until = S.t + a.dur; if (a.k === 'sleep') r.light = 0; }
      if (a.k === 'eat' ? a.done : S.t >= a.until) { if (a.k === 'eat') { if (!a.ok) this.mood(g, -6, 'repas'); g.faim = 0; g.act = null; } else { if (a.k === 'sleep') { r.light = 0; this.dirty(g.room, .05); } this.actDone(g); } }
    }
    if (gone) S.guests = S.guests.filter(g => g.st !== 'gone');
  },
};
