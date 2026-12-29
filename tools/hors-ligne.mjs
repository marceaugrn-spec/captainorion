// Écrit sw.js avec la liste des fichiers du jeu et une version calculée sur leur contenu.
// À relancer après chaque modification : node tools/hors-ligne.mjs [--check] [dossier]
import fs from 'node:fs'; import path from 'node:path'; import crypto from 'node:crypto';
const args = process.argv.slice(2), check = args.includes('--check'), root = path.resolve(args.find(a => !a.startsWith('--')) || path.resolve(import.meta.dirname, '..'));
const walk = d => fs.readdirSync(path.join(root, d), { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(d + '/' + e.name) : [d + '/' + e.name]);
const files = ['index.html', 'manifest.webmanifest', ...['css', 'icons', 'js', 'vendor'].flatMap(walk).filter(f => /\.(js|css|woff2|png)$/.test(f))].sort(), H = crypto.createHash('sha256');
const code = (version, list) => `// Écrit par tools/hors-ligne.mjs, ne pas modifier à la main. Garde le jeu sur l'appareil pour jouer sans réseau.
const PREFIX = 'motel-adam-', CACHE = PREFIX + '${version}';
const FILES = ${JSON.stringify(list, null, 1)};
const abs = f => new URL(f, self.location).href;

// Tout ou rien : si un fichier manque, l'ancienne version reste en place.
self.addEventListener('install', e => e.waitUntil((async () => {
  const c = await caches.open(CACHE);
  try { await Promise.all(FILES.map(async f => { const r = await fetch(new Request(abs(f), { cache: 'no-cache' })); if (!r.ok) throw new Error(f + ' ' + r.status); await c.put(abs(f), r.redirected ? new Response(await r.blob(), { headers: r.headers }) : r); })); }
  catch (err) { await caches.delete(CACHE); throw err; }
})()));

// Une nouvelle version ne prend la main qu'une fois le jeu fermé : jamais de fichiers mélangés en pleine partie.
self.addEventListener('activate', e => e.waitUntil((async () => {
  for (const k of await caches.keys()) if (k.startsWith(PREFIX) && k !== CACHE) await caches.delete(k);
  await self.clients.claim();
})()));

self.addEventListener('fetch', e => {
  const u = new URL(e.request.url); if (e.request.method !== 'GET' || u.origin !== self.location.origin) return;
  const home = e.request.mode === 'navigate' && (u.href.split(/[?#]/)[0] === abs('./') || u.href.split(/[?#]/)[0] === abs('index.html'));
  e.respondWith((async () => (await (await caches.open(CACHE)).match(home ? abs('./') : e.request, { ignoreSearch: true })) || fetch(e.request))());
});
`;
const list = files.map(f => f === 'index.html' ? './' : f); for (const f of files) H.update(f + '\0').update(fs.readFileSync(path.join(root, f))); H.update(code('', list));
const out = code(H.digest('hex').slice(0, 12), list), dst = path.join(root, 'sw.js');
if (check) { const same = fs.existsSync(dst) && fs.readFileSync(dst, 'utf8') === out; console.log(same ? 'sw.js à jour' : 'sw.js périmé : relancer node tools/hors-ligne.mjs'); process.exit(same ? 0 : 1); }
fs.writeFileSync(dst, out); console.log(`sw.js : ${files.length} fichiers, ${Math.round(files.reduce((a, f) => a + fs.statSync(path.join(root, f)).size, 0) / 1024)} Ko`);
