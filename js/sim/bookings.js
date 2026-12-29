// Demande, réservations (site, téléphone, sur place) et calendrier.
import { PROFILES, GUEST_NAMES, SEASONS, WEATHER } from '../data.js';
import { ROOMS, ROOM_IDS } from '../layout.js';
import { rnd, irnd, pick, wpick, clamp, dayOf, hourOf, seasonOf } from './state.js';
export const Bookings = {
  demand() {                                 // demandes attendues par jour
    const S = this.S, open = ROOM_IDS.filter(id => S.rooms[id].open), s = seasonOf(S.t); let p = 0; for (const id of open) p += clamp(1.7 - this.price(id) / this.worth(id) * .85, .08, 1.5); p /= open.length || 1;
    const ev = S.event && S.event.dem ? S.event.dem : 1; return (2.1 + open.length * .8) * (.5 + S.rep * .2) * p * s.demand * WEATHER[S.weather.k].demand * ev;
  },
  makeGuest(kind) {
    const S = this.S, ks = Object.keys(PROFILES).filter(k => (PROFILES[k].minRep || 0) <= S.rep), k = kind || wpick(ks, x => PROFILES[x].w * (x === 'famille' && S.built.nordique ? 1.6 : 1)), p = PROFILES[k];
    const used = new Set([...S.guests.map(g => g.name), ...S.res.filter(b => b.st === 'prevu' || b.st === 'demande').map(b => b.name)]), c = GUEST_NAMES.filter(n => !used.has(n[0])), nm = pick(c.length ? c : GUEST_NAMES);
    return { name: nm[0], sex: nm[1], prof: k, party: irnd(...p.party), nights: irnd(...p.nights), budget: Math.round(rnd(...p.budget)), look: irnd(0, 1e6) };
  },
  request(src, over = {}) {
    const S = this.S, g = this.makeGuest(over.prof), d = dayOf(S.t), h = hourOf(S.t); let d0 = src === 'direct' ? d : d + irnd(h < 13 ? 0 : 1, 4); if (over.d0 !== undefined) d0 = over.d0;
    const types = g.prof === 'vip' ? ['suite', 'chalet', 'std'] : g.prof === 'aventure' ? ['chalet', 'std', 'suite'] : ['std', 'chalet', 'suite'];
    let room = null, type = null; for (const t of types) { if (S.prices[t] > g.budget * 1.12) continue; const c = ROOM_IDS.filter(id => ROOMS[id].type === t && this.free(id, d0, d0 + g.nights)); if (c.length) { room = c.sort((a, b) => this.comfort(b) - this.comfort(a))[g.prof === 'eco' ? c.length - 1 : 0]; type = t; break; } }
    const b = { id: S.nextId++, ...g, d0, d1: d0 + g.nights, room, type: type || 'std', price: S.prices[type || 'std'], src, st: 'demande', paid: 0, at: d0 * 1440 + rnd(14, 19.5) * 60, exp: S.t + 360, ...over };
    if (src === 'direct') { b.at = S.t + 1; b.st = room ? 'prevu' : 'prevu'; S.res.push(b); return b; }
    if (!room) { this.lost = (this.lost || 0) + 1; return null; }
    if (b.at < S.t + 40) b.at = S.t + 40;
    S.res.push(b);
    if (src === 'web' && S.auto) { b.st = 'prevu'; b.paid = 1; this.pay(b.price * g.nights, 'Chambres', `Acompte web : ${b.name}`); }
    else { this.msg(b.name, `${src === 'web' ? 'Demande en ligne' : 'Appel'} : ${g.party} pers., ${g.nights} nuit${g.nights > 1 ? 's' : ''}, ${b.price} kr la nuit.`, { res: b.id }); this.emit('ring'); }
    return b;
  },
  answer(id, yes) {
    const S = this.S, b = S.res.find(x => x.id === id); if (!b || b.st !== 'demande') return false;
    if (!yes) { b.st = 'annule'; return true; } if (!b.room || !this.free(b.room, b.d0, b.d1, b)) { const c = ROOM_IDS.find(r => ROOMS[r].type === b.type && this.free(r, b.d0, b.d1, b)); if (!c) { b.st = 'annule'; this.note('Plus de chambre libre à ces dates.', 'cal'); return false; } b.room = c; }
    b.st = 'prevu'; if (b.src === 'web') { b.paid = 1; this.pay(b.price * b.nights, 'Chambres', `Acompte web : ${b.name}`); } return true;
  },
  assign(b, room) { if (!this.free(room, b.d0, b.d1, b)) return false; b.room = room; return true; },
  stepBookings(dt) {
    const S = this.S, h = hourOf(S.t); this.bkAcc = (this.bkAcc ?? .6);
    if (h > 7.5 && h < 21) { this.bkAcc += this.demand() * dt / (13.5 * 60); while (this.bkAcc >= 1) { this.bkAcc -= rnd(.7, 1.3); const r = Math.random(); this.request(r < .5 ? 'web' : r < .75 ? 'tel' : h > 10 && this.snowAvg() < .8 ? 'direct' : 'web'); } }
    for (const b of S.res) {
      if (b.st === 'demande' && S.t > b.exp) { b.st = 'annule'; this.note(`Demande de ${b.name} expirée.`, 'cal'); }
      if (b.st === 'prevu' && S.t >= b.at) { if (S.weather.k === 'tempete' && b.src !== 'direct') { b.at = S.t + 45; continue; } if (this.arrive(b)) b.st = 'arrive'; else b.at = S.t + 25; }
    }
    if (S.res.length > 60) S.res = S.res.filter(b => (b.st !== 'fini' && b.st !== 'annule') || b.d1 > dayOf(S.t) - 4);
  },
};
