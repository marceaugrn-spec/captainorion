// Données d'équilibrage : l'équivalent des ScriptableObjects. Aucune logique ici.
export const CUR = 'DH';
export const DAYS_PER_SEASON = 10;               // 1 saison = 1 mois de jeu
export const SEASONS = [
  { k: 'printemps', name: 'Printemps', day: 27, night: 13, demand: 1.15 },
  { k: 'ete', name: 'Été', day: 42, night: 26, demand: 0.85 },
  { k: 'automne', name: 'Automne', day: 29, night: 15, demand: 1.2 },
  { k: 'hiver', name: 'Hiver', day: 18, night: 3, demand: 0.95 },
];
export const WEATHER = {
  clair:   { name: 'Ciel dégagé', icon: 'sun', sand: 0.0006, temp: 0, fog: 1, wind: .15, demand: 1, w: [6, 7, 5, 6] },
  nuages:  { name: 'Nuages', icon: 'cloud', sand: 0.0006, temp: -3, fog: 1, wind: .25, demand: 1, w: [2, 1, 3, 3] },
  vent:    { name: 'Vent de sable', icon: 'wind', sand: 0.012, temp: 1, fog: .62, wind: .7, demand: .9, w: [2, 2, 2, 1] },
  brume:   { name: 'Brume de poussière', icon: 'haze', sand: 0.005, temp: 2, fog: .38, wind: .3, demand: .9, w: [1, 2, 1, 1] },
  tempete: { name: 'Tempête de sable', icon: 'storm', sand: 0.05, temp: -2, fog: .13, wind: 1, demand: .55, w: [.7, 1.1, .6, .3] },
  pluie:   { name: 'Averse', icon: 'rain', sand: -0.01, temp: -7, fog: .6, wind: .4, demand: .85, w: [.6, .1, .8, 1.2] },
};

// Produits : unit = quantité par caisse
export const PRODUCTS = {
  draps:      { name: 'Draps', cat: 'Linge', price: 24, unit: 10 },
  serviettes: { name: 'Serviettes', cat: 'Linge', price: 9, unit: 20 },
  menage:     { name: "Produits d'entretien", cat: 'Entretien', price: 8, unit: 20 },
  savon:      { name: 'Savon noir et accueil', cat: 'Entretien', price: 4, unit: 30 },
  the:        { name: 'Thé vert et menthe', cat: 'Boissons', price: 6, unit: 40 },
  cafe:       { name: 'Café', cat: 'Boissons', price: 7, unit: 40 },
  eau:        { name: "Eau en bouteille", cat: 'Boissons', price: 3, unit: 48 },
  farine:     { name: 'Farine et semoule', cat: 'Nourriture', price: 5, unit: 40 },
  oeufs:      { name: 'Œufs', cat: 'Nourriture', price: 2, unit: 60 },
  legumes:    { name: 'Légumes', cat: 'Nourriture', price: 6, unit: 40 },
  viande:     { name: 'Viande', cat: 'Nourriture', price: 20, unit: 20 },
  dattes:     { name: 'Dattes et amandes', cat: 'Nourriture', price: 9, unit: 30 },
  materiaux:  { name: 'Matériaux', cat: 'Technique', price: 45, unit: 10 },
  pieces:     { name: 'Pièces détachées', cat: 'Technique', price: 90, unit: 5 },
  gasoil:     { name: 'Gasoil (litres)', cat: 'Technique', price: 12, unit: 40 },
};

export const RECIPES = {
  dejeuner: { name: 'Petit-déjeuner beldi', price: 65, time: 8, needs: { farine: 1, oeufs: 2, the: 1 }, h: [6, 11], q: .7 },
  cafe:     { name: 'Café nous-nous', price: 18, time: 3, needs: { cafe: 1 }, h: [6, 23], q: .5 },
  the:      { name: 'Thé à la menthe', price: 15, time: 3, needs: { the: 1 }, h: [6, 23], q: .6 },
  sandwich: { name: 'Sandwich kefta', price: 45, time: 7, needs: { farine: 1, viande: 1 }, h: [11, 23], q: .6 },
  omelette: { name: 'Omelette berbère', price: 48, time: 7, needs: { oeufs: 3, legumes: 1 }, h: [6, 23], q: .65 },
  harira:   { name: 'Harira', price: 35, time: 9, needs: { legumes: 2, farine: 1 }, h: [17, 23], q: .75 },
  tajine:   { name: 'Tajine du jour', price: 110, time: 16, needs: { viande: 1, legumes: 2 }, h: [11, 23], q: .9 },
  couscous: { name: 'Couscous aux sept légumes', price: 125, time: 18, needs: { farine: 2, viande: 1, legumes: 3 }, h: [11, 23], q: 1 },
  cornes:   { name: 'Cornes de gazelle', price: 40, time: 6, needs: { farine: 1, dattes: 2 }, h: [11, 23], q: .8 },
};

