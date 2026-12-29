// Objectifs, succès, événements, messages.
import { BUILDS, PLACES, WEATHER, SEASONS } from '../data.js';
import { rnd, irnd, pick, clamp, dayOf, hourOf, seasonOf, wpick, dayName } from './state.js';
const cnt = (g, ids) => ids.filter(k => g.S.built[k]).length;
export const STORY = [
  { t: 'Nettoie la chambre 102', h: 'Entre dans la 102 et utilise les boutons de nettoyage.', c: g => g.dirt('102') < .05 || g.S.st.clean >= 8, r: 300 },
  { t: 'Répare la clim de la 102', h: 'Le boîtier est au mur, près de la fenêtre.', c: g => g.S.rooms['102'].acOk, r: 250 },
  { t: 'Accueille ton premier client', h: 'Passe derrière le comptoir quand il attend.', c: g => g.S.st.guests >= 1, r: 300 },
  { t: 'Déblaie le sable du parking', h: 'Prends la pelle à gauche de la grande porte.', c: g => g.S.st.sand >= 12, r: 250, p: g => [g.S.st.sand, 12] },
  { t: 'Range 2 caisses dans la réserve', h: 'Commande sur le téléphone ou achète au souk du ksar.', c: g => g.S.st.crates >= 2, r: 300, p: g => [g.S.st.crates, 2] },
  { t: 'Rénove la chambre 103', h: 'Téléphone, puis Travaux.', c: g => g.S.built.ch103, r: 500 },
  { t: 'Accueille 5 clients', c: g => g.S.st.guests >= 5, r: 600, p: g => [g.S.st.guests, 5] },
  { t: 'Embauche ton premier employé', h: 'Téléphone, puis Personnel.', c: g => g.S.staff.length > 0, r: 500 },
  { t: "Découvre l'oasis Aïn Zahra", h: "Prends le pick-up et suis la piste au nord-est.", c: g => g.S.found.oasis, r: 700 },
  { t: 'Rénove 5 chambres', c: g => 2 + cnt(g, ['ch103', 'ch104', 'ch105', 'ch106']) >= 5, r: 1500, p: g => [2 + cnt(g, ['ch103', 'ch104', 'ch105', 'ch106']), 5] },
  { t: "Ouvre La Table d'Adam", h: 'Téléphone, Travaux, Restaurant.', c: g => g.S.built.restaurant, r: 2000 },
  { t: 'Sers 15 repas', c: g => g.S.st.meals >= 15, r: 1500, p: g => [g.S.st.meals, 15] },
  { t: 'Atteins 3 étoiles', c: g => g.S.rep >= 3, r: 2500, p: g => [g.S.rep.toFixed(1), 3] },
  { t: 'Achète un second véhicule', h: 'À la station-service ou au téléphone.', c: g => g.S.veh.length >= 2, r: 1500 },
  { t: 'Installe une tente khaïma', c: g => g.S.built.T1, r: 2500 },
  { t: 'Lance les excursions', h: 'Découvre 2 lieux, puis active-les dans Statistiques.', c: g => g.S.st.exc >= 3, r: 2500, p: g => [g.S.st.exc, 3] },
  { t: 'Emploie 5 personnes', c: g => g.S.staff.length >= 5, r: 3000, p: g => [g.S.staff.length, 5] },
  { t: 'Construis le hammam', c: g => g.S.built.hammam, r: 4000 },
  { t: 'Ouvre les deux suites', c: g => g.S.built.ch107 && g.S.built.ch108, r: 5000 },
  { t: 'Accueille 60 clients', c: g => g.S.st.guests >= 60, r: 5000, p: g => [g.S.st.guests, 60] },
  { t: 'Construis la piscine', c: g => g.S.built.piscine, r: 6000 },
  { t: 'Explore tous les lieux', c: g => Object.keys(g.S.found).length >= Object.keys(PLACES).length, r: 4000, p: g => [Object.keys(g.S.found).length, 6] },
  { t: 'Atteins 4 étoiles', c: g => g.S.rep >= 4, r: 8000, p: g => [g.S.rep.toFixed(1), 4] },
  { t: 'Installe les 4 tentes', c: g => cnt(g, ['T1', 'T2', 'T3', 'T4']) >= 4, r: 8000, p: g => [cnt(g, ['T1', 'T2', 'T3', 'T4']), 4] },
  { t: 'Encaisse 300 000 DH au total', c: g => g.S.st.earn >= 3e5, r: 15000, p: g => [Math.round(g.S.st.earn / 1000) + 'k', '300k'] },
  { t: 'Achève tous les travaux', c: g => Object.keys(BUILDS).every(k => g.S.built[k]), r: 20000, p: g => [Object.keys(BUILDS).filter(k => g.S.built[k]).length, Object.keys(BUILDS).length] },
  { t: 'Dar Adam, palace du désert : 4,8 étoiles', c: g => g.S.rep >= 4.8, r: 50000, p: g => [g.S.rep.toFixed(1), 4.8] },
];
const DAILY = [['clean', 8, 'Fais 8 tâches de ménage toi-même', 220], ['sand', 15, 'Déblaie 15 m³ de sable', 200], ['guests', 2, 'Enregistre 2 arrivées', 260], ['crates', 3, 'Fais ranger 3 caisses', 200], ['dates', 2, 'Récolte 2 régimes de dattes', 240], ['fish', 2, 'Pêche 2 barbeaux à l’oasis', 280], ['photos', 2, 'Photographie 2 animaux', 260], ['served', 2, 'Réponds à 2 demandes de clients', 240], ['tea', 2, 'Offre 2 thés à la menthe', 180]];
const WEEKLY = [['guests', 12, 'Accueille 12 clients cette semaine', 1800], ['meals', 30, 'Sers 30 repas cette semaine', 2000], ['five', 4, 'Obtiens 4 avis cinq étoiles', 2200], ['earn', 15000, 'Encaisse 15 000 DH cette semaine', 2000], ['km', 12, 'Parcours 12 km en véhicule', 1500]];
export const ACH = {
  premier: ['Marhba bik', 'Accueillir un premier client', g => g.S.st.guests >= 1], cent: ['Cent sourires', 'Accueillir 100 clients', g => g.S.st.guests >= 100], cinq: ['Cinq étoiles', 'Recevoir un avis 5 étoiles', g => g.S.st.five >= 1], vingt: ['On en parle', 'Recevoir 25 avis 5 étoiles', g => g.S.st.five >= 25],
  pelle: ['Maître des dunes', 'Déblayer 300 m³ de sable', g => g.S.st.sand >= 300], fee: ['Doigts de fée', 'Faire 100 tâches de ménage', g => g.S.st.clean >= 100], chef: ['Chef Adam', 'Servir 200 repas', g => g.S.st.meals >= 200], the: ['Rituel du thé', 'Offrir 20 thés', g => g.S.st.tea >= 20],
  route: ['Sur la piste', 'Parcourir 50 km', g => g.S.st.km >= 50], carte: ['Explorateur', 'Découvrir tous les lieux', g => Object.keys(g.S.found).length >= 6], faune: ['Naturaliste', 'Compléter le carnet animalier', g => Object.keys(g.S.journal).length >= 6], peche: ['Patience', 'Pêcher 15 poissons', g => g.S.st.fish >= 15],
  equipe: ['Une vraie équipe', 'Employer 8 personnes', g => g.S.staff.length >= 8], saison: ['Quatre saisons', 'Tenir une année entière', g => dayOf(g.S.t) >= 40], riche: ['Caisse pleine', 'Avoir 100 000 DH', g => g.S.money >= 1e5], palace: ['Palace', 'Atteindre 4,8 étoiles', g => g.S.rep >= 4.8],
};
export const Goals = {
  note(t, icon = 'bell') { this.emit('note', t, icon); },
  msg(from, text, act) { const S = this.S; S.msgs.unshift({ id: S.nextId++, t: S.t, from, text, act, read: 0 }); if (S.msgs.length > 40) S.msgs.length = 40; this.emit('msg', from, text); },
  newDaily() { const S = this.S, l = DAILY.filter(d => !(d[0] === 'fish' || d[0] === 'dates') || S.found.oasis), d = pick(l); S.daily = { k: d[0], n: d[1], t: d[2], r: d[3], s: S.st[d[0]], done: 0 }; },
  newWeekly() { const S = this.S, l = WEEKLY.filter(d => d[0] !== 'meals' || S.built.restaurant), d = pick(l); S.weekly = { k: d[0], n: d[1], t: d[2], r: d[3], s: S.st[d[0]], done: 0, end: (Math.floor(dayOf(S.t) / 7) + 1) * 7 }; },
  stepGoals() {
    const S = this.S, s = STORY[S.story]; if (s && s.c(this)) { S.story++; this.pay(s.r, 'Objectifs', s.t); this.emit('goal', s.t, s.r); }
    for (const o of [S.daily, S.weekly]) if (o && !o.done && S.st[o.k] - o.s >= o.n) { o.done = 1; this.pay(o.r, 'Objectifs', o.t); this.emit('goal', o.t, o.r); }
    for (const k in ACH) if (!S.ach[k] && ACH[k][2](this)) { S.ach[k] = S.t; this.emit('ach', ACH[k][0]); }
  },
  morning(d) {
    const S = this.S; this.newDaily(); if (d % 7 === 0 || !S.weekly) this.newWeekly(); this.refreshPool(); if (S.event && d > S.event.d1) S.event = null;
    if (d % 10 === 0 && d) this.note(`${seasonOf(S.t).name} : nouvelle saison sur l'Atlas.`, 'sun');
    if (!S.event && d > 1 && Math.random() < .42) {
      const k = wpick(['groupe', 'vip', 'panne', 'festival', 'vacances', 'inspection', 'tempete', 'gnawa'], x => ({ groupe: 1.4, vip: S.rep >= 3 ? 1.2 : 0, panne: 1, festival: 1, vacances: 1, inspection: 1, tempete: .8, gnawa: 1 })[x]);
      const E = { groupe: ['Un groupe de randonneurs arrive demain', 1, 0], vip: ['Une cliente VIP a entendu parler de Dar Adam', 1, 0], panne: ['Délestage : coupure de courant prévue cet après-midi', 1, 0], festival: ['Festival des dattes au ksar : forte affluence', 1.6, 2], vacances: ['Vacances scolaires : les familles voyagent', 1.45, 3], inspection: ["Visite d'inspection de l'office du tourisme demain à 11 h", 1, 1], tempete: ['Alerte météo : tempête de sable en approche', .7, 0], gnawa: ['Nuit gnawa dans le patio ce soir', 1.25, 0] }[k];
      S.event = { k, t: E[0], dem: E[1], d0: d, d1: d + E[2] }; this.msg('Office du tourisme', E[0] + '.'); this.note(E[0] + '.', 'star');
      if (k === 'groupe') for (let i = 0; i < 3; i++) this.request('tel', { prof: 'aventure', d0: d + 1 }); if (k === 'vip') this.request('tel', { prof: 'vip', d0: d + 1 });
      if (k === 'panne') S.event.at = d * 1440 + rnd(14, 17) * 60; if (k === 'inspection') S.event.at = (d + 1) * 1440 + 11 * 60; if (k === 'tempete') S.weather.next.unshift({ k: 'tempete', h: rnd(4, 9) }); if (k === 'gnawa') S.event.at = d * 1440 + 20 * 60;
    }
  },
  stepEvents() {
    const S = this.S, e = S.event; if (!e || !e.at || e.fired || S.t < e.at) return; e.fired = 1;
    if (e.k === 'panne') { S.power.cut = rnd(150, 300); this.note(S.built.groupe ? 'Coupure ! Démarre le groupe électrogène.' : 'Coupure de courant dans toute la vallée.', 'bolt'); }
    if (e.k === 'gnawa') { for (const g of S.guests) if (g.room) this.mood(g, 5, 'calme'); this.emit('gnawa'); }
    if (e.k === 'inspection') { const o = Object.keys(S.rooms).filter(id => S.rooms[id].open), sc = o.reduce((a, id) => a + this.cleanScore(id) * .5 + this.comfort(id) / 200 + (S.rooms[id].acOk && S.rooms[id].plumb ? 0 : -.2), 0) / o.length - this.sandAvg() * .25; const ok = sc > .62; S.rep = clamp(S.rep + (ok ? .15 : -.12), 1, 5); this.pay(ok ? 1200 : -600, 'Objectifs', ok ? 'Prime de qualité' : 'Amende d’hygiène'); this.msg('Office du tourisme', ok ? `Inspection réussie (${Math.round(sc * 100)} %). Prime de 1 200 DH.` : `Inspection ratée (${Math.round(sc * 100)} %). Propreté, sable ou pannes à revoir.`); }
  },
  stepWeather(dt) {
    const S = this.S, w = S.weather, gen = () => { const si = SEASONS.indexOf(seasonOf(S.t)); return { k: wpick(Object.keys(WEATHER), k => WEATHER[k].w[si]), h: 0 }; };
    while (w.next.length < 6) { const n = gen(); n.h = n.k === 'tempete' ? rnd(3, 7) : n.k === 'pluie' ? rnd(1.5, 4) : rnd(5, 13); w.next.push(n); }
    if (S.t >= w.until) { const n = w.next.shift(); w.k = n.k; w.until = S.t + n.h * 60; this.emit('weather', w.k); if (n.k === 'tempete') this.note('Tempête de sable ! Livraisons et arrivées suspendues.', 'storm'); }
  },
};
