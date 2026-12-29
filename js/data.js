// Données d'équilibrage : l'équivalent des ScriptableObjects. Aucune logique ici.
export const DAYS_PER_SEASON = 10;               // 1 saison = 1 mois de jeu
// sun = durée du jour en heures : courte en hiver, très longue en été
export const SEASONS = [
  { k: 'hiver', name: 'Hiver', day: -14, night: -26, sun: 8.6, demand: 1.1 },
  { k: 'printemps', name: 'Printemps', day: -3, night: -14, sun: 13, demand: 1.1 },
  { k: 'ete', name: 'Été', day: 8, night: -1, sun: 19.5, demand: 0.95 },
  { k: 'automne', name: 'Automne', day: -5, night: -15, sun: 10.5, demand: 1.1 },
];
// snow = neige déposée par heure, fall = densité des flocons, w = fréquence par saison
export const WEATHER = {
  clair:   { name: 'Ciel dégagé', icon: 'sun', snow: 0.0006, fall: 0, temp: -2, fog: 1, wind: .15, demand: 1, w: [5, 6, 7, 5] },
  nuages:  { name: 'Nuages', icon: 'cloud', snow: 0.001, fall: 0, temp: 2, fog: .95, wind: .25, demand: 1, w: [3, 3, 3, 3] },
  neige:   { name: 'Neige légère', icon: 'snow', snow: 0.010, fall: .5, temp: 1, fog: .7, wind: .2, demand: 1, w: [3, 2.2, .6, 2.6] },
  forte:   { name: 'Neige abondante', icon: 'flake', snow: 0.028, fall: 1, temp: 0, fog: .4, wind: .35, demand: .9, w: [1.4, .8, .1, 1] },
  vent:    { name: 'Vent et poudrerie', icon: 'wind', snow: 0.012, fall: .35, temp: -5, fog: .62, wind: .7, demand: .9, w: [1.4, 1.4, 1, 1.4] },
  brume:   { name: 'Brouillard givrant', icon: 'haze', snow: 0.003, fall: 0, temp: -1, fog: .3, wind: .1, demand: .9, w: [1, 1, 1, 1.2] },
  tempete: { name: 'Blizzard', icon: 'storm', snow: 0.05, fall: 1, temp: -9, fog: .13, wind: 1, demand: .55, w: [1, .6, .1, .8] },
};

// Produits : unit = quantité par caisse
export const PRODUCTS = {
  draps:      { name: 'Draps', cat: 'Linge', price: 24, unit: 10 },
  serviettes: { name: 'Serviettes', cat: 'Linge', price: 9, unit: 20 },
  menage:     { name: "Produits d'entretien", cat: 'Entretien', price: 8, unit: 20 },
  savon:      { name: 'Savon et accueil', cat: 'Entretien', price: 4, unit: 30 },
  chocolat:   { name: 'Cacao et lait', cat: 'Boissons', price: 6, unit: 40 },
  cafe:       { name: 'Café', cat: 'Boissons', price: 7, unit: 40 },
  eau:        { name: "Eau en bouteille", cat: 'Boissons', price: 3, unit: 48 },
  farine:     { name: 'Farine et pain', cat: 'Nourriture', price: 5, unit: 40 },
  oeufs:      { name: 'Œufs', cat: 'Nourriture', price: 2, unit: 60 },
  legumes:    { name: 'Légumes racines', cat: 'Nourriture', price: 6, unit: 40 },
  viande:     { name: 'Viande et poisson', cat: 'Nourriture', price: 20, unit: 20 },
  baies:      { name: 'Baies et sucre', cat: 'Nourriture', price: 9, unit: 30 },
  bois:       { name: 'Bûches', cat: 'Technique', price: 2.5, unit: 40 },
  materiaux:  { name: 'Matériaux', cat: 'Technique', price: 45, unit: 10 },
  pieces:     { name: 'Pièces détachées', cat: 'Technique', price: 90, unit: 5 },
  gasoil:     { name: 'Gasoil (litres)', cat: 'Technique', price: 12, unit: 40 },
};

