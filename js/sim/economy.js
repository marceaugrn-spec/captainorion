// Banque, prêts, factures, bilans, commandes fournisseurs, chantiers.
import { PRODUCTS, ROLES, BUILDS, DAYS_PER_SEASON, WEATHER, VEHICLES } from '../data.js';
import { dayOf, hourOf, rnd, clamp } from './state.js';
import { ROOMS, defaultFurniture, VEH_SPOTS } from '../layout.js';
export const Economy = {
  pay(n, cat, label) {                      // n > 0 recette, n < 0 dépense
    const S = this.S; n = Math.round(n); if (!n) return; S.money += n; if (n > 0) S.st.earn += n;
    S.today[cat] = (S.today[cat] || 0) + n; S.tx.unshift({ t: S.t, n, cat, label }); if (S.tx.length > 120) S.tx.length = 120; this.emit('money', n);
  },
  can(n) { return this.S.money >= n; },
  borrow(amount) { const S = this.S; if (S.loan || amount > this.loanMax()) return false; S.loan = { left: Math.round(amount * 1.12), day: Math.ceil(amount * 1.12 / 20) }; this.pay(amount, 'Prêt', `Prêt accordé sur 20 jours`); return true; },
  loanMax() { return Math.round((5000 + this.S.rep * 5000) / 1000) * 1000; },
  repay() { const S = this.S; if (!S.loan || !this.can(S.loan.left)) return false; this.pay(-S.loan.left, 'Prêt', 'Remboursement anticipé'); S.loan = null; return true; },
  orderCost(cart) { let c = 0, n = 0; for (const k in cart) { c += cart[k] * PRODUCTS[k].price * PRODUCTS[k].unit; n += cart[k]; } return { goods: Math.round(c), fee: n ? 60 + n * 10 : 0, n }; },
  order(cart) {
    const S = this.S, c = this.orderCost(cart); if (!c.n || !this.can(c.goods + c.fee)) return false;
    this.pay(-(c.goods + c.fee), 'Achats', `Commande de ${c.n} caisse${c.n > 1 ? 's' : ''}`);
    const h = hourOf(S.t); let eta = S.t + rnd(120, 200); const eh = hourOf(eta); if (eh > 20 || eh < 7) eta = (dayOf(S.t) + (h > 7 ? 1 : 0)) * 1440 + 7.5 * 60 + rnd(40);
    S.orders.push({ id: S.nextId++, cart: { ...cart }, eta, st: 'route' }); return true;
  },
  buyDirect(k, n) { const p = Math.round(PRODUCTS[k].price * PRODUCTS[k].unit * .88) * n; if (!this.can(p)) return false; this.pay(-p, 'Achats', `${n} × ${PRODUCTS[k].name} au magasin`); return true; },
  buyVehicle(k) { const S = this.S, d = VEHICLES[k], p = VEH_SPOTS.find(q => !S.veh.some(v => Math.hypot(v.x - q.x, v.z - q.z) < 3.4)); if (!p || !this.can(d.price)) return false; this.pay(-d.price, 'Véhicules', d.name); S.veh.push({ id: S.nextId++, k, x: p.x, z: p.z, ry: p.ry, fuel: d.tank * .6, hp: 100, cargo: {} }); this.emit('veh'); return true; },
  sellVehicle(id) { const S = this.S, v = S.veh.find(q => q.id === id); if (!v || S.veh.length < 2 || this.driving === id || Object.keys(v.cargo).length) return false; this.pay(VEHICLES[v.k].price * .5 * (.5 + v.hp / 200), 'Véhicules', `Vente : ${VEHICLES[v.k].name}`); S.veh = S.veh.filter(q => q !== v); this.emit('veh'); return true; },
  stepOrders(dt) {
    const S = this.S, bad = S.weather.k === 'tempete' || this.snowAvg() > .72;
    for (const o of S.orders) {
      if (o.st === 'route') { if (bad) { o.late = 1; o.eta += dt; } if (S.t >= o.eta) { o.st = 'arrive'; o.x = -210; o.z = 42; o.u = 0; } }
      else if (o.st === 'arrive') { if ((o.u += dt * 9) >= 260) { o.st = 'decharge'; o.w = 12; this.note('Livraison arrivée : range les caisses dans la réserve.', 'box'); for (const k in o.cart) for (let i = 0; i < o.cart[k]; i++) this.dropCrate(k); } }
      else if (o.st === 'decharge') { if ((o.w -= dt) <= 0) { o.st = 'part'; o.u = 0; } }
      else if (o.st === 'part') { if ((o.u += dt * 9) > 260) o.done = 1; }
    }
    if (S.orders.some(o => o.done)) S.orders = S.orders.filter(o => !o.done);
  },
  dropCrate(k) { const S = this.S, n = S.crates.length; S.crates.push({ id: S.nextId++, k, x: -16.4 + (n % 5) * .72, z: 13.4 + Math.floor((n % 15) / 5) * .72, y: Math.floor(n / 15) * .5 }); },
  storeCrate(k) { this.S.stock[k] += PRODUCTS[k].unit; this.S.st.crates++; this.emit('stock'); },
  need(map) { for (const k in map) if ((this.S.stock[k] || 0) < map[k]) return k; return null; },
  use(map) { if (!map) return true; if (this.need(map)) return false; for (const k in map) this.S.stock[k] -= map[k]; this.emit('stock'); return true; },
  canBuild(k) {
    const S = this.S, b = BUILDS[k]; if (S.built[k]) return 'Déjà construit'; if (S.projects.some(p => p.k === k)) return 'Chantier en cours';
    if (b.req && !S.built[b.req]) return `Nécessite : ${BUILDS[b.req].name}`; if (b.rep && S.rep < b.rep) return `Réputation ${String(b.rep).replace('.', ',')} requise`;
    if (S.stock.materiaux < b.mat) return `Il faut ${b.mat} matériaux (stock : ${S.stock.materiaux})`; if (!this.can(b.price)) return 'Fonds insuffisants'; return null;
  },
  build(k) { if (this.canBuild(k)) return false; const b = BUILDS[k]; this.pay(-b.price, 'Travaux', b.name); this.S.stock.materiaux -= b.mat; this.S.projects.push({ k, end: this.S.t + b.days * 1440 }); return true; },
  stepProjects() {
    const S = this.S; for (const p of S.projects) if (S.t >= p.end) {
      p.done = 1; S.built[p.k] = 1; const id = BUILDS[p.k].room;
      if (id) { const r = S.rooms[id]; r.open = true; r.st = 'libre'; r.furn = defaultFurniture(id); if (ROOMS[id].type !== 'std') { r.floor = 'pin'; r.wall = 'lambris'; } for (const c in r.d) r.d[c] = 0; }
      this.note(`Chantier terminé : ${BUILDS[p.k].name}.`, 'hammer'); this.relayout();
    }
    if (S.projects.some(p => p.done)) S.projects = S.projects.filter(p => !p.done);
  },
  closeDay(d) {                             // factures et bilan à minuit
    const S = this.S, el = Math.round(S.power.kwh * 1.6), wa = Math.round(S.power.water * .06);
    if (el) this.pay(-el, 'Électricité', `Électricité : ${Math.round(S.power.kwh)} kWh`); if (wa) this.pay(-wa, 'Eau', `Eau : ${Math.round(S.power.water)} L`);
    S.power.kwh = 0; S.power.water = 0;
    let w = 0; for (const s of S.staff) w += s.wage; if (w) this.pay(-w, 'Salaires', `${S.staff.length} salaire${S.staff.length > 1 ? 's' : ''}`);
    if (S.loan) { const n = Math.min(S.loan.day, S.loan.left); this.pay(-n, 'Prêt', 'Échéance du prêt'); S.loan.left -= n; if (S.loan.left <= 0) { S.loan = null; this.note('Prêt entièrement remboursé.', 'bank'); } }
    this.pay(-60, 'Entretien', 'Taxes et assurances');
    let inc = 0, out = 0; for (const k in S.today) if (k !== 'Prêt') S.today[k] > 0 ? inc += S.today[k] : out += S.today[k];
    const open = Object.values(S.rooms).filter(r => r.open), occ = open.filter(r => r.guest).length / open.length;
    S.days.push({ d, inc, out, occ, rep: S.rep, cats: S.today, money: S.money }); if (S.days.length > 60) S.days.shift(); S.today = {};
    if ((d + 1) % DAYS_PER_SEASON === 0) { const l = S.days.slice(-DAYS_PER_SEASON); S.months.push({ m: Math.floor(d / DAYS_PER_SEASON), inc: l.reduce((a, b) => a + b.inc, 0), out: l.reduce((a, b) => a + b.out, 0), occ: l.reduce((a, b) => a + b.occ, 0) / l.length }); this.note('Le bilan mensuel est disponible dans Banque.', 'bank'); }
    this.note(`Bilan du jour : ${inc - -out >= 0 ? '+' : ''}${inc + out} kr.`, 'bank');
    if (S.money < 0) this.note('Compte à découvert : 5 % d’agios par jour.', 'bank'), this.pay(S.money * .05, 'Prêt', 'Agios');
  },
};
