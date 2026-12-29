// État initial d'une partie : JSON pur, donc sauvegardable tel quel.
import { PRICES0, PRODUCTS, RECIPES, SEASONS, WEATHER, DAYS_PER_SEASON } from '../data.js';
import { ROOM_IDS, ROOMS, SNOW, defaultFurniture, P } from '../layout.js';
export const VERSION = 1;
export const rnd = (a = 1, b) => b === undefined ? Math.random() * a : a + Math.random() * (b - a);
export const irnd = (a, b) => Math.floor(rnd(a, b + 1));
export const pick = a => a[Math.floor(Math.random() * a.length)];
export const wpick = (items, w) => { let t = 0; for (const i of items) t += w(i); let r = Math.random() * t; for (const i of items) if ((r -= w(i)) <= 0) return i; return items[items.length - 1]; };
export const clamp = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v;
export const lerp = (a, b, t) => a + (b - a) * t;
export const cleanAll = v => ({ trash: v, bed: v, toilet: v, shower: v, sink: v, floor: v, dust: v, supply: v });

export function newState() {
  const rooms = {}, built = {};
  for (const id of ROOM_IDS) {
    const ok = !ROOMS[id].req;
    rooms[id] = { id, type: ROOMS[id].type, open: ok, st: ok ? 'libre' : 'ruine', d: cleanAll(id === '102' ? 1 : 0), furn: ok ? defaultFurniture(id) : [], floor: 'plancher', wall: 'blanc', temp: id === '102' ? 9 : 20, set: 21, rad: 1, radOk: id !== '102', plumb: 1, light: 0, guest: null, wear: 0 };
  }
  rooms['102'].st = 'sale';
  const stock = {}; for (const k in PRODUCTS) stock[k] = 0;
  Object.assign(stock, { draps: 6, serviettes: 14, menage: 16, savon: 18, chocolat: 24, cafe: 10, eau: 24, materiaux: 10, pieces: 2, gasoil: 20, bois: 40 });
  const menu = {}; for (const k in RECIPES) menu[k] = { on: 1, price: RECIPES[k].price };
  return {
    v: VERSION, t: 8 * 60, seed: irnd(1, 1e6), money: 8500, loan: null, tx: [], today: {}, days: [], months: [],
    rep: 2, reviews: [], prices: { ...PRICES0 }, auto: 1, rooms, furn: [], built, projects: [], res: [], guests: [], staff: [], pool: [], stock, orders: [], crates: [],
    veh: [{ id: 1, k: 'pickup', x: -18, z: 21, ry: 0, fuel: 38, hp: 72, cargo: {} }], nextId: 10,
    weather: { k: 'clair', until: 26 * 60, next: [] }, snow: new Array(SNOW.nx * SNOW.nz).fill(0).map((_, i) => rnd(.25, .5)),
    menu, food: [], power: { gen: 0, cut: 0, heat: 1, kwh: 0, water: 0, tank: 20, wood: 0 }, msgs: [], event: null, story: 0, daily: null, weekly: null, ach: {}, st: { guests: 0, clean: 0, meals: 0, snow: 0, km: 0, fish: 0, wood: 0, photos: 0, served: 0, repairs: 0, crates: 0, mug: 0, five: 0, earn: 0, exc: 0 },
    found: {}, flags: {}, gid: Date.now().toString(36) + Math.random().toString(36).slice(2, 6), journal: {}, exc: { on: 0, price: 180 }, player: { x: P.spawn.x, z: P.spawn.z, ry: P.spawn.ry, carry: null, food: 100 }, tut: 0,
  };
}
export const dayOf = t => Math.floor(t / 1440);
export const hourOf = t => (t % 1440) / 60;
export const seasonOf = t => SEASONS[Math.floor(dayOf(t) / DAYS_PER_SEASON) % 4];
export const clock = t => { const h = Math.floor((t % 1440) / 60), m = Math.floor(t % 60); return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`; };
export const WD = ['lun.', 'mar.', 'mer.', 'jeu.', 'ven.', 'sam.', 'dim.'];
export const dayName = d => `${WD[((d % 7) + 7) % 7]} ${(d % DAYS_PER_SEASON) + 1} ${SEASONS[Math.floor(d / DAYS_PER_SEASON) % 4].name.toLowerCase()}`;
// hauteur du soleil : -1 nuit noire, 0 horizon. Le soleil polaire reste bas, et la durée du jour suit la saison.
export function sunAlt(t) { const c = Math.cos((hourOf(t) - 12.4) / 12 * Math.PI), c0 = Math.cos(seasonOf(t).sun / 24 * Math.PI); return clamp((c - c0) * .62, -1, 1); }
// force de l'aurore boréale (0 à 1) : ciel dégagé, nuit noire, et pas toutes les nuits
export const nightOf = t => dayOf(t - 720);
export function aurora(S) { if (S.flags && S.flags.aurora) return 1; const k = S.weather.k; if (k !== 'clair' && k !== 'nuages') return 0; const d = nightOf(S.t), q = d < 1 ? 1 : Math.abs(Math.sin((S.seed % 997) * 1.7 + d * 2.399)); return q < .35 ? 0 : clamp((-sunAlt(S.t) - .14) / .2) * (k === 'clair' ? 1 : .35) * (.45 + .55 * q); }
export function outTemp(S) { const s = seasonOf(S.t), h = hourOf(S.t), k = .5 + .5 * Math.cos((h - 15) / 24 * Math.PI * 2); return lerp(s.night, s.day, k) + WEATHER[S.weather.k].temp; }