export const ROLES = {
  reception: { name: 'Réceptionniste', wage: 190, desc: 'Accueille, enregistre et encaisse.' },
  menage:    { name: 'Femme ou homme de chambre', wage: 160, desc: 'Remet les chambres en état.' },
  cuisine:   { name: 'Cuisinier', wage: 230, desc: 'Prépare les commandes du restaurant.', req: 'restaurant' },
  service:   { name: 'Serveur', wage: 165, desc: 'Porte les plats aux clients.', req: 'restaurant' },
  technique: { name: 'Technicien', wage: 220, desc: 'Répare clim, plomberie et électricité.' },
  mecano:    { name: 'Mécanicien', wage: 215, desc: 'Entretient les véhicules garés au riad.', req: 'garage' },
  entretien: { name: "Agent d'entretien", wage: 150, desc: 'Déblaie le sable et range les livraisons.' },
};
export const STAFF_NAMES = ['Yasmine', 'Karim', 'Salma', 'Rachid', 'Nadia', 'Sofiane', 'Leïla', 'Mehdi', 'Inès', 'Omar', 'Khadija', 'Bilal', 'Samira', 'Youssef', 'Meryem', 'Hicham', 'Amina', 'Tarek', 'Houda', 'Nabil'];

export const PROFILES = {
  touriste: { name: 'Touriste', budget: [350, 620], nights: [1, 4], party: [1, 2], pat: 1, w: 5, love: 'loisir' },
  couple:   { name: 'Couple', budget: [450, 900], nights: [2, 4], party: [2, 2], pat: 1, w: 4, love: 'calme' },
  famille:  { name: 'Famille', budget: [420, 800], nights: [2, 5], party: [3, 4], pat: .9, w: 3, love: 'piscine' },
  affaires: { name: "Voyageur d'affaires", budget: [500, 1000], nights: [1, 2], party: [1, 1], pat: .6, w: 2, love: 'service' },
  aventure: { name: 'Aventurier', budget: [280, 520], nights: [1, 3], party: [1, 2], pat: 1.4, w: 3, love: 'excursion' },
  vip:      { name: 'Client VIP', budget: [1100, 2400], nights: [1, 3], party: [1, 2], pat: .5, w: .5, love: 'luxe', minRep: 3 },
  eco:      { name: 'Client économique', budget: [200, 380], nights: [1, 3], party: [1, 2], pat: 1.2, w: 3, love: 'prix' },
};
export const GUEST_NAMES = [
  ['Samir Haddad', 'm'], ['Claire Dubois', 'f'], ['Lina Benali', 'f'], ['Jonas Weber', 'm'], ['Sofia Romano', 'f'], ['Amine Cherif', 'm'],
  ['Kenji Mori', 'm'], ['Hajar Tazi', 'f'], ['Luca Ferri', 'm'], ['Emma Lindqvist', 'f'], ['Walid Mansouri', 'm'], ['Marta Silva', 'f'],
  ['Farah Zerouali', 'f'], ['Thomas Leroy', 'm'], ['Dounia Kaci', 'f'], ['Pablo Ortega', 'm'], ['Anissa Trabelsi', 'f'], ['Noah Peeters', 'm'],
  ['Zineb Alaoui', 'f'], ['Hugo Martin', 'm'], ['Rym Gharbi', 'f'], ['Liam Walsh', 'm'], ['Ghita Bennis', 'f'], ['Idir Amrane', 'm'],
  ['Aya Suzuki', 'f'], ['Slim Jaziri', 'm'], ['Nora Hansen', 'f'], ['Ayoub Rami', 'm'], ['Camille Roux', 'f'], ['Mounir Saadi', 'm'],
];