export const RECIPES = {
  dejeuner: { name: 'Petit-déjeuner du Nord', price: 65, time: 8, needs: { farine: 1, oeufs: 2, cafe: 1 }, h: [6, 11], q: .7 },
  cafe:     { name: 'Café', price: 18, time: 3, needs: { cafe: 1 }, h: [6, 23], q: .5 },
  chocolat: { name: 'Chocolat chaud', price: 22, time: 3, needs: { chocolat: 1 }, h: [6, 23], q: .6 },
  sandwich: { name: 'Sandwich au saumon', price: 45, time: 7, needs: { farine: 1, viande: 1 }, h: [11, 23], q: .6 },
  omelette: { name: 'Omelette du trappeur', price: 48, time: 7, needs: { oeufs: 3, legumes: 1 }, h: [6, 23], q: .65 },
  soupe:    { name: 'Soupe de légumes', price: 35, time: 9, needs: { legumes: 2, farine: 1 }, h: [11, 23], q: .75 },
  plat:     { name: 'Plat du jour mijoté', price: 110, time: 16, needs: { viande: 1, legumes: 2 }, h: [11, 23], q: .9 },
  saumon:   { name: 'Saumon rôti au four', price: 125, time: 18, needs: { farine: 2, viande: 1, legumes: 3 }, h: [11, 23], q: 1 },
  dessert:  { name: 'Tarte aux baies', price: 40, time: 6, needs: { farine: 1, baies: 2 }, h: [11, 23], q: .8 },
};

export const ROLES = {
  reception: { name: 'Réceptionniste', wage: 190, desc: 'Accueille, enregistre et encaisse.' },
  menage:    { name: 'Femme ou homme de chambre', wage: 160, desc: 'Remet les chambres en état.' },
  cuisine:   { name: 'Cuisinier', wage: 230, desc: 'Prépare les commandes du restaurant.', req: 'restaurant' },
  service:   { name: 'Serveur', wage: 165, desc: 'Porte les plats aux clients.', req: 'restaurant' },
  technique: { name: 'Technicien', wage: 220, desc: 'Répare radiateurs, plomberie et électricité.' },
  mecano:    { name: 'Mécanicien', wage: 215, desc: 'Entretient les véhicules garés au motel.', req: 'garage' },
  entretien: { name: "Agent d'entretien", wage: 150, desc: 'Déneige et range les livraisons.' },
};
export const STAFF_NAMES = [['Freya', 'f'], ['Lars', 'm'], ['Ingrid', 'f'], ['Nils', 'm'], ['Astrid', 'f'], ['Mikkel', 'm'], ['Sanna', 'f'], ['Aksel', 'm'], ['Elsa', 'f'], ['Henrik', 'm'], ['Runa', 'f'], ['Bjorn', 'm'], ['Solveig', 'f'], ['Anders', 'm'], ['Maja', 'f'], ['Olav', 'm'], ['Signe', 'f'], ['Erik', 'm'], ['Liv', 'f'], ['Tore', 'm']];

