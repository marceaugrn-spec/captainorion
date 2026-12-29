// Plan du motel (chambres, réception, chalets) en coordonnées monde (mètres). Pur JS : partagé par la simulation, les collisions et l'affichage.
import { FURN } from './data.js';
export const WALL_H = 3.4, T = 0.3, RW = 20 / 3;
export const COUR = { x0: -10, z0: -16, x1: 10, z1: 4 };

const R = {};
function room(id, type, ox, oz, U, V, D, W, doorV, bath, req) {
  const r = { id, type, ox, oz, U, V, D, W, doorV, bath, req };
  r.at = (u, v) => ({ x: ox + U[0] * u + V[0] * v, z: oz + U[1] * u + V[1] * v });
  // direction locale -> quart de tour monde (front = +z à 0)
  r.dir = (du, dv) => { const x = U[0] * du + V[0] * dv, z = U[1] * du + V[1] * dv; return ((Math.round(Math.atan2(x, z) / (Math.PI / 2)) % 4) + 4) % 4; };
  const a = r.at(0, 0), b = r.at(D, W);
  r.x0 = Math.min(a.x, b.x); r.x1 = Math.max(a.x, b.x); r.z0 = Math.min(a.z, b.z); r.z1 = Math.max(a.z, b.z);
  r.door = r.at(0, doorV); r.inside = r.at(1.2, doorV); r.outside = r.at(-1.1, doorV); r.mid = r.at(D * .45, W * .55); r.heat = type === 'chalet' ? [.62, .62] : [D - .24, type === 'suite' ? 4.6 : W * .7]; r.heatAt = type === 'chalet' ? r.at(1.35, 1.3) : r.at(D - .95, r.heat[1]);
  R[id] = r;
}
const stdBath = { u: 5.2, v: 2.8, dv: 1.4, shower: [7.25, .8], toilet: [7.45, 2.2], sink: [5.9, .38] };
const suiBath = { u: 4.6, v: 3.2, dv: 1.6, shower: [7.2, .9], toilet: [7.45, 2.5], sink: [5.4, .38] };
const tenBath = { u: 4.0, v: 1.9, dv: .95, shower: [5.3, .7], toilet: [5.45, 1.5], sink: [4.35, .35], light: 1 };
for (let i = 0; i < 3; i++) {
  room('10' + (1 + i), 'std', -10, 4 - RW * i, [-1, 0], [0, -1], 8, RW, 1.2, stdBath, i > 1 ? 'ch103' : null);
  room('10' + (4 + i), 'std', 10, 4 - RW * i, [1, 0], [0, -1], 8, RW, 1.2, stdBath, 'ch10' + (4 + i));
}
room('107', 'suite', -18, -16, [0, -1], [1, 0], 8, 12, 10, suiBath, 'ch107');
room('108', 'suite', 18, -16, [0, -1], [-1, 0], 8, 12, 10, suiBath, 'ch108');
[[31, -12], [31, 1], [43, -12], [43, 1]].forEach(([x, z], i) => room('C' + (i + 1), 'chalet', x - 3, z - 3, [1, 0], [0, 1], 6, 6, 3.6, tenBath, 'C' + (i + 1)));
export const ROOMS = R;
export const ROOM_IDS = Object.keys(R);

