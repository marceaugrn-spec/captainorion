// Écrit par tools/hors-ligne.mjs, ne pas modifier à la main. Garde le jeu sur l'appareil pour jouer sans réseau.
const PREFIX = 'dar-adam-', CACHE = PREFIX + '7e9860ccf8b5';
const FILES = [
 "css/fonts/rakkas-arabic-400-normal.woff2",
 "css/fonts/rakkas-latin-400-normal.woff2",
 "css/fonts/readex-pro-arabic-wght-normal.woff2",
 "css/fonts/readex-pro-latin-wght-normal.woff2",
 "css/style.css",
 "icons/icone-180.png",
 "icons/icone-192.png",
 "icons/icone-512.png",
 "icons/icone-masque-512.png",
 "./",
 "js/audio.js",
 "js/data.js",
 "js/layout.js",
 "js/main.js",
 "js/nav.js",
 "js/offline.js",
 "js/play/activities.js",
 "js/play/build.js",
 "js/play/input.js",
 "js/play/interact.js",
 "js/play/player.js",
 "js/save.js",
 "js/sim/bookings.js",
 "js/sim/economy.js",
 "js/sim/game.js",
 "js/sim/goals.js",
 "js/sim/guests.js",
 "js/sim/resto.js",
 "js/sim/rooms.js",
 "js/sim/staff.js",
 "js/sim/state.js",
 "js/ui/buildui.js",
 "js/ui/dom.js",
 "js/ui/menus.js",
 "js/ui/phone.js",
 "js/ui/sheets.js",
 "js/ui/ui.js",
 "js/view/actors.js",
 "js/view/animals.js",
 "js/view/furniture.js",
 "js/view/human.js",
 "js/view/kit.js",
 "js/view/materials.js",
 "js/view/places.js",
 "js/view/riad.js",
 "js/view/sky.js",
 "js/view/terrain.js",
 "js/view/vehicles.js",
 "manifest.webmanifest",
 "vendor/three.core.min.js",
 "vendor/three.module.min.js"
];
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
