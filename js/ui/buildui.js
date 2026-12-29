// Barre du mode décoration : catalogue, tourner, valider, annuler, vendre.
import { h, icon, kr } from './dom.js'; import { FURN, FURN_CATS } from '../data.js';
export class BuildUI {
  constructor(ui) { this.ui = ui; this.cat = 'Lits'; this.el = h('div.bui'); ui.root.append(this.el); }
  draw() {
    const W = this.ui.W, B = W.build, S = W.G.S; if (!B.on) return this.el.replaceChildren(); const s = B.sel, top = h('div.btop', h('div.plate', h('b', `Décoration : ${B.name(B.id)}`), h('span', kr(S.money))), h('button.cta', { onclick: () => B.stop() }, 'Terminer'));
    if (s) { const f = FURN[s.k]; this.msg = h('p.bmsg'); this.bok = h('button.cta.go', { onclick: () => B.ok() }, icon('ok', 20), s.nw ? `Poser (${kr(f.price)})` : 'Poser ici'); this.el.replaceChildren(top, h('div.bbar', h('div.binfo', h('b', f.name), h('small', `Confort +${String(f.c).replace('.', ',')} · qualité ${f.q}/3 · ${String(f.w).replace('.', ',')} × ${String(f.d).replace('.', ',')} m`), this.msg), h('div.bbtn', h('button.sq', { onclick: () => B.turn(), 'aria-label': 'Tourner' }, icon('turn')), s.nw ? null : h('button.sq', { onclick: () => B.sell(), 'aria-label': `Vendre ${kr(f.price * .5)}` }, icon('trash')), h('button.sq', { onclick: () => B.cancel(), 'aria-label': 'Annuler' }, icon('x')), this.bok))); this.state(B.bad); }
    else this.el.replaceChildren(top, h('div.bbar.cat', h('div.tabs', FURN_CATS.map(c => h('button' + (c === this.cat ? '.on' : ''), { onclick: () => { this.cat = c; this.draw(); } }, c))), h('div.items', Object.keys(FURN).filter(k => FURN[k].cat === this.cat).map(k => { const f = FURN[k]; return h('button.item', { disabled: S.money < f.price, onclick: () => B.pick(k) }, h('b', f.name), h('span', kr(f.price)), h('small', `Confort +${String(f.c).replace('.', ',')}`)); })), h('p.hint', 'Touche un meuble en place pour le déplacer.')));
  }
  state(w) { if (!this.bok) return; this.bok.disabled = !!w; this.msg.textContent = w || ''; }
}
