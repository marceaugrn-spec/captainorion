// Sauvegarde : 3 emplacements, double copie avec somme de contrôle, copie en ligne privée quand la page le permet.
import { VERSION } from './sim/state.js';
const K = i => 'moteladam.' + i, sum = s => { let h = 2166136261; for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619); return (h >>> 0).toString(36); }, LS = () => { try { return self.localStorage; } catch { return null; } }; let mem = {};
const get = k => { try { const l = LS(); return l ? l.getItem(k) : mem[k]; } catch { return mem[k]; } }, put = (k, v) => { mem[k] = v; try { const l = LS(); l && l.setItem(k, v); return true; } catch { return false; } };
export const pack = S => { const s = JSON.stringify(S, (k, v) => k === 'tr' ? undefined : typeof v === 'number' && !Number.isInteger(v) ? Math.round(v * 1e4) / 1e4 : v); return JSON.stringify({ v: VERSION, at: Date.now(), t: S.t, m: S.money, r: S.rep, c: sum(s), s }); };
export const unpack = raw => { try { const o = JSON.parse(raw); if (!o || o.v > VERSION || sum(o.s) !== o.c) return null; return { ...o, S: JSON.parse(o.s) }; } catch { return null; } };
// Une partie en un seul texte, à coller dans l'autre version du jeu.
export const code = async raw => { if (!self.CompressionStream) return raw; const u = new Uint8Array(await new Response(new Blob([raw]).stream().pipeThrough(new CompressionStream('gzip'))).arrayBuffer()); let s = ''; for (let i = 0; i < u.length; i += 8192) s += String.fromCharCode(...u.subarray(i, i + 8192)); return 'MOTEL1:' + btoa(s); };
export const Save = {
  cloud: null, status: 'local',
  write(i, S) { const n = (+get(K(i) + '.n') || 0) ^ 1, raw = pack(S), ok = put(K(i) + '.' + n, raw) && !!unpack(get(K(i) + '.' + n)); if (ok) put(K(i) + '.n', String(n)); put('moteladam.last', String(i)); this.push(i, raw); return ok; },
  read(i) { const n = +get(K(i) + '.n') || 0; for (const k of [n, n ^ 1]) { const o = unpack(get(K(i) + '.' + k)); if (o) return o; } return null; },
  list() { return [1, 2, 3].map(i => this.read(i)); }, last() { return +get('moteladam.last') || 0; }, clear(i) { try { for (const e of ['.0', '.1', '.n']) { delete mem[K(i) + e]; LS() && LS().removeItem(K(i) + e); } } catch { } },
  opts(o) { if (o) put('moteladam.opts', JSON.stringify(o)); try { return JSON.parse(get('moteladam.opts')) || {}; } catch { return {}; } },
  async connect(done, cur = () => null) { try { const c = self.claude; if (!c || !c.use) return; const [db, user] = await Promise.all([c.use('db'), c.use('user')]); if (!db || !user) return; const id = await user.id(); if (!id) return; this.cloud = { db, id }; this.status = 'cloud'; const all = []; for (const i of [1, 2, 3]) { const s = await db.doc(`data/users/${id}/slot${i}`).get(); if (s.exists) all.push([i, s.data().raw]); }
    const store = (i, raw) => { put(K(i) + '.0', raw); put(K(i) + '.n', '0'); if (!this.last()) put('moteladam.last', String(i)); }, taken = new Set(all.map(a => a[0]));
    for (const [i, raw] of all) { const o = unpack(raw), c = cur(), l = this.read(i), S = c && c.slot === i ? c.S : l && l.S; if (!o) continue;
      if (!S) { store(i, raw); continue; } if (S.gid === o.S.gid && !(c && c.slot === i)) { if (o.at > l.at) store(i, raw); continue; }
      if (S.gid === o.S.gid && (!l || o.t <= S.t)) continue; const j = [1, 2, 3].find(q => !taken.has(q) && !this.read(q) && !(c && c.slot === q));   // autre partie : on garde les deux si un emplacement est libre
      if (j) { taken.add(j); store(j, raw); this.push(j, raw); } else if (!(c && c.slot === i) && o.at > l.at) store(i, raw); } done && done(); } catch { this.cloud = null; this.status = 'local'; } },
  push(i, raw) { if (!this.cloud) return; (this.q = this.q || new Map()).set(i, raw); if (this.busy) return; const go = async () => { this.busy = 1; while (this.q.size) { const [a, r] = this.q.entries().next().value; this.q.delete(a); try { await this.cloud.db.doc(`data/users/${this.cloud.id}/slot${a}`).set({ raw: r }); this.status = 'cloud'; } catch { this.status = 'local'; } } this.busy = 0; }; go(); },
};
