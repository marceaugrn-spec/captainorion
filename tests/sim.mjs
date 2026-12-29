// Test de la simulation sans affichage : un « joueur automatique » gère le motel pendant N jours.
import { Game } from '../js/sim/game.js'; import { dayOf, hourOf } from '../js/sim/state.js'; import { BUILDS, CLEAN } from '../js/data.js';
import assert from 'node:assert';
const days = +process.argv[2] || 40, runs = +process.argv[3] || 2, verbose = process.argv[4];
for (let R = 0; R < runs; R++) {
  const g = new Game(), S = g.S, notes = {}; g.on('note', t => { const k = t.replace(/[0-9]+|^\S+ \S+ /g, '#'); notes[k] = (notes[k] || 0) + 1; }); let t0 = performance.now(), maxStep = 0, five = 0, stars = [0, 0, 0, 0, 0, 0]; g.on('review', s => stars[s]++);
  const bot = () => { // joueur moyen : accueille, nettoie, commande, construit
    const h = hourOf(S.t); if (h < 7 || h > 22) return; const f = g.front();
    if (f && !S.staff.some(s => s.role === 'reception' && s.st !== 'off')) { if (f.q === 'out') g.checkOut(f, 'adam'); else { const r = g.roomsFor(f).sort((a, b) => g.dirt(a) - g.dirt(b)); r.length ? g.checkIn(f, r[0], 'adam') : g.refuse(f); } }
    if (Math.random() < .12) for (const id in S.rooms) if (S.rooms[id].open && !S.rooms[id].guest) { const k = Object.keys(CLEAN).find(k => S.rooms[id].d[k] > .02); if (k) { g.cleanTask(id, k, 'adam'); break; } }
    for (const id in S.rooms) { const r = S.rooms[id]; if (r.open && Math.random() < .01 && S.stock.pieces) { if (!r.radOk) g.fix(id, 'rad'); else if (!r.plumb) g.fix(id, 'plumb'); } }
    for (const b of S.res) if (b.st === 'demande') g.answer(b.id, true);
    if (Math.random() < .02 && S.crates.length) { g.storeCrate(S.crates.pop().k); } if (Math.random() < .03) g.sweep(Math.random() * 40 - 20, 14 + Math.random() * 24, 3, .6);
    if (!S.orders.length && Math.random() < .02) { const c = {}; for (const [k, m] of [['draps', 5], ['serviettes', 14], ['menage', 14], ['savon', 10], ['pieces', 2], ['chocolat', 12], ['eau', 8], ['bois', 25]]) if (S.stock[k] < m) c[k] = 1; if (S.built.restaurant) for (const [k, m] of [['farine', 20], ['oeufs', 20], ['legumes', 25], ['viande', 14], ['baies', 8]]) if (S.stock[k] < m) c[k] = 1; if (S.stock.materiaux < 35 && S.money > 5000) c.materiaux = 2; if (Object.keys(c).length) g.order(c); }
    if (Math.random() < .01) for (const k in BUILDS) if (S.money > BUILDS[k].price * 1.35 + 1500 && !g.canBuild(k)) { g.build(k); break; }
    if (Math.random() < .01) for (const r of ['menage', 'reception', 'entretien', 'technique', 'cuisine', 'service', 'menage', 'mecano']) { const n = S.staff.filter(s => s.role === r).length; if (n < (r === 'menage' && S.built.ch106 ? 2 : 1) && S.money > 4000 + S.staff.length * 1500) { const c = S.pool.find(c => c.role === r); if (c && g.hire(c)) break; } }
    if (S.built.groupe && S.power.cut && !S.power.gen && S.stock.gasoil > 0) S.power.gen = 1;
  };
  for (let d = 0; d < days; d++) {
    for (let i = 0; i < 1440 * 4; i++) { const a = performance.now(); g.step(.25); maxStep = Math.max(maxStep, performance.now() - a); if (i % 4 === 0) bot(); }
    assert(Number.isFinite(S.money) && Number.isFinite(S.rep) && S.rep >= 1 && S.rep <= 5); for (const k in S.stock) assert(S.stock[k] >= 0, 'stock négatif ' + k);
    for (const id in S.rooms) { const r = S.rooms[id]; assert(Number.isFinite(r.temp)); if (r.guest) assert(S.guests.some(x => x.id === r.guest && x.room === id), 'chambre fantôme ' + id); }
    for (const x of S.guests) assert(Number.isFinite(x.x) && Number.isFinite(x.z)); JSON.parse(JSON.stringify(S));
    if (d === 6) S.found.lac = 1, S.found.village = 1; if (d === 14) { S.exc.on = 1; S.found.station = S.found.meteo = S.found.sommet = S.found.arche = 1; }
    if (d === 20 && S.veh.length < 2) S.veh.push({ id: S.nextId++, k: 'motoneige', x: -18, z: 30, ry: 0, fuel: 9, hp: 60, cargo: {} });
    if (verbose || d % 10 === 9 || d === days - 1) console.log(`j${d + 1} ${S.money} kr rep ${S.rep.toFixed(2)} clients ${S.st.guests} repas ${S.st.meals} équipe ${S.staff.length} chantiers ${Object.keys(S.built).length} étape ${S.story} neige ${g.snowAvg().toFixed(2)} présents ${S.guests.length} dem/j ${g.demand().toFixed(1)}`);
  }
  console.log('avis', stars.slice(1).join('/'), 'ms/jour', ((performance.now() - t0) / days).toFixed(0), 'pas max', maxStep.toFixed(1), 'save Ko', (JSON.stringify(S).length / 1024).toFixed(0)); if (verbose) console.log(notes, S.reviews.slice(0, 12).map(r => r.stars + ' ' + r.txt));
}
