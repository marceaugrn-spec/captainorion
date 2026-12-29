// Fonctions de la page web appelées par le jeu (Natif et Ecran, côté C#).
mergeInto(LibraryManager.library, {
  // Marge de sécurité de l'écran (Dynamic Island, coins arrondis), en pixels du jeu. 0 gauche, 1 haut, 2 droite, 3 bas.
  MotelMarge: function (i) {
    var m = window.motelMarges ? window.motelMarges() : null, c = Module.canvas;
    return m && c && c.clientWidth ? m[i] * c.width / c.clientWidth : 0;
  },
  // Safari garde les fichiers en mémoire : il faut lui demander de les écrire vraiment sur le téléphone.
  MotelGarder: function () {
    if (window.motelGarde) { window.motelRegarder = true; return; }
    window.motelGarde = true;
    var ecrire = function () { FS.syncfs(false, function (e) { if (e) console.warn('MOTEL sauvegarde : ' + e); if (window.motelRegarder) { window.motelRegarder = false; ecrire(); } else window.motelGarde = false; }); };
    ecrire();
  },
  MotelPret: function () { if (window.motelPret) window.motelPret(); },
  // Progression du téléchargement des paquets, échec à montrer, et mode léger après une fermeture forcée.
  MotelAvance: function (a) { if (window.motelAvance) window.motelAvance(a); },
  MotelEchec: function (t) { if (window.motelEchec) window.motelEchec(UTF8ToString(t)); },
  MotelLeger: function () { return window.motelLeger ? 1 : 0; }
});
