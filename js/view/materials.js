// Matériaux et textures procédurales (aucune image à télécharger).
import * as THREE from 'three';
const cv = (n, f) => { const c = document.createElement('canvas'); c.width = c.height = n; f(c.getContext('2d'), n); return c; };
const tex = (c, srgb = true, rep = 1) => { const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rep, rep); t.anisotropy = 4; if (srgb) t.colorSpace = THREE.SRGBColorSpace; return t; };
let s = 5; const R = () => (s = (s * 16807) % 2147483647) / 2147483647;
export const star8 = (g, x, y, r, r2 = r * .765, rot = 0) => { g.beginPath(); for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + rot, q = i % 2 ? r2 : r; g[i ? 'lineTo' : 'moveTo'](x + Math.cos(a) * q, y + Math.sin(a) * q); } g.closePath(); };
export function zellige(n, pal) {
  return cv(n, (g, N) => {
    g.fillStyle = pal.grout; g.fillRect(0, 0, N, N); const c = N / 4, jit = (col) => { const k = .86 + R() * .24; g.fillStyle = col; g.globalAlpha = 1; g.fill(); g.fillStyle = k > 1 ? `rgba(255,255,255,${(k - 1) * .9})` : `rgba(0,0,0,${(1 - k) * .9})`; g.fill(); };
    for (let j = -1; j <= 4; j++) for (let i = -1; i <= 4; i++) {
      const x = i * c, y = j * c, k = ((i + j) % 2 + 2) % 2; // croix entre les étoiles
      g.beginPath(); const h = c / 2, a = c * .19, q = c * .5; const X = x + h, Y = y + h; g.moveTo(X - q * .56, Y); g.lineTo(X - a * .7, Y - a * .7); g.lineTo(X, Y - q * .56); g.lineTo(X + a * .7, Y - a * .7); g.lineTo(X + q * .56, Y); g.lineTo(X + a * .7, Y + a * .7); g.lineTo(X, Y + q * .56); g.lineTo(X - a * .7, Y + a * .7); g.closePath(); jit(pal.c[2]);
      star8(g, x, y, c * .47, c * .36); jit(k ? pal.c[0] : pal.c[1]); star8(g, x, y, c * .27, c * .2, Math.PI / 8); jit(pal.c[3]); star8(g, x, y, c * .14, c * .1); jit(pal.c[4]);
    }
  });
}
const noiseC = (n, a, b, dens, sz) => cv(n, (g, N) => { g.fillStyle = a; g.fillRect(0, 0, N, N); for (let i = 0; i < dens; i++) { g.globalAlpha = .02 + R() * .05; g.fillStyle = R() < .5 ? b : '#fff'; const r = sz * (.3 + R()), x = R() * N, y = R() * N; for (const dx of [0, N, -N]) for (const dy of [0, N, -N]) { if (x + dx < -r || x + dx > N + r || y + dy < -r || y + dy > N + r) continue; g.beginPath(); g.ellipse(x + dx, y + dy, r, r * (.4 + R() * .6), R() * 3, 0, 7); g.fill(); } } });
function normalFrom(c, k = 2) { const N = c.width, d = c.getContext('2d').getImageData(0, 0, N, N).data, o = cv(N, () => { }), g = o.getContext('2d'), im = g.createImageData(N, N), h = (x, y) => d[(((y + N) % N) * N + (x + N) % N) * 4]; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const dx = (h(x - 1, y) - h(x + 1, y)) / 255 * k, dy = (h(x, y - 1) - h(x, y + 1)) / 255 * k, l = Math.hypot(dx, dy, 1), i = (y * N + x) * 4; im.data[i] = (dx / l * .5 + .5) * 255; im.data[i + 1] = (-dy / l * .5 + .5) * 255; im.data[i + 2] = (1 / l * .5 + .5) * 255; im.data[i + 3] = 255; } g.putImageData(im, 0, 0); return o; }
export const MAT = {}, TEX = {};
export function initMaterials() {
  const S = (o) => new THREE.MeshStandardMaterial(o);
  TEX.zel = tex(zellige(512, { grout: '#e6ddca', c: ['#1f5f9e', '#1c8a8c', '#f0e9da', '#d9a441', '#133a63'] })); TEX.zelW = tex(zellige(512, { grout: '#e9e2d2', c: ['#2a7f6a', '#1f5f9e', '#efe7d6', '#c2562f', '#e3b04b'] })); TEX.zelR = tex(zellige(256, { grout: '#e6ddca', c: ['#3f8fb5', '#2b6f9c', '#e9efe9', '#f0e9da', '#1f4f78'] }));
  const plC = noiseC(256, '#f4efe6', '#a08a6c', 260, 34); TEX.plaster = tex(plC); TEX.plasterN = tex(normalFrom(plC, 1.2), false);
  TEX.wood = tex(cv(256, (g, N) => { for (let i = 0; i < 4; i++) { g.fillStyle = ['#a9744a', '#9c683f', '#b27d52', '#a06d44'][i]; g.fillRect(i * N / 4, 0, N / 4, N); g.fillStyle = 'rgba(40,20,8,.55)'; g.fillRect(i * N / 4, 0, 2, N); } g.strokeStyle = 'rgba(60,30,12,.22)'; for (let i = 0; i < 90; i++) { const x = R() * N; g.beginPath(); g.moveTo(x, 0); g.bezierCurveTo(x + R() * 8 - 4, N * .3, x + R() * 8 - 4, N * .7, x, N); g.stroke(); } }));
  TEX.bejmat = tex(cv(256, (g, N) => { g.fillStyle = '#cbb79a'; g.fillRect(0, 0, N, N); const w = N / 4, h = N / 8; for (let j = 0; j < 8; j++) for (let i = -1; i < 4; i++) { g.fillStyle = ['#b7613e', '#c06c46', '#a95636', '#c77a52'][Math.floor(R() * 4)]; g.fillRect(i * w + (j % 2 ? w / 2 : 0) + 1.5, j * h + 1.5, w - 3, h - 3); } g.fillStyle = '#b7613e'; for (let j = 1; j < 8; j += 2) g.fillRect(3.5 * w + 1.5, j * h + 1.5, w / 2 - 1.5, h - 3); }));
  TEX.cement = tex(noiseC(256, '#b9ad9c', '#6b5f50', 300, 26));
  const rip = cv(256, (g, N) => { const im = g.createImageData(N, N); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const u = x / N * 6.2832, v = y / N * 6.2832, w = Math.sin(v * 9 + Math.sin(u * 2) * 1.6 + Math.sin(u * 3 + v) * .8), n = (R() - .5) * .22, h = 128 + (w * .8 + n) * 70, i = (y * N + x) * 4; im.data[i] = im.data[i + 1] = im.data[i + 2] = h; im.data[i + 3] = 255; } g.putImageData(im, 0, 0); }); TEX.ripN = tex(normalFrom(rip, 1.5), false);
  TEX.sand = tex(cv(256, (g, N) => { const im = g.createImageData(N, N); for (let i = 0; i < N * N; i++) { const h = 236 + (R() - .5) * 34; im.data.set([h, h, h, 255], i * 4); } g.putImageData(im, 0, 0); }));
  TEX.asph = tex(noiseC(256, '#6f6a64', '#2b2926', 700, 6));
  const wn = noiseC(256, '#808080', '#000', 500, 22); TEX.waterN = tex(normalFrom(wn, 3), false);
  TEX.glow = tex(cv(64, (g, N) => { const r = g.createRadialGradient(N / 2, N / 2, 0, N / 2, N / 2, N / 2); r.addColorStop(0, 'rgba(255,255,255,1)'); r.addColorStop(.35, 'rgba(255,255,255,.35)'); r.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = r; g.fillRect(0, 0, N, N); }));
  Object.assign(MAT, {
    vc: S({ vertexColors: true, roughness: .82 }), skin: S({ vertexColors: true, roughness: .68 }), skinS: S({ vertexColors: true, roughness: .6 }), eye: S({ vertexColors: true, roughness: .12 }), gloss: S({ vertexColors: true, roughness: .28, metalness: .15 }), metal: S({ vertexColors: true, roughness: .34, metalness: .85 }),
    plaster: S({ vertexColors: true, map: TEX.plaster, normalMap: TEX.plasterN, normalScale: new THREE.Vector2(.35, .35), roughness: .9 }), wood: S({ vertexColors: true, map: TEX.wood, roughness: .62 }),
    zel: S({ map: TEX.zel, roughness: .26 }), zelW: S({ map: TEX.zelW, roughness: .24 }), zelR: S({ map: TEX.zelR, roughness: .26 }), bejmat: S({ map: TEX.bejmat, roughness: .55 }), cement: S({ map: TEX.cement, roughness: .85 }), cedre: S({ map: TEX.wood, roughness: .45 }),
    sand: S({ vertexColors: true, map: TEX.sand, normalMap: TEX.ripN, normalScale: new THREE.Vector2(.55, .55), roughness: .96 }), asph: S({ map: TEX.asph, color: '#b9ab98', roughness: .95 }),
    water: S({ color: '#2f8f96', roughness: .06, metalness: .1, normalMap: TEX.waterN, normalScale: new THREE.Vector2(.25, .25), transparent: true, opacity: .84 }), pool: S({ color: '#39b6c4', roughness: .05, normalMap: TEX.waterN, normalScale: new THREE.Vector2(.2, .2), transparent: true, opacity: .72 }),
    glass: S({ color: '#9fc0c9', roughness: .08, metalness: .3, emissive: '#ffb765', emissiveIntensity: 0 }), carGlass: S({ color: '#1c2830', roughness: .08, metalness: .5 }), lamp: new THREE.MeshStandardMaterial({ color: '#ffd9a0', emissive: '#ffae4d', emissiveIntensity: .2, roughness: .5 }),
    leaf: S({ vertexColors: true, roughness: .75, side: THREE.DoubleSide }), cloth: S({ vertexColors: true, roughness: .95, side: THREE.DoubleSide }), ghostOk: new THREE.MeshBasicMaterial({ color: '#4fd39a', transparent: true, opacity: .55, depthWrite: false }), ghostNo: new THREE.MeshBasicMaterial({ color: '#e2553d', transparent: true, opacity: .55, depthWrite: false }),
  });
}