// Murs : ax 'x' = court le long de x à z fixe
const W = [];
const wall = (ax, at, a, b, open = [], o = {}) => W.push({ ax, at, a, b, open, h: WALL_H, t: T, ...o });
const door = (c, w, id, h = 2.3) => ({ c, w, h, kind: 'door', id });
const arch = (c, w, h, id, req) => ({ c, w, h, kind: 'arch', id, req });
const win = (c, w = 1.2) => ({ c, w, h: 2.35, sill: 1.0, kind: 'window' });
wall('x', 12, -18, 18, [door(0, 2.4, 'main', 2.75), door(-14, 1.4, 'service'), win(-9), win(9, 1.6), win(14, 1.6)], { ext: 1 });
wall('x', 4, -18, 18, [arch(0, 4, 2.9, 'hall'), door(-8, 1.1, 'office2'), arch(8, 1.6, 2.6, 'resto2', 'restaurant')]);
wall('z', -6, 4, 12, [door(8, 1.1, 'office')]);
wall('z', 6, 4, 12, [arch(8, 1.8, 2.6, 'resto', 'restaurant')]);
const zr = i => 4 - RW * i;
wall('z', -18, -24, 12, [win(zr(0) - 4.7), win(zr(1) - 4.7), win(zr(2) - 4.7), win(-20), win(8.2)], { ext: 1 });
wall('z', 18, -24, 12, [win(zr(0) - 4.7), win(zr(1) - 4.7), win(zr(2) - 4.7), win(-20), win(8.2)], { ext: 1 });
wall('z', -10, -16, 4, [0, 1, 2].map(i => door(zr(i) - 1.2, 1.1, 'r10' + (1 + i))));
wall('z', 10, -16, 4, [0, 1, 2].map(i => door(zr(i) - 1.2, 1.1, 'r10' + (4 + i))));
for (const i of [1, 2]) { wall('x', zr(i), -18, -10); wall('x', zr(i), 10, 18); }
wall('x', -16, -18, 18, [door(-8, 1.1, 'r107'), arch(0, 1.8, 2.6, 'sauna', 'sauna'), door(8, 1.1, 'r108')]);
wall('z', -6, -24, -16); wall('z', 6, -24, -16);
wall('x', -24, -18, 18, [win(-10, 1.6), win(10, 1.6)], { ext: 1 });
// cloisons des salles d'eau
for (const id of ROOM_IDS) {
  const r = R[id], b = r.bath, p0 = r.at(b.u, 0), p1 = r.at(b.u, b.v), p2 = r.at(r.D, b.v), dc = r.at(b.u, b.dv);
  const along = r.U[0] !== 0; // U selon x : la cloison u=const court selon z
  const h = b.light ? 1.9 : 2.7, t = b.light ? .08 : .14;
  const seg = (ax, at, a, b2, open) => W.push({ ax, at, a: Math.min(a, b2), b: Math.max(a, b2), open, h, t, room: id, bath: 1 });
  if (along) { seg('z', p0.x, p0.z, p1.z, [{ c: dc.z, w: .95, h: 2.1, kind: 'arch' }]); seg('x', p1.z, p1.x, p2.x, []); }
  else { seg('x', p0.z, p0.x, p1.x, [{ c: dc.x, w: .95, h: 2.1, kind: 'arch' }]); seg('z', p1.x, p1.z, p2.z, []); }
}
// murs des chalets
for (const id of ['C1', 'C2', 'C3', 'C4']) {
  const r = R[id], o = { chalet: id, t: .22, h: 2.7, room: id };
  wall('z', r.x0, r.z0, r.z1, [door(r.door.z, 1.1, 'r' + id, 2.15), win(r.z0 + 1.35, 1)], o); wall('z', r.x1, r.z0, r.z1, [win(r.z0 + 3.9, 1.2)], o);
  wall('x', r.z0, r.x0, r.x1, [], o); wall('x', r.z1, r.x0, r.x1, [win(r.x0 + 3.2, 1.2)], o);
}
export const WALLSEG = W;
export const DOORS = {};
for (const w of W) for (const o of w.open) if (o.kind === 'door') DOORS[o.id] = { ...o, ax: w.ax, x: w.ax === 'x' ? o.c : w.at, z: w.ax === 'x' ? w.at : o.c, room: o.id[0] === 'r' ? o.id.slice(1) : null };

