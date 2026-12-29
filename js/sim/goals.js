// Objectifs, succès, événements, messages.
import { BUILDS, PLACES, WEATHER, SEASONS } from '../data.js';
import { rnd, irnd, pick, clamp, dayOf, hourOf, seasonOf, wpick, dayName, aurora, nightOf } from './state.js';
const cnt = (g, ids) => ids.filter(k => g.S.built[k]).length;
export const STORY = [
  { t: 'Nettoie la chambre 102', h: 'Entre dans la 102 et utilise les boutons de nettoyage.', c: g => g.dirt('102') < .05 || g.S.st.clean >= 8, r: 300 },
  { t: 'Répare le radiateur de la 102', h: 'Il est contre le mur du fond. Sans lui, la chambre gèle.', c: g => g.S.rooms['102'].radOk, r: 250 },
  { t: 'Accueille ton premier client', h: 'Passe derrière le comptoir quand il attend.', c: g => g.S.st.guests >= 1, r: 300 },
  { t: 'Déneige le parking', h: 'Prends la pelle à gauche de la grande porte.', c: g => g.S.st.snow >= 12, r: 250, p: g => [g.S.st.snow, 12] },
  { t: 'Range 2 caisses dans la réserve', h: 'Commande sur le téléphone ou achète au magasin du village.', c: g => g.S.st.crates >= 2, r: 300, p: g => [g.S.st.crates, 2] },
  { t: 'Rénove la chambre 103', h: 'Téléphone, puis Travaux.', c: g => g.S.built.ch103, r: 500 },
  { t: 'Accueille 5 clients', c: g => g.S.st.guests >= 5, r: 600, p: g => [g.S.st.guests, 5] },
  { t: 'Embauche ton premier employé', h: 'Téléphone, puis Personnel.', c: g => g.S.staff.length > 0, r: 500 },
  { t: 'Découvre le lac gelé de Nilas', h: 'Prends le pick-up et suis la piste au nord-est.', c: g => g.S.found.lac, r: 700 },
  { t: 'Rénove 5 chambres', c: g => 2 + cnt(g, ['ch103', 'ch104', 'ch105', 'ch106']) >= 5, r: 1500, p: g => [2 + cnt(g, ['ch103', 'ch104', 'ch105', 'ch106']), 5] },
  { t: "Ouvre La Table d'Adam", h: 'Téléphone, Travaux, Restaurant.', c: g => g.S.built.restaurant, r: 2000 },
  { t: 'Sers 15 repas', c: g => g.S.st.meals >= 15, r: 1500, p: g => [g.S.st.meals, 15] },
  { t: 'Atteins 3 étoiles', c: g => g.S.rep >= 3, r: 2500, p: g => [g.S.rep.toFixed(1), 3] },
  { t: 'Achète un second véhicule', h: 'À la station-service ou au téléphone.', c: g => g.S.veh.length >= 2, r: 1500 },
  { t: 'Construis un premier chalet', c: g => g.S.built.C1, r: 2500 },
  { t: 'Lance les excursions', h: 'Découvre 2 lieux, puis active-les dans Statistiques.', c: g => g.S.st.exc >= 3, r: 2500, p: g => [g.S.st.exc, 3] },
  { t: 'Emploie 5 personnes', c: g => g.S.staff.length >= 5, r: 3000, p: g => [g.S.staff.length, 5] },
  { t: 'Construis le sauna', c: g => g.S.built.sauna, r: 4000 },
  { t: 'Ouvre les deux suites', c: g => g.S.built.ch107 && g.S.built.ch108, r: 5000 },
  { t: 'Accueille 60 clients', c: g => g.S.st.guests >= 60, r: 5000, p: g => [g.S.st.guests, 60] },
  { t: 'Construis le bain nordique', c: g => g.S.built.nordique, r: 6000 },
  { t: 'Explore tous les lieux', c: g => Object.keys(g.S.found).length >= Object.keys(PLACES).length, r: 4000, p: g => [Object.keys(g.S.found).length, 6] },
  { t: 'Atteins 4 étoiles', c: g => g.S.rep >= 4, r: 8000, p: g => [g.S.rep.toFixed(1), 4] },
  { t: 'Construis les 4 chalets', c: g => cnt(g, ['C1', 'C2', 'C3', 'C4']) >= 4, r: 8000, p: g => [cnt(g, ['C1', 'C2', 'C3', 'C4']), 4] },
  { t: 'Encaisse 300 000 kr au total', c: g => g.S.st.earn >= 3e5, r: 15000, p: g => [Math.round(g.S.st.earn / 1000) + 'k', '300k'] },
  { t: 'Achève tous les travaux', c: g => Object.keys(BUILDS).every(k => g.S.built[k]), r: 20000, p: g => [Object.keys(BUILDS).filter(k => g.S.built[k]).length, Object.keys(BUILDS).length] },
  { t: 'Le Motel d’Adam, palace des neiges : 4,8 étoiles', c: g => g.S.rep >= 4.8, r: 50000, p: g => [g.S.rep.toFixed(1), 4.8] },
];
const DAILY = [['clean', 8, 'Fais 8 tâches de ménage toi-même', 220], ['snow', 15, 'Déneige 15 m³', 200], ['guests', 2, 'Enregistre 2 arrivées', 260], ['crates', 3, 'Fais ranger 3 caisses', 200], ['wood', 2, 'Coupe 2 fois du bois mort', 240], ['fish', 2, 'Pêche 2 ombles sur le lac', 280], ['photos', 2, 'Photographie 2 animaux', 260], ['served', 2, 'Réponds à 2 demandes de clients', 240], ['mug', 2, 'Offre 2 chocolats chauds', 180]];
const WEEKLY = [['guests', 12, 'Accueille 12 clients cette semaine', 1800], ['meals', 30, 'Sers 30 repas cette semaine', 2000], ['five', 4, 'Obtiens 4 avis cinq étoiles', 2200], ['earn', 15000, 'Encaisse 15 000 kr cette semaine', 2000], ['km', 12, 'Parcours 12 km en véhicule', 1500]];
export const ACH = {
  premier: ['Bienvenue', 'Accueillir un premier client', g => g.S.st.guests >= 1], cent: ['Cent sourires', 'Accueillir 100 clients', g => g.S.st.guests >= 100], cinq: ['Cinq étoiles', 'Recevoir un avis 5 étoiles', g => g.S.st.five >= 1], vingt: ['On en parle', 'Recevoir 25 avis 5 étoiles', g => g.S.st.five >= 25],
  pelle: ['Maître des congères', 'Déblayer 300 m³ de neige', g => g.S.st.snow >= 300], fee: ['Doigts de fée', 'Faire 100 tâches de ménage', g => g.S.st.clean >= 100], chef: ['Chef Adam', 'Servir 200 repas', g => g.S.st.meals >= 200], chocolat: ['Chocolat chaud', 'Offrir 20 chocolats chauds', g => g.S.st.mug >= 20],
  route: ['Sur la piste', 'Parcourir 50 km', g => g.S.st.km >= 50], carte: ['Explorateur', 'Découvrir tous les lieux', g => Object.keys(g.S.found).length >= 6], faune: ['Naturaliste', 'Compléter le carnet animalier', g => Object.keys(g.S.journal).length >= 6], peche: ['Patience', 'Pêcher 15 poissons', g => g.S.st.fish >= 15],
  equipe: ['Une vraie équipe', 'Employer 8 personnes', g => g.S.staff.length >= 8], saison: ['Quatre saisons', 'Tenir une année entière', g => dayOf(g.S.t) >= 40], riche: ['Caisse pleine', 'Avoir 100 000 kr', g => g.S.money >= 1e5], palace: ['Palace', 'Atteindre 4,8 étoiles', g => g.S.rep >= 4.8],
};
export const Goals = {
  note(t, icon = 'bell') { this.emit('note', t, icon); },
  msg(from, text, act) { const S = this.S; S.msgs.unshift({ id: S.nextId++, t: S.t, from, text, act, read: 0 }); if (S.msgs.length > 40) S.msgs.length = 40; this.emit('msg', from, text); },
  newDaily() { const S = this.S, l = DAILY.filter(d => d[0] !== 'fish' || S.found.lac), d = pick(l); S.daily = { k: d[0], n: d[1], t: d[2], r: d[3], s: S.st[d[0]], done: 0 }; },
  newWeekly() { const S = this.S, l = WEEKLY.filter(d => d[0] !== 'meals' || S.built.restaurant), d = pick(l); S.weekly = { k: d[0], n: d[1], t: d[2], r: d[3], s: S.st[d[0]], done: 0, end: (Math.floor(dayOf(S.t) / 7) + 1) * 7 }; },
  stepGoals() {
    const S = this.S, s = STORY[S.story]; if (s && s.c(this)) { S.story++; this.pay(s.r, 'Objectifs', s.t); this.emit('goal', s.t, s.r); }
    for (const o of [S.daily, S.weekly]) if (o && !o.done && S.st[o.k] - o.s >= o.n) { o.done = 1; this.pay(o.r, 'Objectifs', o.t); this.emit('goal', o.t, o.r); }
    for (const k in ACH) if (!S.ach[k] && ACH[k][2](this)) { S.ach[k] = S.t; this.emit('ach', ACH[k][0]); }
  },
  morning(d) {
    const S = this.S; this.newDaily(); if (d % 7 === 0 || !S.weekly) this.newWeekly(); this.refreshPool(); if (S.event && d > S.event.d1) S.event = null;
    if (d % 10 === 0 && d) this.note(`${seasonOf(S.t).name} : nouvelle saison au motel.`, 'sun');
    if (!S.event && d > 1 && Math.random() < .42) {
      const k = wpick(['groupe', 'vip', 'panne', 'festival', 'vacances', 'inspection', 'tempete', 'veillee'], x => ({ groupe: 1.4, vip: S.rep >= 3 ? 1.2 : 0, panne: 1, festival: 1, vacances: 1, inspection: 1, tempete: .8, veillee: 1 })[x]);
      const E = { groupe: ['Un groupe de randonneurs arrive demain', 1, 0], vip: ['Une cliente VIP a entendu parler du motel', 1, 0], panne: ['Lignes givrées : coupure de courant probable cet après-midi', 1, 0], festival: ['Festival des lumières au village : forte affluence', 1.6, 2], vacances: ['Vacances scolaires : les familles voyagent', 1.45, 3], inspection: ["Visite d'inspection de l'office du tourisme demain à 11 h", 1, 1], tempete: ['Alerte météo : blizzard en approche', .7, 0], veillee: ['Veillée au coin du feu dans la cour ce soir', 1.25, 0] }[k];
      S.event = { k, t: E[0], dem: E[1], d0: d, d1: d + E[2] }; this.msg('Office du tourisme', E[0] + '.'); this.note(E[0] + '.', 'star');
      if (k === 'groupe') for (let i = 0; i < 3; i++) this.request('tel', { prof: 'aventure', d0: d + 1 }); if (k === 'vip') this.request('tel', { prof: 'vip', d0: d + 1 });
      if (k === 'panne') S.event.at = d * 1440 + rnd(14, 17) * 60; if (k === 'inspection') S.event.at = (d + 1) * 1440 + 11 * 60; if (k === 'tempete') S.weather.next.unshift({ k: 'tempete', h: rnd(4, 9) }); if (k === 'veillee') S.event.at = d * 1440 + 20 * 60;
    }
  },
  stepAurora() {                              // une belle aurore réjouit tous les clients présents
    const S = this.S, d = nightOf(S.t); if (S.flags.aur === d || aurora(S) < .4) return; S.flags.aur = d; this.note('Aurore boréale au-dessus du motel ! Lève les yeux.', 'star'); for (const g of S.guests) if (g.room) this.mood(g, 5, 'aurore'); this.emit('aurora');
  },
  stepEvents() {
    this.stepAurora(); const S = this.S, e = S.event; if (!e || !e.at || e.fired || S.t < e.at) return; e.fired = 1;
    if (e.k === 'panne') { S.power.cut = rnd(150, 300); this.note(S.built.groupe ? 'Coupure ! Démarre le groupe électrogène.' : 'Coupure de courant : les chambres vont refroidir.', 'bolt'); }
    if (e.k === 'veillee') { for (const g of S.guests) if (g.room) this.mood(g, 5, 'calme'); this.emit('veillee'); }
    if (e.k === 'inspection') { const o = Object.keys(S.rooms).filter(id => S.rooms[id].open), sc = o.reduce((a, id) => a + this.cleanScore(id) * .5 + this.comfort(id) / 200 + (S.rooms[id].radOk && S.rooms[id].plumb ? 0 : -.2), 0) / o.length - this.snowAvg() * .25; const ok = sc > .62; S.rep = clamp(S.rep + (ok ? .15 : -.12), 1, 5); this.pay(ok ? 1200 : -600, 'Objectifs', ok ? 'Prime de qualité' : 'Amende d’hygiène'); this.msg('Office du tourisme', ok ? `Inspection réussie (${Math.round(sc * 100)} %). Prime de 1 200 kr.` : `Inspection ratée (${Math.round(sc * 100)} %). Propreté, neige ou pannes à revoir.`); }
  },
  stepWeather(dt) {
    const S = this.S, w = S.weather, gen = () => { const si = SEASONS.indexOf(seasonOf(S.t)); return { k: wpick(Object.keys(WEATHER), k => WEATHER[k].w[si]), h: 0 }; };
    while (w.next.length < 6) { const n = gen(); n.h = n.k === 'tempete' ? rnd(3, 7) : n.k === 'forte' || n.k === 'brume' ? rnd(3, 7) : rnd(5, 13); w.next.push(n); }
    if (S.t >= w.until) { const n = w.next.shift(); w.k = n.k; w.until = S.t + n.h * 60; this.emit('weather', w.k); if (n.k === 'tempete') this.note('Blizzard ! Livraisons et arrivées suspendues.', 'storm'); }
  },
};
