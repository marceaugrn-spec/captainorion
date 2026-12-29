// Assemblage de géométries : tout ce qui partage un matériau devient un seul maillage (un seul appel de dessin).
import * as THREE from 'three';
const _v = new THREE.Vector3(), _n = new THREE.Vector3(), _m = new THREE.Matrix4(), _nm = new THREE.Matrix3(), _e = new THREE.Euler(), _q = new THREE.Quaternion(), _s = new THREE.Vector3(), _c = new THREE.Color();
const cache = {}, geo = (k, f) => cache[k] || (cache[k] = f());
export class Kit {
  constructor() { this.P = []; this.N = []; this.C = []; this.U = []; this.I = []; this.SI = []; this.SW = []; this.bone = -1; this.skin = null; this.base = null; }
  get empty() { return !this.I.length; }
  geo(g, x, y, z, col, o = {}) {
    _m.compose(_v.set(x, y, z), _q.setFromEuler(_e.set(o.rx || 0, o.ry || 0, o.rz || 0, o.ord || 'YXZ')), _s.set(o.sx ?? 1, o.sy ?? 1, o.sz ?? 1)); if (this.base) _m.premultiply(this.base); _nm.getNormalMatrix(_m);
    const p = g.attributes.position, n = g.attributes.normal, u = g.attributes.uv, gc = g.attributes.color, off = this.P.length / 3; _c.set(col || '#fff'); const r = _c.r, gg = _c.g, b = _c.b;
    for (let i = 0; i < p.count; i++) {
      _v.fromBufferAttribute(p, i).applyMatrix4(_m); _n.fromBufferAttribute(n, i).applyMatrix3(_nm).normalize(); this.P.push(_v.x, _v.y, _v.z); this.N.push(_n.x, _n.y, _n.z);
      if (gc) this.C.push(gc.getX(i), gc.getY(i), gc.getZ(i)); else { const j = o.jit ? 1 + (Math.random() - .5) * o.jit : 1, k = o.shade ? o.shade(_v) : 1; this.C.push(r * j * k, gg * j * k, b * j * k); }
      if (o.wuv) { const s = o.wuv, ax = Math.abs(_n.x), ay = Math.abs(_n.y), az = Math.abs(_n.z); if (ay >= ax && ay >= az) this.U.push(_v.x * s, _v.z * s); else if (ax > az) this.U.push(_v.z * s, _v.y * s); else this.U.push(_v.x * s, _v.y * s); } else u ? this.U.push(u.getX(i), u.getY(i)) : this.U.push(0, 0);
      if (this.skin) { const w = this.skin(_v); this.SI.push(w[0], w[2] || 0, w[4] || 0, 0); this.SW.push(w[1], w[3] || 0, w[5] || 0, 0); } else if (this.bone >= 0) { this.SI.push(this.bone, 0, 0, 0); this.SW.push(1, 0, 0, 0); }
    }
    const ix = g.index; if (ix) for (let i = 0; i < ix.count; i++) this.I.push(ix.getX(i) + off); else for (let i = 0; i < p.count; i++) this.I.push(i + off); return this;
  }
  box(w, h, d, x, y, z, col, o) { return this.geo(geo('box', () => new THREE.BoxGeometry(1, 1, 1)), x, y, z, col, { ...o, sx: w, sy: h, sz: d }); }
  // boîte à angles arrondis, pour les objets vus de près
  rbox(w, h, d, x, y, z, col, r = .04, o) { const k = `rb${w.toFixed(2)},${h.toFixed(2)},${d.toFixed(2)},${r}`; return this.geo(geo(k, () => roundBox(w, h, d, r)), x, y, z, col, o); }
  cyl(rt, rb, h, x, y, z, col, o = {}) { const s = o.seg || 12, k = `cy${(rt / (rb || 1)).toFixed(2)}${rb ? '' : 'i'},${s}${o.open ? 'o' : ''}`, m = rb || rt; return this.geo(geo(k, () => new THREE.CylinderGeometry(rb ? rt / rb : 1, rb ? 1 : 0, 1, s, 1, !!o.open)), x, y, z, col, { ...o, sx: m * (o.fx || 1), sy: h, sz: m * (o.fz || 1) }); }
  sph(rx, ry, rz, x, y, z, col, o = {}) { const s = o.seg || 10; return this.geo(geo('sp' + s, () => new THREE.SphereGeometry(1, s, Math.max(4, Math.round(s * .7)))), x, y, z, col, { ...o, sx: rx, sy: ry, sz: rz }); }
  dome(rx, ry, rz, x, y, z, col, o = {}) { const s = o.seg || 12; return this.geo(geo('do' + s, () => new THREE.SphereGeometry(1, s, Math.round(s / 2.5), 0, Math.PI * 2, 0, Math.PI / 2)), x, y, z, col, { ...o, sx: rx, sy: ry, sz: rz }); }
  tor(R, r, x, y, z, col, o = {}) { const s = o.seg || 20, a = o.arc || Math.PI * 2, k = `to${(r / R).toFixed(3)},${s},${a.toFixed(2)}`; return this.geo(geo(k, () => new THREE.TorusGeometry(1, r / R, 6, s, a)), x, y, z, col, { ...o, sx: o.sx ?? R, sy: o.sy ?? R, sz: R }); }
  lathe(pts, x, y, z, col, o = {}) { return this.geo(new THREE.LatheGeometry(pts.map(p => new THREE.Vector2(p[0], p[1])), o.seg || 14), x, y, z, col, o); }
  tube(pts, r, col, o = {}) { return this.geo(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map(p => new THREE.Vector3(...p)), !!o.closed), o.n || pts.length * 4, r, o.seg || 5, !!o.closed), 0, 0, 0, col, o); }
  build() {
    const g = new THREE.BufferGeometry(), n = this.P.length / 3; g.setAttribute('position', new THREE.Float32BufferAttribute(this.P, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.N, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.C, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(this.U, 2));
    if (this.SI.length) { g.setAttribute('skinIndex', new THREE.Uint16BufferAttribute(this.SI, 4)); g.setAttribute('skinWeight', new THREE.Float32BufferAttribute(this.SW, 4)); }
    g.setIndex(n > 65535 ? new THREE.Uint32BufferAttribute(this.I, 1) : new THREE.Uint16BufferAttribute(this.I, 1)); g.computeBoundingSphere(); return g;
  }
  mesh(mat, o = {}) { const m = new THREE.Mesh(this.build(), mat); m.castShadow = o.cast ?? true; m.receiveShadow = o.recv ?? true; if (o.static !== false) { m.matrixAutoUpdate = false; m.updateMatrix(); } return m; }
}
function roundBox(w, h, d, r) {
  r = Math.min(r, w / 2, h / 2, d / 2); const g = new THREE.BoxGeometry(1, 1, 1, 3, 3, 3), p = g.attributes.position, n = g.attributes.normal, H = [w / 2, h / 2, d / 2], a = [0, 0, 0], c = [0, 0, 0];
  for (let i = 0; i < p.count; i++) { for (let k = 0; k < 3; k++) { const t = p.getComponent(i, k), q = Math.abs(t) > .4 ? Math.sign(t) * H[k] : Math.sign(t) * (H[k] - r); a[k] = q; c[k] = Math.max(-(H[k] - r), Math.min(H[k] - r, q)); } const dx = a[0] - c[0], dy = a[1] - c[1], dz = a[2] - c[2], l = Math.hypot(dx, dy, dz) || 1; p.setXYZ(i, c[0] + dx / l * r, c[1] + dy / l * r, c[2] + dz / l * r); n.setXYZ(i, dx / l, dy / l, dz / l); }
  return g;
}