export const P = {                       // points clés
  spawn: { x: 1.5, z: 14.5, ry: Math.PI }, desk: { x: -3.1, z: 8 }, clerk: { x: -4.3, z: 8 }, client: { x: -1.8, z: 8 },
  queue: [{ x: -1.8, z: 8 }, { x: -1.5, z: 9.4 }, { x: -.4, z: 10.3 }, { x: 1.2, z: 10.4 }, { x: 1.6, z: 9 }, { x: 1.7, z: 7.6 }, { x: 1.2, z: 13.6 }, { x: 2.6, z: 14 }],
  mug: { x: 4.9, z: 5.2 }, store: { x: -11.5, z: 6.2 }, delivery: { x: -14, z: 14.4 }, truck: { x: -12, z: 21 }, bed: { x: -16.6, z: 10.4 },
  gate: { x: 0, z: 36 }, staffDoor: { x: -14, z: 13 }, stove: { x: 16.6, z: 7 }, pass: { x: 13.6, z: 8 }, power: { x: -20.4, z: 7 }, fuse: { x: -16.9, z: 4.6 },
  fire: { x: 0, z: -6 }, garage: { x: -36, z: 20 }, sauna: { x: 0, z: -20 }, pool: { x: 31, z: 18.5 }, turbine: { x: -29, z: -8 }, hearth: { x: 5.2, z: 10.2 }, chimney: { x: 5.55, z: 10.2 },
};
export const COUR_SEATS = [[-5.6, -1.6, 1], [-5.6, -10.4, 1], [5.6, -1.6, 3], [5.6, -10.4, 3], [-1.8, -9.2, 0], [1.8, -9.2, 0], [-1.8, -2.8, 2], [1.8, -2.8, 2]].map(([x, z, r]) => ({ x, z, r }));
export const POOL_SEATS = [[25.2, 15.2], [27.6, 15.2], [34.4, 15.2], [36.8, 15.2]].map(([x, z]) => ({ x, z, r: 0 }));
export const SAUNA_SEATS = [[-4.6, -20], [-4.6, -22], [4.6, -20], [4.6, -22]].map(([x, z], i) => ({ x, z, r: i < 2 ? 1 : 3 }));
// tables du restaurant : 2 places chacune ; t = position de la table
export const TABLES = [[8.3, 5.9], [11.2, 5.9], [8.3, 10.3], [11.2, 10.3], [-7.6, -5.9], [7.6, -5.9]].map(([x, z], i) => ({ i, x, z, seats: i < 4 ? [{ x: x - .85, z, r: 1 }, { x: x + .85, z, r: 3 }] : [{ x, z: z - .85, r: 0 }, { x, z: z + .85, r: 2 }] }));
export const SPOTS = [[7, 21], [10.5, 21], [14, 21], [17.5, 21], [14, 31], [17.5, 31], [7, 31], [10.5, 31], [21, 21], [21, 31], [-7, 31], [-10.5, 31]].map(([x, z], i) => ({ i, x, z, ry: z < 26 ? Math.PI : 0 }));
export const VEH_SPOTS = [[-18, 21], [-21.7, 21], [-25.4, 21], [-27, 30], [-36, 20], [-32.4, 20]].map(([x, z]) => ({ x, z, ry: 0 }));

// Zone à déneiger (parking, abords, accès)
export const SNOW = { x0: -24, z0: 12.5, nx: 25, nz: 14, s: 2 };

export const chaletAt = (S, x, z) => { if (x < 27 || x > 47 || z > 5) return null; for (let i = 1; i < 5; i++) { const r = R['C' + i]; if (S.built[r.req] && x > r.x0 && x < r.x1 && z > r.z0 && z < r.z1) return r; } return null; };
export const furnBox = (f) => { const d = FURN[f.k], q = f.r % 2, w = q ? d.d : d.w, h = q ? d.w : d.d; return { x0: f.x - w / 2, x1: f.x + w / 2, z0: f.z - h / 2, z1: f.z + h / 2 }; };