// Meubles : w × d × h en mètres, front = +z. c = confort, q = qualité
const f = (name, cat, price, w, d, h, c, q, o = {}) => ({ name, cat, price, w, d, h, c, q, block: true, ...o });
export const FURN = {
  lit1:      f('Lit simple en fer', 'Lits', 450, 1.5, 2.05, .6, 6, 1, { role: 'bed' }),
  lit2:      f('Lit double en cèdre', 'Lits', 1600, 1.7, 2.1, .6, 14, 2, { role: 'bed' }),
  lit3:      f('Lit royal à baldaquin', 'Lits', 4800, 2.0, 2.2, 2.3, 26, 3, { role: 'bed' }),
  sedari:    f('Banquette sedari', 'Canapés', 900, 2.2, .85, .7, 7, 2, { role: 'seat' }),
  sofa:      f('Canapé en velours', 'Canapés', 1900, 2.0, .9, .8, 10, 3, { role: 'seat' }),
  pouf:      f('Pouf en cuir', 'Canapés', 180, .55, .55, .4, 2, 2, { role: 'seat' }),
  tableB:    f('Table basse martelée', 'Tables', 420, .8, .8, .45, 3, 2),
  bureau:    f('Bureau en noyer', 'Tables', 600, 1.2, .55, .76, 4, 2, { role: 'desk' }),
  chevet:    f('Table de chevet', 'Tables', 160, .45, .4, .5, 1.5, 1),
  chaise:    f('Chaise en paille', 'Chaises', 120, .45, .45, .9, 1, 1),
  fauteuil:  f('Fauteuil en rotin', 'Chaises', 520, .8, .8, .95, 5, 2, { role: 'seat' }),
  armoire1:  f('Armoire simple', 'Armoires', 480, 1.3, .55, 1.95, 4, 1, { role: 'store' }),
  armoire2:  f('Armoire sculptée', 'Armoires', 1500, 1.4, .6, 2.1, 9, 3, { role: 'store' }),
  tv1:       f('Téléviseur 32"', 'Télévisions', 900, .9, .35, 1.15, 5, 1, { role: 'tv' }),
  tv2:       f('Téléviseur 55"', 'Télévisions', 2600, 1.35, .4, 1.25, 10, 3, { role: 'tv' }),
  lampe:     f('Lampadaire', 'Lampes', 260, .4, .4, 1.6, 2.5, 1, { role: 'lamp' }),
  lanterne:  f('Lanterne ciselée', 'Lampes', 380, .35, .35, .8, 4, 3, { role: 'lamp' }),
  tapis1:    f('Tapis kilim', 'Tapis', 380, 2.0, 1.4, .02, 3, 1, { block: false, rug: 1 }),
  tapis2:    f('Grand tapis berbère', 'Tapis', 1400, 2.8, 1.9, .03, 8, 3, { block: false, rug: 1 }),
  plante:    f('Olivier en pot', 'Décorations', 300, .55, .55, 1.7, 4, 2),
  vase:      f('Vase de Safi', 'Décorations', 220, .4, .4, .7, 3, 2),
  miroir:    f('Miroir en os', 'Décorations', 650, .8, .15, 1.6, 5, 3),
  corbeille: f('Corbeille', 'Décorations', 40, .3, .3, .35, .5, 1),
  vasque:    f('Vasque en cuivre', 'Salle de bain', 1100, .8, .5, .9, 7, 3),
  tamegroute:f('Porte-serviettes', 'Salle de bain', 240, .6, .25, .9, 2.5, 2),
  minibar:   f('Mini-réfrigérateur', 'Cuisine', 780, .5, .5, .8, 6, 2),
  samovar:   f('Service à thé', 'Cuisine', 350, .5, .4, .9, 4, 2),
};
export const FURN_CATS = ['Lits', 'Canapés', 'Tables', 'Chaises', 'Armoires', 'Télévisions', 'Lampes', 'Tapis', 'Décorations', 'Cuisine', 'Salle de bain'];
export const FLOORS = { ciment: { name: 'Ciment brut', price: 0, c: 0 }, bejmat: { name: 'Bejmat terracotta', price: 900, c: 5 }, zellige: { name: 'Zellige bleu', price: 2200, c: 10 }, cedre: { name: 'Parquet de cèdre', price: 1700, c: 8 } };
export const WALLS = { chaux: { name: 'Chaux blanche', price: 0, c: 0, col: '#eadfce' }, ocre: { name: 'Tadelakt ocre', price: 700, c: 4, col: '#d08a56' }, bleu: { name: 'Bleu Chefchaouen', price: 800, c: 4, col: '#6f9fc4' }, rose: { name: 'Rose Marrakech', price: 800, c: 4, col: '#c9705a' }, vert: { name: 'Vert palmeraie', price: 800, c: 4, col: '#8ca67c' } };

