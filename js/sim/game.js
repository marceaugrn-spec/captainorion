// Moteur de simulation : assemble les systèmes. Aucun accès au DOM ni à la 3D, donc testable seul.
import { newState, dayOf, hourOf, clamp, VERSION } from './state.js';
import { Economy } from './economy.js'; import { Rooms } from './rooms.js'; import { Bookings } from './bookings.js'; import { Guests } from './guests.js';
import { Resto } from './resto.js'; import { Staff } from './staff.js'; import { Goals } from './goals.js';
import { Nav } from '../nav.js'; import { colliders } from '../layout.js';
export class Game {
  constructor(state) { this.S = state || newState(); this.ev = {}; this.nav = new Nav(); this.navBudget = 3; this.elec = true; this.speed = 1; this.slow = 0; if (!this.S.pool.length) this.refreshPool(); if (!this.S.daily) { this.newDaily(); this.firstGuests(); } if (!this.S.weekly) this.newWeekly(); this.relayout(); }
  firstGuests() {                             // la première journée est toujours vivante
    const S = this.S, a = this.makeGuest('touriste'), b = this.makeGuest('couple'), p = S.prices.std, base = { type: 'std', price: p, st: 'prevu', exp: 1e9 };
    S.res.push({ id: S.nextId++, ...a, ...base, nights: 2, budget: 460, d0: 0, d1: 2, room: '101', src: 'web', paid: 1, at: 8 * 60 + 75 }, { id: S.nextId++, ...b, ...base, nights: 1, budget: 520, d0: 0, d1: 1, room: '102', src: 'tel', paid: 0, at: 15.5 * 60 });
    this.pay(p * 2, 'Chambres', `Acompte web : ${a.name}`);
  }
  on(k, f) { (this.ev[k] = this.ev[k] || []).push(f); return this; }
  emit(k, ...a) { const l = this.ev[k]; if (l) for (const f of l) f(...a); }
  relayout() { this.cols = colliders(this.S); this.nav.build(this.cols); for (const a of [...this.S.guests, ...this.S.staff]) if (a.goal) a.path = null; this.emit('layout'); }
  step(dt) {                                  // dt en minutes de jeu
    const S = this.S, d0 = dayOf(S.t), h0 = hourOf(S.t); S.t += dt; this.navBudget = 1;
    if (dayOf(S.t) !== d0) this.closeDay(d0);
    if (h0 < 6 && hourOf(S.t) >= 6) this.morning(dayOf(S.t));
    this.stepGuests(dt); this.stepStaff(dt);
    if ((this.slow += dt) >= 1) { const e = this.slow; this.slow = 0; this.stepOrders(e); this.stepBookings(e); this.stepRooms(e); this.stepSand(e); this.stepFood(); this.stepProjects(); this.stepWeather(e); this.stepEvents(); this.stepGoals(); }
  }
  run(min, h = .25) { for (let i = 0; i < min / h; i++) this.step(h); }
}
Object.assign(Game.prototype, Economy, Rooms, Bookings, Guests, Resto, Staff, Goals);