export function defaultFurniture(id, tier = 1) {
  const r = R[id], out = [], put = (k, u, v, du, dv) => { const p = r.at(u, v); out.push({ k, x: +p.x.toFixed(2), z: +p.z.toFixed(2), r: r.dir(du, dv) }); };
  const W = r.W;
  if (r.type === 'std') {
    put(tier > 1 ? 'lit2' : 'lit1', 5.7, W - 1.25, 0, -1); put('chevet', 4.5, W - .4, 0, -1); put('chevet', 7, W - .4, 0, -1);
    put('bureau', 2.3, W - .5, 0, -1); put('chaise', 2.3, W - 1.05, 0, 1); put('corbeille', 3.4, W - .4, 0, -1);
    put('armoire1', .55, 4.6, 1, 0); put('tv1', 6.5, 3.15, 0, 1); put('lampe', .6, W - .5, 1, 0); put('tapis1', 3.6, 4.1, 0, 1);
  } else if (r.type === 'suite') {
    put('lit2', 6.7, 7.4, -1, 0); put('chevet', 7.65, 6.1, -1, 0); put('chevet', 7.65, 8.7, -1, 0); put('armoire1', 7.55, 10.9, -1, 0);
    put('bureau', .55, 5.2, 1, 0); put('chaise', 1.15, 5.2, -1, 0); put('corbeille', .4, 4.2, 1, 0); put('tv2', .4, 7.6, 1, 0); put('banquette', 1.9, .75, 0, 1); put('tableB', 1.9, 1.9, 0, 1);
    put('tapis2', 3.6, 7.4, 1, 0); put('lampe', .5, 2.9, 1, 0); put('plante', 4.2, 11.5, 0, -1);
  } else {
    put('lit2', 4.7, 3.9, -1, 0); put('chevet', 5.6, 2.6, -1, 0); put('chevet', 5.6, 5.2, -1, 0); put('tapis2', 2.2, 3, 1, 0); put('lanterne', .6, 5.4, 1, 0);
    put('pouf', 2.2, 1.75, 0, -1); put('tableB', 2.7, .72, 1, 0); put('corbeille', 3.2, 5.6, 0, -1); put('armoire1', 2.0, 5.6, 0, -1);
  }
  return out;
}
export function cleanSpot(id, k, furn) {      // où se tient l'action de nettoyage k
  const r = R[id], b = r.bath, f = role => furn.find(x => FURN[x.k].role === role), at = f => f && { x: f.x, z: f.z };
  switch (k) {
    case 'bed': return at(f('bed')) || r.mid;
    case 'trash': return at(furn.find(x => x.k === 'corbeille')) || r.inside;
    case 'dust': return at(f('store') || f('desk') || f('tv')) || r.mid;
    case 'floor': return r.mid;
    case 'toilet': return r.at(...b.toilet); case 'shower': return r.at(...b.shower);
    case 'sink': return r.at(...b.sink); case 'supply': { const p = r.at(b.sink[0], b.sink[1] + .5); return p; }
  }
}
const box = (x, z, w, d, o) => ({ x0: x - w / 2, x1: x + w / 2, z0: z - d / 2, z1: z + d / 2, ...o });