export const PROFILES = {
  touriste: { name: 'Touriste', budget: [350, 620], nights: [1, 4], party: [1, 2], pat: 1, w: 5, love: 'loisir' },
  couple:   { name: 'Couple', budget: [450, 900], nights: [2, 4], party: [2, 2], pat: 1, w: 4, love: 'calme' },
  famille:  { name: 'Famille', budget: [420, 800], nights: [2, 5], party: [3, 4], pat: .9, w: 3, love: 'nordique' },
  affaires: { name: "Voyageur d'affaires", budget: [500, 1000], nights: [1, 2], party: [1, 1], pat: .6, w: 2, love: 'service' },
  aventure: { name: 'Aventurier', budget: [280, 520], nights: [1, 3], party: [1, 2], pat: 1.4, w: 3, love: 'excursion' },
  vip:      { name: 'Client VIP', budget: [1100, 2400], nights: [1, 3], party: [1, 2], pat: .5, w: .5, love: 'luxe', minRep: 3 },
  eco:      { name: 'Client économique', budget: [200, 380], nights: [1, 3], party: [1, 2], pat: 1.2, w: 3, love: 'prix' },
};
export const GUEST_NAMES = [
  ['Samir Haddad', 'm'], ['Claire Dubois', 'f'], ['Aino Virtanen', 'f'], ['Jonas Weber', 'm'], ['Sofia Romano', 'f'], ['Piotr Nowak', 'm'],
  ['Kenji Mori', 'm'], ['Helga Brandt', 'f'], ['Luca Ferri', 'm'], ['Emma Lindqvist', 'f'], ['Mateo Rivas', 'm'], ['Marta Silva', 'f'],
  ['Grace Okafor', 'f'], ['Thomas Leroy', 'm'], ['Anja Koskinen', 'f'], ['Pablo Ortega', 'm'], ['Lucie Lambert', 'f'], ['Noah Peeters', 'm'],
  ['Zofia Zielinska', 'f'], ['Hugo Martin', 'm'], ['Priya Nair', 'f'], ['Liam Walsh', 'm'], ['Olivia Bennett', 'f'], ['Oskar Nyberg', 'm'],
  ['Aya Suzuki', 'f'], ['Karl Eriksen', 'm'], ['Nora Hansen', 'f'], ['Daniel Kim', 'm'], ['Camille Roux', 'f'], ['Viktor Holm', 'm'],
];

// Meubles : w × d × h en mètres, front = +z. c = confort, q = qualité
const f = (name, cat, price, w, d, h, c, q, o = {}) => ({ name, cat, price, w, d, h, c, q, block: true, ...o });
export const FURN = {
  lit1:      f('Lit simple en fer', 'Lits', 450, 1.5, 2.05, .6, 6, 1, { role: 'bed' }),
  lit2:      f('Lit double en pin', 'Lits', 1600, 1.7, 2.1, .6, 14, 2, { role: 'bed' }),
  lit3:      f('Lit royal à baldaquin', 'Lits', 4800, 2.0, 2.2, 2.3, 26, 3, { role: 'bed' }),
  banquette:    f('Banquette en bois', 'Canapés', 900, 2.2, .85, .7, 7, 2, { role: 'seat' }),
  sofa:      f('Canapé en velours', 'Canapés', 1900, 2.0, .9, .8, 10, 3, { role: 'seat' }),
  pouf:      f('Pouf en laine', 'Canapés', 180, .55, .55, .4, 2, 2, { role: 'seat' }),
  tableB:    f('Table basse en rondin', 'Tables', 420, .8, .8, .45, 3, 2),
  bureau:    f('Bureau en bouleau', 'Tables', 600, 1.2, .55, .76, 4, 2, { role: 'desk' }),
  chevet:    f('Table de chevet', 'Tables', 160, .45, .4, .5, 1.5, 1),
  chaise:    f('Chaise en bois', 'Chaises', 120, .45, .45, .9, 1, 1),
  fauteuil:  f('Fauteuil en fourrure', 'Chaises', 520, .8, .8, .95, 5, 2, { role: 'seat' }),
  armoire1:  f('Armoire simple', 'Armoires', 480, 1.3, .55, 1.95, 4, 1, { role: 'store' }),
  armoire2:  f('Armoire peinte nordique', 'Armoires', 1500, 1.4, .6, 2.1, 9, 3, { role: 'store' }),
  tv1:       f('Téléviseur 32"', 'Télévisions', 900, .9, .35, 1.15, 5, 1, { role: 'tv' }),
  tv2:       f('Téléviseur 55"', 'Télévisions', 2600, 1.35, .4, 1.25, 10, 3, { role: 'tv' }),
  lampe:     f('Lampadaire', 'Lampes', 260, .4, .4, 1.6, 2.5, 1, { role: 'lamp' }),
  lanterne:  f('Lanterne tempête', 'Lampes', 380, .35, .35, .8, 4, 3, { role: 'lamp' }),
  tapis1:    f('Tapis en laine', 'Tapis', 380, 2.0, 1.4, .02, 3, 1, { block: false, rug: 1 }),
  tapis2:    f('Grand tapis nordique', 'Tapis', 1400, 2.8, 1.9, .03, 8, 3, { block: false, rug: 1 }),
  plante:    f('Sapin en pot', 'Décorations', 300, .55, .55, 1.7, 4, 2),
  vase:      f('Vase bleu givre', 'Décorations', 220, .4, .4, .7, 3, 2),
  miroir:    f('Miroir en bois flotté', 'Décorations', 650, .8, .15, 1.6, 5, 3),
  corbeille: f('Corbeille', 'Décorations', 40, .3, .3, .35, .5, 1),
  vasque:    f('Vasque en pierre', 'Salle de bain', 1100, .8, .5, .9, 7, 3),
  portelinge:f('Porte-serviettes', 'Salle de bain', 240, .6, .25, .9, 2.5, 2),
  minibar:   f('Mini-réfrigérateur', 'Cuisine', 780, .5, .5, .8, 6, 2),
  cacao:   f('Coin chocolat chaud', 'Cuisine', 350, .5, .4, .9, 4, 2),
};
export const FURN_CATS = ['Lits', 'Canapés', 'Tables', 'Chaises', 'Armoires', 'Télévisions', 'Lampes', 'Tapis', 'Décorations', 'Cuisine', 'Salle de bain'];
export const FLOORS = { plancher: { name: 'Vieux plancher', price: 0, c: 0 }, gres: { name: 'Carreaux de grès', price: 900, c: 5 }, ardoise: { name: 'Ardoise chauffante', price: 2200, c: 10 }, pin: { name: 'Parquet de pin clair', price: 1700, c: 8 } };
export const WALLS = { blanc: { name: 'Peinture blanche', price: 0, c: 0, col: '#e4e2da' }, lambris: { name: 'Lambris de pin', price: 900, c: 6, col: '#c98f56', wood: 1 }, bleu: { name: 'Bleu nuit', price: 800, c: 4, col: '#4d6d9c' }, rouge: { name: 'Rouge de Falun', price: 800, c: 4, col: '#a8483a' }, sauge: { name: 'Vert sauge', price: 800, c: 4, col: '#8ea38d' } };

