// Installation et jeu hors connexion : enregistre sw.js, qui garde tous les fichiers du jeu sur l'appareil.
const local = /^(localhost|127\.)/.test(location.hostname) && !location.search.includes('hors-ligne');   // en développement, pas de cache
export const Offline = {
  state: 'absent',                                  // absent | cours | pret | erreur
  get installed() { return navigator.standalone === true || matchMedia('(display-mode: standalone)').matches || matchMedia('(display-mode: fullscreen)').matches; },
  async start() {
    if (local || self.claude || !self.isSecureContext || !navigator.serviceWorker) return; this.state = 'cours';
    try {
      const reg = await navigator.serviceWorker.register('./sw.js', { updateViaCache: 'none' }), w = reg.installing;
      if (w && !reg.active) w.addEventListener('statechange', () => { if (w.state === 'redundant' && !reg.active) this.state = 'erreur'; });
      await navigator.serviceWorker.ready; this.state = 'pret'; if (!w) reg.update().catch(() => { }); if (this.installed && navigator.storage && navigator.storage.persist) await navigator.storage.persist();
    } catch { if (this.state !== 'pret') this.state = 'erreur'; }
  },
  text() {
    const t = { pret: 'Le jeu est gardé sur cet appareil : il marche aussi sans réseau.', cours: 'Le jeu se télécharge pour marcher sans réseau. Garde-le ouvert un instant.', erreur: 'Le jeu n’a pas pu être gardé sur cet appareil. Rouvre-le avec une bonne connexion.' }[this.state];
    return !t ? null : this.installed ? t : `${t} Pour l’installer dans Safari : Partager, puis Sur l’écran d’accueil.`;
  },
};