// Toutes les boîtes de collision actives pour un état donné. low = franchissable du regard caméra
export function colliders(S) {
  const out = [], built = k => !k || S.built[k];
  for (const w of WALLSEG) {
    if (w.chalet && !built(R[w.chalet].req)) continue;
    if (w.room && !built(R[w.room].req)) continue;
    const spans = []; let a = w.a - (w.bath ? 0 : w.t / 2), end = w.b + (w.bath ? 0 : w.t / 2);
    for (const o of [...w.open].sort((p, q) => p.c - q.c)) {
      if (o.kind === 'window') continue;
      if (o.kind === 'arch' && !built(o.req)) continue;      // encore muré
      if (o.kind === 'door' && o.id[0] === 'r' && !built(R[o.id.slice(1)].req)) continue;
      spans.push([a, o.c - o.w / 2]); a = o.c + o.w / 2;
      if (o.kind === 'door') { const c = w.ax === 'x' ? box(o.c, w.at, o.w, .12) : box(w.at, o.c, .12, o.w); out.push({ ...c, door: o.id }); }
    }
    spans.push([a, end]);
    for (const [p, q] of spans) if (q - p > .02) out.push(w.ax === 'x' ? { x0: p, x1: q, z0: w.at - w.t / 2, z1: w.at + w.t / 2, h: w.h } : { x0: w.at - w.t / 2, x1: w.at + w.t / 2, z0: p, z1: q, h: w.h });
  }
  const low = { low: 1 };
  out.push(box(P.desk.x, P.desk.z, .8, 3.4, low), box(0, -6, 3.2, 3.2, low), box(4.9, 4.65, 1.6, .7, low));
  for (const x of [-7.4, -2.6, 2.6, 7.4]) for (const z of [1.4, -13.4]) out.push(box(x, z, .42, .42));
  for (const x of [-7.4, 7.4]) for (const z of [-3.5, -8.5]) out.push(box(x, z, .42, .42));
  for (const x of [-4, 4]) for (const z of [-1.2, -10.8]) out.push(box(x, z, 1.5, 1.5, low));
  out.push(box(-2.9, 14.3, .3, .3), box(2.9, 14.3, .3, .3));              // poteaux du porche
  out.push(box(3.2, 11.4, 2.1, .95, low), box(5.5, 10.2, .9, 2));             // canapé d'accueil, cheminée
  out.push(box(-12, 4.55, 5, .75, low), box(-17.5, 6.2, .7, 2.6, low), box(-16.8, 10.9, 2.2, 1.5, low), box(-9.4, 11.4, 1.6, .8, low));
  for (const id of ROOM_IDS) if (built(R[id].req)) {
    const r = R[id], b = r.bath;
    { const s = r.U[0] !== 0, ch = r.type === 'chalet', p = r.at(...r.heat); out.push(box(p.x, p.z, ch ? .8 : s ? .26 : 1, ch ? .8 : s ? 1 : .26, { low: 1, fix: 'heat' })); }
    for (const [k, w, d] of [['shower', 1.1, 1.1], ['toilet', .6, .5], ['sink', .7, .5]]) { const p = r.at(...b[k]), s = r.U[0] !== 0; out.push(box(p.x, p.z, s ? w : d, s ? d : w, { low: 1, fix: k })); }
    for (const f of S.rooms[id].furn) if (FURN[f.k].block) out.push({ ...furnBox(f), low: FURN[f.k].h < 1.5 ? 1 : 0, furn: 1 });
  }
  for (const f of S.furn) if (FURN[f.k].block) out.push({ ...furnBox(f), low: FURN[f.k].h < 1.5 ? 1 : 0, furn: 1 });
  if (S.built.restaurant) {
    out.push(box(14.2, 6.2, .7, 3.6, low), box(14.2, 11, .7, 1.6, low), box(17.5, 8, .7, 7, low));
    for (const t of TABLES) out.push(box(t.x, t.z, .8, .8, low));
  }
  if (S.built.sauna) out.push(box(0, -20.4, 2.2, 2.2, low), box(-5.4, -21, .8, 4.6, low), box(5.4, -21, .8, 4.6, low));
  if (S.built.nordique) out.push(box(31, 19.8, 11, 6.4, { low: 1, pool: 1 }));
  if (S.built.garage) out.push(box(-43, 20, .3, 11), box(-29, 20, .3, 11), box(-36, 14.6, 14, .3), box(-41.5, 15.6, 2.6, 1.2, low));
  if (S.built.groupe) out.push(box(-21.4, 8.6, 1.4, 2.2, low));
  if (S.built.eolienne) out.push(box(P.turbine.x, P.turbine.z, 1.3, 1.3));
  return out;
}
