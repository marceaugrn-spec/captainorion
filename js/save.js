// Sauvegarde : 3 emplacements, double copie avec somme de contrôle, copie en ligne privée quand la page le permet.
import { VERSION } from './sim/state.js';
const K = i => 'daradam.' + i, sum = s => { let h = 2166136261; for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619); return (h >>> 0).toString(36); }, LS = () => { try { return self.localStorage; } catch { return null; } }; let mem = {};
const get = k => { try { const l = LS(); return l ? l.getItem(k) : mem[k]; } catch { return mem[k]; } }, put = (k, v) => { mem[k] = v; try { const l = LS(); l && l.setItem(k, v); return true; } catch { return false; } };
export const pack = S => { const s = JSON.stringify(S, (k, v) => k === 'tr' ? undefined : typeof v === 'number' && !Number.isInteger(v) ? Math.round(v * 1e4) / 1e4 : v); return JSON.stringify({ v: VERSION, at: Date.now(), t: S.t, m: S.money, r: S.rep, c: sum(s), s }); };
export const unpack = raw => { try { const o = JSON.parse(raw); if (!o || o.v > VERSION || sum(o.s) !== o.c) return null; return { ...o, S: JSON.parse(o.s) }; } catch { return null; } };
export const Save = {
  cloud: null, status: 'local',
  write(i, S) { const n = (+get(K(i) + '.n') || 0) ^ 1, raw = pack(S), ok = put(K(i) + '.' + n, raw) && !!unpack(get(K(i) + '.' + n)); if (ok) put(K(i) + '.n', String(n)); put('daradam.last', String(i)); this.push(i, raw); return ok; },
  read(i) { const n = +get(K(i) + '.n') || 0; for (const k of [n, n ^ 1]) { const o = unpack(get(K(i) + '.' + k)); if (o) return o; } return null; },
  list() { return [1, 2, 3].map(i => this.read(i)); }, last() { return +get('daradam.last') || 0; }, clear(i) { try { for (const e of ['.0', '.1', '.n']) { delete mem[K(i) + e]; LS() && LS().removeItem(K(i) + e); } } catch { } },
  opts(o) { if (o) put('daradam.opts', JSON.stringify(o)); try { return JSON.parse(get('daradam.opts')) || {}; } catch { return {}; } },
  async connect(done) { try { const c = self.claude; if (!c || !c.use) return; const [db, user] = await Promise.all([c.use('db'), c.use('user')]); if (!db || !user) return; const id = await user.id(); if (!id) return; this.cloud = { db, id }; this.status = 'cloud'; for (const i of [1, 2, 3]) { const s = await db.doc(`data/users/${id}/slot${i}`).get(); if (!s.exists) continue; const o = unpack(s.data().raw), l = this.read(i); if (o && (!l || o.at > l.at)) { put(K(i) + '.0', s.data().raw); put(K(i) + '.n', '0'); if (!this.last()) put('daradam.last', String(i)); } } done && done(); } catch { this.cloud = null; this.status = 'local'; } },
  push(i, raw) { if (!this.cloud) return; this.q = [i, raw]; if (this.busy) return; const go = async () => { this.busy = 1; while (this.q) { const [a, r] = this.q; this.q = null; try { await this.cloud.db.doc(`data/users/${this.cloud.id}/slot${a}`).set({ raw: r }); this.status = 'cloud'; } catch { this.status = 'local'; } } this.busy = 0; }; go(); },
};
