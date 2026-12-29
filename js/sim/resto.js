// La Table d'Adam : commandes, cuisine, service.
import { RECIPES, PROFILES } from '../data.js';
import { TABLES } from '../layout.js';
import { hourOf, wpick, clamp, rnd } from './state.js';
export const Resto = {
  scaled(k, q) { const o = {}; for (const i in RECIPES[k].needs) o[i] = RECIPES[k].needs[i] * q; return o; },
  menuFor(g) { const S = this.S, h = hourOf(S.t), o = Object.keys(RECIPES).filter(k => { const r = RECIPES[k]; return S.menu[k].on && h >= r.h[0] && h < r.h[1] && r.time > 3 && !this.need(this.scaled(k, g.party)) && S.menu[k].price < g.budget * .42; }); return o.length ? wpick(o, k => RECIPES[k].q * clamp(2 - S.menu[k].price / RECIPES[k].price, .1, 1.6)) : null; },
  freeTable() { const S = this.S, t = new Set(S.guests.filter(g => g.act && g.act.k === 'eat').map(g => g.act.table)); return TABLES.find(x => !t.has(x.i)); },
  addFood(g, k, table) { this.S.food.push({ id: this.S.nextId++, g: g.id, k, q: g.party, table, st: 'todo', t: this.S.t, p: 0 }); this.emit('food'); },
  cookDone(f) { if (!this.use(this.scaled(f.k, f.q))) { f.st = 'annule'; this.note(`Plus d’ingrédients : ${RECIPES[f.k].name}.`, 'pot'); return false; } f.st = 'pret'; this.emit('food'); return true; },
  serve(f, by) {
    const S = this.S, g = S.guests.find(x => x.id === f.g); f.st = 'servi'; f.end = S.t + 16; S.st.meals += f.q; if (!g || !g.act || g.act.k !== 'eat') { f.st = 'fini'; return; }
    const w = S.t - f.t, r = RECIPES[f.k], pr = S.menu[f.k].price; g.act.ok = 1; this.mood(g, clamp(3 + r.q * 5 - w * .09 - (pr / r.price - 1) * 9, -7, 9), 'repas'); this.pay(pr * f.q, 'Restaurant', `${f.q} × ${r.name}`); this.emit('served', g, by);
  },
  stepFood() {
    const S = this.S; for (const f of S.food) { const g = S.guests.find(x => x.id === f.g); if (!g || !g.act || g.act.k !== 'eat') { f.st = 'fini'; continue; } if (f.st === 'servi' && S.t > f.end) { g.act.done = 1; f.st = 'fini'; } else if (f.st === 'annule' || (f.st !== 'servi' && S.t - f.t > 80 * PROFILES[g.prof].pat)) { g.act.done = 1; f.st = 'fini'; } }
    if (S.food.some(f => f.st === 'fini')) S.food = S.food.filter(f => f.st !== 'fini');
  },
};