// Constructions : days = durée du chantier
export const BUILDS = {
  ch103: { name: 'Rénover la chambre 103', price: 3500, mat: 10, days: 1, room: '103', cat: 'Chambres' },
  ch104: { name: 'Rénover la chambre 104', price: 4000, mat: 10, days: 1, room: '104', cat: 'Chambres' },
  ch105: { name: 'Rénover la chambre 105', price: 4500, mat: 12, days: 1, room: '105', cat: 'Chambres', req: 'ch104' },
  ch106: { name: 'Rénover la chambre 106', price: 5000, mat: 12, days: 1, room: '106', cat: 'Chambres', req: 'ch105' },
  ch107: { name: 'Ouvrir la suite 107', price: 12000, mat: 25, days: 2, room: '107', cat: 'Chambres', rep: 2.5 },
  ch108: { name: 'Ouvrir la suite 108', price: 14000, mat: 25, days: 2, room: '108', cat: 'Chambres', rep: 3 },
  T1: { name: 'Tente khaïma 1', price: 9000, mat: 15, days: 1, room: 'T1', cat: 'Tentes du désert', rep: 2.2 },
  T2: { name: 'Tente khaïma 2', price: 9500, mat: 15, days: 1, room: 'T2', cat: 'Tentes du désert', req: 'T1' },
  T3: { name: 'Tente khaïma 3', price: 10000, mat: 15, days: 1, room: 'T3', cat: 'Tentes du désert', req: 'T2' },
  T4: { name: 'Tente khaïma 4', price: 10500, mat: 15, days: 1, room: 'T4', cat: 'Tentes du désert', req: 'T3' },
  restaurant: { name: 'Restaurant La Table d’Adam', price: 15000, mat: 30, days: 2, cat: 'Services' },
  hammam:  { name: 'Hammam', price: 18000, mat: 35, days: 2, cat: 'Services', rep: 2.8 },
  piscine: { name: 'Piscine', price: 26000, mat: 40, days: 3, cat: 'Services', rep: 3 },
  parking: { name: 'Agrandir le parking', price: 5000, mat: 10, days: 1, cat: 'Technique' },
  garage:  { name: 'Garage et atelier', price: 9000, mat: 20, days: 1, cat: 'Technique' },
  groupe:  { name: 'Groupe électrogène', price: 6000, mat: 4, days: 1, cat: 'Technique' },
  solaire: { name: 'Panneaux solaires', price: 16000, mat: 10, days: 1, cat: 'Technique' },
  isolation: { name: 'Isolation en terre et liège', price: 8000, mat: 20, days: 1, cat: 'Technique' },
};

export const VEHICLES = {
  pickup:    { name: 'Pick-up', price: 14000, vmax: 21, acc: 6.5, tank: 70, use: .012, cargo: 6, grip: .8, col: '#b9512f', size: [1.9, 1.75, 4.9] },
  suv:       { name: '4x4', price: 32000, vmax: 26, acc: 8, tank: 80, use: .013, cargo: 4, grip: .95, col: '#e6ddc8', size: [1.95, 1.95, 4.7] },
  camion:    { name: 'Camion', price: 45000, vmax: 17, acc: 4, tank: 150, use: .024, cargo: 20, grip: .7, col: '#2f6f8f', size: [2.3, 2.9, 7] },
  quad:      { name: 'Quad des dunes', price: 7500, vmax: 23, acc: 10, tank: 18, use: .006, cargo: 1, grip: 1, col: '#e0a11b', size: [1.2, 1.2, 2] },
  tracteur:  { name: 'Tracteur', price: 18000, vmax: 11, acc: 5, tank: 90, use: .016, cargo: 2, grip: 1, col: '#3f7d3a', size: [1.9, 2.4, 3.7] },
  deblayeuse:{ name: 'Déblayeuse à sable', price: 24000, vmax: 12, acc: 5, tank: 110, use: .02, cargo: 0, grip: 1, plow: 3.2, col: '#e8b21f', size: [2.4, 2.6, 5] },
};

export const ANIMALS = {
  fennec:     { name: 'Fennec', shy: 16, speed: 6, n: 2, night: 1, pts: 60 },
  lievre:     { name: 'Lièvre du désert', shy: 12, speed: 9, n: 2, pts: 40 },
  gazelle:    { name: 'Gazelle dorcas', shy: 24, speed: 11, n: 4, pts: 80 },
  dromadaire: { name: 'Dromadaire', shy: 0, speed: 1.6, n: 4, pts: 30 },
  chacal:     { name: 'Loup doré', shy: 20, speed: 7, n: 2, night: 1, pts: 100 },
  cigogne:    { name: 'Cigogne blanche', shy: 8, speed: 8, n: 3, fly: 1, pts: 50 },
};

export const PLACES = {
  oasis:   { name: 'Oasis Aïn Zahra', x: 78, z: -78, r: 34 },
  station: { name: 'Station-service', x: 96, z: 27, r: 18 },
  ksar:    { name: 'Ksar El Qamar', x: -118, z: 14, r: 40 },
  kasbah:  { name: 'Kasbah en ruine', x: -92, z: -112, r: 26 },
  dune:    { name: 'Grande dune de l’Erg', x: 18, z: 158, r: 22 },
  arche:   { name: 'Arche de grès', x: 168, z: -128, r: 22 },
};

export const PRICES0 = { std: 320, suite: 850, tente: 560 };
export const TYPES = { std: 'Chambre', suite: 'Suite', tente: 'Tente khaïma' };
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