// Constructions : days = durée du chantier
export const BUILDS = {
  ch103: { name: 'Rénover la chambre 103', price: 3500, mat: 10, days: 1, room: '103', cat: 'Chambres' },
  ch104: { name: 'Rénover la chambre 104', price: 4000, mat: 10, days: 1, room: '104', cat: 'Chambres' },
  ch105: { name: 'Rénover la chambre 105', price: 4500, mat: 12, days: 1, room: '105', cat: 'Chambres', req: 'ch104' },
  ch106: { name: 'Rénover la chambre 106', price: 5000, mat: 12, days: 1, room: '106', cat: 'Chambres', req: 'ch105' },
  ch107: { name: 'Ouvrir la suite 107', price: 12000, mat: 25, days: 2, room: '107', cat: 'Chambres', rep: 2.5 },
  ch108: { name: 'Ouvrir la suite 108', price: 14000, mat: 25, days: 2, room: '108', cat: 'Chambres', rep: 3 },
  C1: { name: 'Chalet 1', price: 9000, mat: 15, days: 1, room: 'C1', cat: 'Chalets', rep: 2.2 },
  C2: { name: 'Chalet 2', price: 9500, mat: 15, days: 1, room: 'C2', cat: 'Chalets', req: 'C1' },
  C3: { name: 'Chalet 3', price: 10000, mat: 15, days: 1, room: 'C3', cat: 'Chalets', req: 'C2' },
  C4: { name: 'Chalet 4', price: 10500, mat: 15, days: 1, room: 'C4', cat: 'Chalets', req: 'C3' },
  restaurant: { name: 'Restaurant La Table d’Adam', price: 15000, mat: 30, days: 2, cat: 'Services' },
  sauna:    { name: 'Sauna', price: 18000, mat: 35, days: 2, cat: 'Services', rep: 2.8 },
  nordique: { name: 'Bain nordique', price: 26000, mat: 40, days: 3, cat: 'Services', rep: 3 },
  parking: { name: 'Agrandir le parking', price: 5000, mat: 10, days: 1, cat: 'Technique' },
  garage:  { name: 'Garage et atelier', price: 9000, mat: 20, days: 1, cat: 'Technique' },
  groupe:  { name: 'Groupe électrogène', price: 6000, mat: 4, days: 1, cat: 'Technique' },
  eolienne: { name: 'Éolienne', price: 16000, mat: 10, days: 1, cat: 'Technique' },
  isolation: { name: 'Isolation en laine de bois', price: 8000, mat: 20, days: 1, cat: 'Technique' },
};

export const VEHICLES = {
  pickup:    { name: 'Pick-up', price: 14000, vmax: 21, acc: 6.5, tank: 70, use: .012, cargo: 6, grip: .8, col: '#b3322b', size: [1.9, 1.75, 4.9] },
  suv:       { name: '4x4', price: 32000, vmax: 26, acc: 8, tank: 80, use: .013, cargo: 4, grip: .95, col: '#2f5d8c', size: [1.95, 1.95, 4.7] },
  camion:    { name: 'Camion', price: 45000, vmax: 17, acc: 4, tank: 150, use: .024, cargo: 20, grip: .7, col: '#2e6b57', size: [2.3, 2.9, 7] },
  motoneige:      { name: 'Motoneige', price: 7500, vmax: 23, acc: 10, tank: 18, use: .006, cargo: 1, grip: 1.3, col: '#f0b323', size: [1.2, 1.3, 2.9] },
  tracteur:  { name: 'Tracteur', price: 18000, vmax: 11, acc: 5, tank: 90, use: .016, cargo: 2, grip: 1, col: '#3f7d3a', size: [1.9, 2.4, 3.7] },
  chasseneige:{ name: 'Chasse-neige', price: 24000, vmax: 12, acc: 5, tank: 110, use: .02, cargo: 0, grip: 1, plow: 3.2, col: '#e8641b', size: [2.4, 2.6, 5] },
};

export const ANIMALS = {
  renard:   { name: 'Renard polaire', shy: 16, speed: 6, n: 2, pts: 60 },
  lievre:   { name: 'Lièvre arctique', shy: 12, speed: 9, n: 3, pts: 40 },
  renne:    { name: 'Renne', shy: 14, speed: 9, n: 5, pts: 50 },
  elan:     { name: 'Élan', shy: 20, speed: 6, n: 2, pts: 80 },
  loup:     { name: 'Loup arctique', shy: 22, speed: 8, n: 3, night: 1, pts: 100 },
  chouette: { name: 'Harfang des neiges', shy: 9, speed: 8, n: 3, fly: 1, pts: 70 },
};

export const PLACES = {
  lac:     { name: 'Lac gelé de Nilas', x: 78, z: -78, r: 34 },
  station: { name: 'Station-service', x: 96, z: 27, r: 18 },
  village: { name: 'Village de Norrvik', x: -118, z: 14, r: 40 },
  meteo:   { name: 'Station météo abandonnée', x: -92, z: -112, r: 26 },
  sommet:  { name: 'Mont des Aurores', x: 18, z: 158, r: 22 },
  arche:   { name: 'Arche de glace', x: 168, z: -128, r: 22 },
};

export const PRICES0 = { std: 320, suite: 850, chalet: 560 };
export const TYPES = { std: 'Chambre', suite: 'Suite', chalet: 'Chalet' };
export const CLEAN = {
  trash:  { name: 'Vider la corbeille', time: 5 },
  bed:    { name: 'Changer les draps', time: 9, use: { draps: 1 } },
  toilet: { name: 'Nettoyer les toilettes', time: 7, use: { menage: 1 } },
  shower: { name: 'Nettoyer la douche', time: 7, use: { menage: 1 } },
  sink:   { name: 'Nettoyer le lavabo', time: 5 },
  floor:  { name: 'Laver le sol', time: 9, use: { menage: 1 } },
  dust:   { name: 'Dépoussiérer', time: 5 },
  supply: { name: 'Remettre savon et serviettes', time: 4, use: { savon: 1, serviettes: 2 } },
};
